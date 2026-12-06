"""PROTOTYPE (throwaway): the Test Set check after ticket 06 (instructions version 4).

Runs Explain on the 54 Test Set sentences and the 13 new ones (names, abbreviations, foreign
words, text that isn't English, a long sentence) with the tray app's own instructions and
request shape. Checks the answers automatically, then has Opus 5.5 compare the meaning with
the answer key (the 54) or with the expected meaning (the 13). Appends to
retest-results.jsonl and retest-judge.jsonl as round "v4"; a re-run skips what is done.

    python retest_v4.py            # run, check, judge, report
    python retest_v4.py --report   # only the report
"""
import argparse
import json
import re
import threading
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import anthropic

from retest import RESULTS, call, ok
from retest_check import highlight_problem, lines
from retest_judge import answer_key
from run import cost, load_key

HERE = Path(__file__).resolve().parent
ROUND = "v4"
PROMPT = HERE.parents[3] / "tray/src/RealtimeDictionary/MeaningEngine/Prompts/system-prompt-v4.txt"
JUDGE_OUT = HERE / "retest-judge.jsonl"
JUDGE_MODEL = "claude-opus-5-5"
OLD = {s["id"]: s for s in json.loads((HERE / "sentences.json").read_text(encoding="utf-8"))}
NEW = {s["id"]: s for s in json.loads((HERE / "sentences-names-and-other-texts.json").read_text(encoding="utf-8"))}
ALL = {**OLD, **NEW}
EXPLAIN_LINES = ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS"]

JUDGE_SYSTEM = """You check answers from a pop-up English dictionary for one reader, an advanced learner whose first language is Persian. The dictionary's instructions were changed to handle names, abbreviations, foreign words and text that isn't English. Say whether the new answer gives the right meaning. Be strict about meaning and nuance and relaxed about wording: different but equally natural and accurate Persian is fine.

By design, the first view has only EXPRESSION, HIGHLIGHT, PRONUNCIATION, KIND, MEANING and EQUIVALENTS: no Persian version of the sentence, no notes after the equivalents, no DIFFERENCE, WATCH OUT or example. An answer key may have those; never count their absence against the new answer.

Checks:
1. persian:
   - as_good: the same Sense and nuance as the key (or the expected meaning), natural Persian, every equivalent usable in this sentence.
   - worse: the same Sense, but it loses nuance, sounds clearly less natural, or lists an equivalent that would mislead the reader.
   - different_meaning: a different Sense or Expression, a literal reading where an idiom is meant or the reverse, or (for a name) facts the text doesn't support stated as if known.
2. expression_ok: the Expression and its dictionary form are right for this sentence.
3. highlight_ok: HIGHLIGHT names exactly the words of the sentence that make up the Expression.
4. kind_ok: KIND fits. "name" only for a plain name (a person, a place, a company) that is not used with a meaning of its own; "abbreviation" for an abbreviation; a foreign word or phrase has its language right after the kind.

Write the reasons briefly, in English."""

JUDGE_SCHEMA = {
    "type": "object",
    "properties": {
        "persian": {"type": "string", "enum": ["as_good", "worse", "different_meaning"]},
        "persian_reason": {"type": "string"},
        "expression_ok": {"type": "boolean"},
        "highlight_ok": {"type": "boolean"},
        "kind_ok": {"type": "boolean"},
        "notes": {"type": "string"},
    },
    "required": ["persian", "persian_reason", "expression_ok", "highlight_ok", "kind_ok", "notes"],
    "additionalProperties": False,
}


def latest():
    out = {}
    for line in RESULTS.read_text(encoding="utf-8").splitlines():
        r = json.loads(line)
        if r.get("round") == ROUND and r["op"] == "Explain" and ok(r):
            out[r["id"]] = r
    return out


def run_explains(client, system):
    done = latest() if RESULTS.exists() else {}
    lock = threading.Lock()
    spent = [0.0]

    def one(sid):
        if sid in done:
            return
        rec = call(client, system, "Explain", "Persian", ALL[sid])
        rec["round"], rec["prompt"] = ROUND, "tray system-prompt-v4.txt"
        with lock:
            with RESULTS.open("a", encoding="utf-8") as f:
                f.write(json.dumps(rec, ensure_ascii=False) + "\n")
            spent[0] += rec.get("cost_usd", 0)
            print(f"#{sid:>2} Explain {rec.get('error') or rec.get('stop_reason')} ${rec.get('cost_usd', 0):.4f}", flush=True)

    ids = sorted(ALL)
    one(ids[0])  # write the cache once
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(one, ids[1:]))
    print(f"Explain spent ${spent[0]:.3f}")


def kind_of(d):
    return [k.strip() for k in d.get("KIND", "").split(",")]


def auto_problems(sid, text):
    s = ALL[sid]
    ls = lines(text)
    d = dict(ls)
    got = [l for l, _ in ls]
    probs = []
    if sid in NEW and s["expected_kind"] == "none":
        if got != ["NO EXPLANATION"]:
            probs.append(f"expected only NO EXPLANATION, got {got}")
        return probs
    if "NO EXPLANATION" in got:
        return [f"said NO EXPLANATION: {d['NO EXPLANATION']}"]
    if got != EXPLAIN_LINES:
        probs.append(f"lines {got}")
    if "HIGHLIGHT" in d and (p := highlight_problem(d["HIGHLIGHT"], s)):
        probs.append(f"HIGHLIGHT {p}")
    kind = kind_of(d)
    if sid in OLD:
        if kind[0] == "name":
            probs.append(f"taken for a name: KIND '{d.get('KIND')}'")
        if kind[0] == "abbreviation":
            probs.append(f"taken for an abbreviation: KIND '{d.get('KIND')}'")
    else:
        expected = [k.strip() for k in s["expected_kind"].split(",")]
        if kind[0] != expected[0]:
            probs.append(f"KIND '{d.get('KIND')}', expected '{s['expected_kind']}'")
        elif expected[1:] and expected[1] not in kind[1:]:
            probs.append(f"KIND '{d.get('KIND')}' lacks the language '{expected[1]}'")
    if re.search("[A-Za-z]", d.get("EQUIVALENTS", "")):
        probs.append("Latin letters in EQUIVALENTS")
    if re.search("[يك]", d.get("MEANING", "") + d.get("EQUIVALENTS", "")):
        probs.append("Arabic ي or ك")
    return probs


def judge(client, sid, text):
    s = ALL[sid]
    if sid in OLD:
        key_kind, key = answer_key(sid)
        key_block = f'<answer_key source="{key_kind}">\n{key}\n</answer_key>'
        note = f"Expected Expression: {s['expected_expression']}. Meaning here: {s['expected_meaning']} Why it is tricky: {s['why_tricky']}"
    else:
        key_kind, key_block = "expected meaning", ""
        note = (f"Expected Expression: {s['expected_expression']}. Expected KIND: {s['expected_kind']}. "
                f"Meaning here: {s['expected_meaning']} Why it is tricky: {s['why_tricky']}")
    user = f"<sentence>{s['marked']}</sentence>\n<test_note>{note}</test_note>\n\n{key_block}\n\n<new_first_view>\n{text}\n</new_first_view>"
    with client.beta.messages.stream(
        model=JUDGE_MODEL, max_tokens=16000,
        system=[{"type": "text", "text": JUDGE_SYSTEM, "cache_control": {"type": "ephemeral"}}],
        messages=[{"role": "user", "content": user}],
        output_config={"effort": "high", "format": {"type": "json_schema", "schema": JUDGE_SCHEMA}},
        betas=["server-side-fallback-2026-07-01"], fallbacks="default",
    ) as stream:
        msg = stream.get_final_message()
    verdict = json.loads(next(b.text for b in msg.content if b.type == "text"))
    return verdict, cost(JUDGE_MODEL, msg.usage.to_dict())[0], msg.model, key_kind


def judged():
    out = {}
    if JUDGE_OUT.exists():
        for line in JUDGE_OUT.read_text(encoding="utf-8").splitlines():
            r = json.loads(line)
            if r["round"] == ROUND:
                out[r["id"]] = r
    return out


def run_judge(client, answers):
    done = judged()
    lock = threading.Lock()

    def one(sid):
        if sid in done or (sid in NEW and ALL[sid]["expected_kind"] == "none"):
            return
        try:
            v, c, served, key_kind = judge(client, sid, answers[sid]["text"])
        except (anthropic.APIError, json.JSONDecodeError, StopIteration) as e:
            print(f"#{sid} judge failed: {e}", flush=True)
            return
        with lock:
            with JUDGE_OUT.open("a", encoding="utf-8") as f:
                f.write(json.dumps({"round": ROUND, "id": sid, "key": key_kind, "verdict": v,
                                    "cost_usd": c, "served_by": served}, ensure_ascii=False) + "\n")
            print(f"#{sid} {v['persian']} ${c:.3f}", flush=True)

    ids = sorted(answers)
    one(ids[0])
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(one, ids[1:]))


def report(answers):
    verdicts = judged()
    counts = {"as_good": 0, "worse": 0, "different_meaning": 0}
    print("\n== Automatic problems")
    for sid in sorted(answers):
        if probs := auto_problems(sid, answers[sid]["text"]):
            print(f"  #{sid} {ALL[sid]['title']}: " + "; ".join(probs))
    print("\n== Judge flags other than 'worse'")
    for sid in sorted(verdicts):
        v = verdicts[sid]["verdict"]
        counts[v["persian"]] += 1
        f = []
        if v["persian"] == "different_meaning":
            f.append(f"DIFFERENT MEANING: {v['persian_reason']}")
        for k in ("expression_ok", "highlight_ok", "kind_ok"):
            if not v[k]:
                f.append(f"{k} false: {v['notes']}")
        if f:
            print(f"  #{sid} {ALL[sid]['title']}")
            for x in f:
                print(f"     {x}")
    missing = sorted(set(answers) - set(ALL)) + sorted(set(ALL) - set(answers))
    print(f"\n{len(answers)} answered (missing: {missing or 'none'}); judged {len(verdicts)}: "
          f"as good {counts['as_good']}, worse {counts['worse']}, different meaning {counts['different_meaning']}.")
    sonnet = sum(r.get("cost_usd", 0) for r in answers.values())
    opus = sum(r["cost_usd"] for r in verdicts.values())
    print(f"Cost: Sonnet ${sonnet:.2f}, Opus ${opus:.2f}, total ${sonnet + opus:.2f}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--report", action="store_true")
    args = ap.parse_args()
    if not args.report:
        load_key()
        client = anthropic.Anthropic()
        run_explains(client, PROMPT.read_text(encoding="utf-8"))
        run_judge(client, latest())
    report(latest())


if __name__ == "__main__":
    main()
