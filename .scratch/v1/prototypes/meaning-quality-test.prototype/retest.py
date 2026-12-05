"""PROTOTYPE (throwaway): re-test the minimal Explanation (ticket 17) on Sonnet 5.5, effort low.

For each sentence: one Explain call, then one More call that is given the Explain answer.
Appends one JSON line per call to retest-results.jsonl, tagged with --round, and skips calls
already done in that round, so it can be stopped and re-run. The API key is read from .env.

    python retest.py --round r1                       # the 54 sentences, Persian
    python retest.py --round r1 --ids 6 29            # a few sentences
    python retest.py --round r1 --langs English --ids 6 20 29 36    # English format check
    python retest.py --round r1 --another --ids 1 6 29 36           # "Another meaning" check
"""
import argparse
import json
import threading
import time
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from pathlib import Path

import anthropic

from run import SETUPS, cost, load_key

HERE = Path(__file__).resolve().parent
RESULTS = HERE / "retest-results.jsonl"
SENTENCES = json.loads((HERE / "sentences.json").read_text(encoding="utf-8"))
SETUP = SETUPS["B"]  # Sonnet 5.5, effort low, adaptive thinking, server-side refusal fallback
MAX_TOKENS = 3000


MORE_REMINDER = {
    "Persian": "Write EXAMPLE and TRANSLATION. Add DIFFERENCE or WATCH OUT only if one of the cases listed for it applies; otherwise stop after TRANSLATION.",
    "English": "Write EXAMPLE. Add DETAIL or WATCH OUT only if one of the cases listed for it applies; otherwise stop after EXAMPLE.",
}
EXPLAIN_REMINDER = {
    "Persian": "Write the seven Explain lines once, then stop. EQUIVALENTS and IN THIS SENTENCE are in Persian script only.",
    "English": "Write the six Explain lines once, then stop.",
}
OPTS = {"more_effort": None, "reminder": False}


def user_turn(op, lang, marked, extra=None):
    if OPTS.get("old"):  # the approved prompt from the Meaning quality test, sent as it was then
        return f"<sentence>{marked}</sentence>"
    parts = [f"Operation: {op}", f"Explanation Language: {lang}", f"<sentence>{marked}</sentence>"]
    if op == "More":
        parts.append(f"<explanation>\n{extra}\n</explanation>")
        if OPTS["reminder"]:
            parts.append(MORE_REMINDER[lang])
    elif op == "Explain" and OPTS.get("explain_reminder"):
        parts.append(EXPLAIN_REMINDER[lang])
    elif op == "Another meaning":
        parts.append(f"<rejected>\n{extra}\n</rejected>")
    return "\n".join(parts)


def call(client, system, op, lang, s, extra=None):
    req = dict(
        model=SETUP["model"],
        max_tokens=MAX_TOKENS,
        system=[
            {"type": "text", "text": system, "cache_control": {"type": "ephemeral", "ttl": "1h"}},
            {"type": "text", "text": f"Explanation Language: {lang}"},
        ],
        messages=[{"role": "user", "content": user_turn(op, lang, s["marked"], extra)}],
        betas=["server-side-fallback-2026-07-01"],
        fallbacks="default",
        **SETUP["params"],
    )
    if op == "More" and OPTS["more_effort"]:
        req["output_config"] = {"effort": OPTS["more_effort"]}
    if op == "Explain" and OPTS.get("explain_effort"):
        req["output_config"] = {"effort": OPTS["explain_effort"]}
    rec = {"op": op, "id": s["id"], "lang": lang, "model": SETUP["model"],
           "ts": datetime.now(timezone.utc).isoformat(timespec="seconds")}
    t0 = time.perf_counter()
    first_text = None
    try:
        with client.beta.messages.stream(**req) as stream:
            for event in stream:
                if (first_text is None and event.type == "content_block_delta"
                        and event.delta.type == "text_delta" and event.delta.text.strip()):
                    first_text = time.perf_counter() - t0
            msg = stream.get_final_message()
        usage = msg.usage.to_dict()
        measured, steady = cost(SETUP["model"], usage)
        rec.update(
            text="".join(b.text for b in msg.content if b.type == "text").strip(),
            stop_reason=msg.stop_reason, served_by=msg.model,
            fallback_ran=any(getattr(e, "type", "") == "fallback_message" for e in (msg.usage.iterations or [])),
            ttft_s=round(first_text, 3) if first_text is not None else None,
            total_s=round(time.perf_counter() - t0, 3),
            usage=usage, cost_usd=measured, steady_cost_usd=steady,
        )
    except anthropic.APIStatusError as e:
        rec["error"] = f"{type(e).__name__} {e.status_code}: {e.message}"
    except anthropic.APIConnectionError as e:
        rec["error"] = f"connection: {e}"
    return rec


def ok(r):
    return r and "error" not in r and r.get("stop_reason") == "end_turn"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--round", required=True)
    ap.add_argument("--prompt", default="system-prompt-v2.txt")
    ap.add_argument("--ids", nargs="*", type=int)
    ap.add_argument("--langs", nargs="*", default=["Persian"])
    ap.add_argument("--another", action="store_true", help="run Another meaning on each Explain answer")
    ap.add_argument("--workers", type=int, default=4)
    ap.add_argument("--explain-from", help="reuse the Explain answers of this round; only More runs")
    ap.add_argument("--more-effort")
    ap.add_argument("--reminder", action="store_true", help="end the More request with a one-line reminder")
    ap.add_argument("--explain-effort")
    ap.add_argument("--old", action="store_true", help="the old approved prompt, Explain only (no More)")
    args = ap.parse_args()
    if args.old:
        args.prompt = "system-prompt.txt"
    OPTS.update(more_effort=args.more_effort, reminder=args.reminder, explain_effort=args.explain_effort,
                old=args.old)
    system = (HERE / args.prompt).read_text(encoding="utf-8")
    load_key()
    client = anthropic.Anthropic()

    done = {}
    if RESULTS.exists():
        for line in RESULTS.read_text(encoding="utf-8").splitlines():
            r = json.loads(line)
            if r.get("round") == args.round and ok(r):
                done[(r["op"], r["id"], r["lang"])] = r
            elif args.explain_from and r.get("round") == args.explain_from and r["op"] == "Explain" and ok(r):
                done.setdefault(("Explain", r["id"], r["lang"]), r)
    sentences = [s for s in SENTENCES if not args.ids or s["id"] in args.ids]
    lock = threading.Lock()
    spent = [0.0]

    def save(rec):
        rec["round"], rec["prompt"] = args.round, args.prompt
        rec["more_effort"], rec["reminder"] = args.more_effort, args.reminder
        rec["explain_effort"] = args.explain_effort
        with lock:
            with RESULTS.open("a", encoding="utf-8") as f:
                f.write(json.dumps(rec, ensure_ascii=False) + "\n")
            spent[0] += rec.get("cost_usd", 0)
            print(f"#{rec['id']:>2} {rec['lang']:<7} {rec['op']:<15} {rec.get('error') or rec.get('stop_reason'):<10} "
                  f"first words {rec.get('ttft_s')} s, all {rec.get('total_s')} s, ${rec.get('cost_usd', 0):.4f}", flush=True)
        return rec

    def one(s, lang):
        explain = done.get(("Explain", s["id"], lang)) or save(call(client, system, "Explain", lang, s))
        if not ok(explain) or args.old:
            return
        if args.another:
            if ("Another meaning", s["id"], lang) not in done:
                save(call(client, system, "Another meaning", lang, s, explain["text"]))
        elif ("More", s["id"], lang) not in done:
            save(call(client, system, "More", lang, s, explain["text"]))

    # Warm the cache with one call first, so the parallel calls all read it.
    jobs = [(s, lang) for lang in args.langs for s in sentences]
    if jobs:
        one(*jobs[0])
    with ThreadPoolExecutor(args.workers) as pool:
        list(pool.map(lambda j: one(*j), jobs[1:]))
    print(f"Spent ${spent[0]:.3f}")


if __name__ == "__main__":
    main()
