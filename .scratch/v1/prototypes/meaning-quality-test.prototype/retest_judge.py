"""PROTOTYPE (throwaway): Opus 5.5 compares the re-test answers with the user's answer key (ticket 17).

Answer key per sentence: Sonnet's old Persian answer when the user rated it 3 (native), otherwise
the reviewed Persian from notes/hard-sentences.md (reference_persian in sentences.json).
Writes one JSON line per sentence to retest-judge.jsonl and prints what is flagged.

    python retest_judge.py r5            # judge round r5
    python retest_judge.py r5 --report   # only print the flags already saved
"""
import argparse
import json
import threading
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import anthropic

from rate import blind_key, latest_results, load_ratings
from retest_check import SENTENCES, load
from run import cost, load_key

HERE = Path(__file__).resolve().parent
OUT = HERE / "retest-judge.jsonl"
MODEL = "claude-opus-5-5"

SYSTEM = """You check answers from a pop-up English dictionary for one reader, an advanced learner whose first language is Persian. A new, shorter answer format replaced one the reader already reviewed. Say whether the new answer is as good as the answer key in Persian meaning and nuance, and check a few details. Be strict about meaning and nuance and relaxed about wording: different but equally natural and accurate Persian is fine.

Changed by design, so never count these against the new answer:
- The first view no longer has notes after the equivalents (such as «(خودمانی)»), no DIFFERENCE line and no WATCH OUT line.
- It adds HIGHLIGHT (the words of the sentence to light up) and PRONUNCIATION (British IPA).
- More, shown only on a click, has one English example with its Persian translation, plus DIFFERENCE or WATCH OUT only when they really matter.

Checks:
1. persian: compare the new first view (MEANING, EQUIVALENTS, IN THIS SENTENCE) with the answer key.
   - as_good: the same Sense and nuance (attitude, tone, how strong it is, any condition built into the word), natural Persian, and every equivalent usable in this sentence.
   - worse: the same Sense, but it loses nuance the key has, sounds clearly less natural, or lists an equivalent that would mislead the reader now that no note qualifies it.
   - different_meaning: a different Sense or Expression from the key, or a literal reading where the key has an idiom, or the reverse.
   Look at each equivalent on its own: would it change the meaning if used in this sentence?
2. expression_ok: the Expression and its dictionary form are right for this sentence.
3. highlight_ok: HIGHLIGHT names exactly the words of the sentence that make up the Expression: every part of a split Expression, and no words that merely sit inside it, such as the object of a phrasal verb.
4. ipa_ok: PRONUNCIATION is a correct British IPA transcription of the dictionary form as the Oxford or Cambridge learner's dictionaries give it. Allow small conventional differences (where secondary stress marks go in a phrase, /i/ or /ɪ/ in a weak final syllable, a linking /r/). If it is wrong, give the correct one in ipa_correct.
5. example_ok: EXAMPLE uses the Expression in the same Sense and sounds natural, and TRANSLATION is natural and accurate Persian.
6. details: for each DIFFERENCE or WATCH OUT line in More, needed if a careful reader would probably misread this sentence or misuse the Expression without it, padding otherwise. missing_detail: a line that is clearly needed but absent (a literal trap, a Persian false friend, a British and American difference that changes what this sentence means, a well-known Persian idiom that seems to match but changes the meaning); empty if none.
7. spelling: Persian spelling problems (a missing standard half-space, Arabic ي or ك, Latin digits, Latin letters inside Persian equivalents); empty if none.

Write the reasons and notes in English, briefly."""

SCHEMA = {
    "type": "object",
    "properties": {
        "persian": {"type": "string", "enum": ["as_good", "worse", "different_meaning"]},
        "persian_reason": {"type": "string"},
        "expression_ok": {"type": "boolean"},
        "highlight_ok": {"type": "boolean"},
        "ipa_ok": {"type": "boolean"},
        "ipa_correct": {"type": "string"},
        "example_ok": {"type": "boolean"},
        "details": {"type": "array", "items": {
            "type": "object",
            "properties": {"label": {"type": "string"},
                           "verdict": {"type": "string", "enum": ["needed", "padding"]},
                           "reason": {"type": "string"}},
            "required": ["label", "verdict", "reason"], "additionalProperties": False}},
        "missing_detail": {"type": "string"},
        "spelling": {"type": "string"},
        "notes": {"type": "string"},
    },
    "required": ["persian", "persian_reason", "expression_ok", "highlight_ok", "ipa_ok", "ipa_correct",
                 "example_ok", "details", "missing_detail", "spelling", "notes"],
    "additionalProperties": False,
}


def answer_key(sid):
    ratings, old = load_ratings(), latest_results()
    rating = ratings.get(blind_key("B", sid, "Persian"), {}).get("rating")
    if rating == 3:
        return "the earlier answer, which the reader rated native", old[("B", sid, "Persian")]["text"]
    return "the reader's own reviewed Persian for this sentence", SENTENCES[sid]["reference_persian"]


OLD_FORMAT_NOTE = "Both answers use the same format here, so compare the whole new answer with the key; only check 1 matters, and answer the other checks as best you can."


def judge(client, sid, explain, more, old_format=False):
    s = SENTENCES[sid]
    key_kind, key = answer_key(sid)
    user = f"""<sentence>{s['marked']}</sentence>
<test_note>Expected Expression: {s['expected_expression']}. Meaning here: {s['expected_meaning']} Why it is tricky: {s['why_tricky']}</test_note>

<answer_key source="{key_kind}">
{key}
</answer_key>

<new_first_view>
{explain}
</new_first_view>

<new_more>
{more}
</new_more>"""
    with client.beta.messages.stream(
        model=MODEL, max_tokens=16000,
        system=[{"type": "text", "text": SYSTEM, "cache_control": {"type": "ephemeral"}}]
        + ([{"type": "text", "text": OLD_FORMAT_NOTE}] if old_format else []),
        messages=[{"role": "user", "content": user}],
        output_config={"effort": "high", "format": {"type": "json_schema", "schema": SCHEMA}},
        betas=["server-side-fallback-2026-07-01"], fallbacks="default",
    ) as stream:
        msg = stream.get_final_message()
    text = next(b.text for b in msg.content if b.type == "text")
    return json.loads(text), cost(MODEL, msg.usage.to_dict())[0], msg.model, key_kind


def flags(v):
    out = []
    if v["persian"] != "as_good":
        out.append(f"PERSIAN {v['persian']}: {v['persian_reason']}")
    for k, label in (("expression_ok", "EXPRESSION"), ("highlight_ok", "HIGHLIGHT"), ("example_ok", "EXAMPLE")):
        if not v[k]:
            out.append(f"{label}: {v['notes']}")
    if not v["ipa_ok"]:
        out.append(f"IPA should be {v['ipa_correct']}")
    for d in v["details"]:
        if d["verdict"] == "padding":
            out.append(f"padding {d['label']}: {d['reason']}")
    if v["missing_detail"].strip():
        out.append(f"missing detail: {v['missing_detail']}")
    if v["spelling"].strip():
        out.append(f"spelling: {v['spelling']}")
    return out


def report(round_):
    rows = {}
    for line in OUT.read_text(encoding="utf-8").splitlines():
        r = json.loads(line)
        if r["round"] == round_:
            rows[r["id"]] = r
    counts = {"as_good": 0, "worse": 0, "different_meaning": 0}
    for sid in sorted(rows):
        v = rows[sid]["verdict"]
        counts[v["persian"]] += 1
        f = flags(v)
        if f:
            print(f"#{sid} {SENTENCES[sid]['title']}")
            for x in f:
                print(f"   {x}")
    n = len(rows)
    print(f"\n{round_}: {n} judged. Persian as good {counts['as_good']}, worse {counts['worse']}, "
          f"different meaning {counts['different_meaning']}. "
          f"IPA wrong {sum(not r['verdict']['ipa_ok'] for r in rows.values())}, "
          f"HIGHLIGHT wrong {sum(not r['verdict']['highlight_ok'] for r in rows.values())}, "
          f"padding lines {sum(d['verdict'] == 'padding' for r in rows.values() for d in r['verdict']['details'])}, "
          f"missing details {sum(bool(r['verdict']['missing_detail'].strip()) for r in rows.values())}. "
          f"Judge cost ${sum(r['cost_usd'] for r in rows.values()):.2f}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("round")
    ap.add_argument("--explain-from")
    ap.add_argument("--ids", nargs="*", type=int)
    ap.add_argument("--report", action="store_true")
    ap.add_argument("--old-format", action="store_true", help="the round used the old prompt: no More")
    args = ap.parse_args()
    if not args.report:
        load_key()
        client = anthropic.Anthropic()
        res = load(args.round, args.explain_from)
        done = set()
        if OUT.exists():
            done = {json.loads(l)["id"] for l in OUT.read_text(encoding="utf-8").splitlines()
                    if json.loads(l)["round"] == args.round}
        lock = threading.Lock()

        def one(sid):
            if sid in done:
                return
            ex = res[("Explain", sid, "Persian")]
            mo = {"text": "(none)"} if args.old_format else res[("More", sid, "Persian")]
            try:
                v, c, served, key_kind = judge(client, sid, ex["text"], mo["text"], args.old_format)
            except (anthropic.APIError, json.JSONDecodeError, StopIteration) as e:
                print(f"#{sid} judge failed: {e}", flush=True)
                return
            with lock:
                with OUT.open("a", encoding="utf-8") as f:
                    f.write(json.dumps({"round": args.round, "id": sid, "key": key_kind, "verdict": v,
                                        "cost_usd": c, "served_by": served}, ensure_ascii=False) + "\n")
                print(f"#{sid} {v['persian']} ${c:.3f}", flush=True)

        ids = args.ids or sorted(i for (op, i, l) in res if op == "Explain" and l == "Persian")
        one(ids[0])  # write the cache once
        with ThreadPoolExecutor(6) as pool:
            list(pool.map(one, ids[1:]))
    report(args.round)


if __name__ == "__main__":
    main()
