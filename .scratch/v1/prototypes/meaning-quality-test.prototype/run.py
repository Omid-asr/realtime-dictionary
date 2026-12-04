"""PROTOTYPE (throwaway): run the test sentences through the Meaning Engine setups.

Appends one JSON line per Lookup to results.jsonl and skips Lookups already there,
so it can be stopped and re-run. The API key is read from the project's .env and never printed.

    python run.py                       # everything
    python run.py --ids 6 29 --langs English --setups C   # a small smoke test
"""
import argparse
import json
import os
import threading
import time
from datetime import datetime, timezone
from pathlib import Path

import anthropic

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
RESULTS = HERE / "results.jsonl"
SYSTEM = (HERE / "system-prompt.txt").read_text(encoding="utf-8")
SENTENCES = json.loads((HERE / "sentences.json").read_text(encoding="utf-8"))
LANGS = ["English", "Persian"]
MAX_TOKENS = 3000

# Prices in US$ per million tokens: input, 1-hour cache write, 5-minute cache write, cache read, output.
PRICES = {
    "claude-opus-5-5": (4.00, 8.00, 5.00, 0.20, 20.00),
    "claude-sonnet-5-5": (2.00, 4.00, 2.50, 0.10, 10.00),
    "claude-haiku-5-5": (0.10, 0.20, 0.125, 0.01, 0.50),
}

# The three candidates from the "Meaning Engine options" research.
# A and B use the server-side refusal fallback; any answer served by another model is flagged.
SETUPS = {
    "A": {"label": "Opus 5.5, effort low", "model": "claude-opus-5-5",
          "params": {"output_config": {"effort": "low"}}, "fallback": True},
    "B": {"label": "Sonnet 5.5, effort low", "model": "claude-sonnet-5-5",
          "params": {"output_config": {"effort": "low"}, "thinking": {"type": "adaptive"}}, "fallback": True},
    "C": {"label": "Haiku 5.5, thinking off", "model": "claude-haiku-5-5",
          "params": {"output_config": {"effort": "medium"}, "thinking": {"type": "disabled"}}, "fallback": False},
}


def load_key():
    for line in (PROJECT / ".env").read_text(encoding="utf-8").splitlines():
        if line.startswith("ANTHROPIC_API_KEY="):
            os.environ["ANTHROPIC_API_KEY"] = line.split("=", 1)[1].strip().strip('"')
            return
    raise SystemExit("No ANTHROPIC_API_KEY line in .env")


def cost(model, u):
    p_in, p_w1h, p_w5m, p_read, p_out = PRICES[model]
    cc = u.get("cache_creation") or {}
    w1h = cc.get("ephemeral_1h_input_tokens", 0) or 0
    w5m = cc.get("ephemeral_5m_input_tokens", 0) or 0
    if not (w1h or w5m):
        w1h = u.get("cache_creation_input_tokens", 0) or 0
    read = u.get("cache_read_input_tokens", 0) or 0
    fresh = u.get("input_tokens", 0) or 0
    out = u.get("output_tokens", 0) or 0
    measured = (fresh * p_in + w1h * p_w1h + w5m * p_w5m + read * p_read + out * p_out) / 1e6
    # What the same Lookup costs once the system prompt is already in the cache (the normal case).
    steady = (fresh * p_in + (w1h + w5m + read) * p_read + out * p_out) / 1e6
    return round(measured, 6), round(steady, 6)


def one_lookup(client, key, s, lang):
    setup = SETUPS[key]
    req = dict(
        model=setup["model"],
        max_tokens=MAX_TOKENS,
        system=[
            {"type": "text", "text": SYSTEM, "cache_control": {"type": "ephemeral", "ttl": "1h"}},
            {"type": "text", "text": f"Explanation Language: {lang}"},
        ],
        messages=[{"role": "user", "content": f"<sentence>{s['marked']}</sentence>"}],
        **setup["params"],
    )
    if setup["fallback"]:
        req.update(betas=["server-side-fallback-2026-07-01"], fallbacks="default")
    rec = {"setup": key, "label": setup["label"], "model": setup["model"], "id": s["id"], "lang": lang,
           "ts": datetime.now(timezone.utc).isoformat(timespec="seconds")}
    t0 = time.perf_counter()
    first_event = first_text = None
    try:
        with client.beta.messages.stream(**req) as stream:
            for event in stream:
                now = time.perf_counter() - t0
                if first_event is None:
                    first_event = now
                if (first_text is None and event.type == "content_block_delta"
                        and event.delta.type == "text_delta" and event.delta.text.strip()):
                    first_text = now
            msg = stream.get_final_message()
        total = time.perf_counter() - t0
        usage = msg.usage.to_dict()
        text = "".join(b.text for b in msg.content if b.type == "text").strip()
        fallback_ran = any(getattr(e, "type", "") == "fallback_message" for e in (msg.usage.iterations or []))
        measured, steady = cost(msg.model if msg.model in PRICES else setup["model"], usage)
        rec.update(
            text=text, stop_reason=msg.stop_reason, served_by=msg.model, fallback_ran=fallback_ran,
            ttft_s=round(first_text, 3) if first_text is not None else None,
            first_event_s=round(first_event, 3) if first_event is not None else None,
            total_s=round(total, 3), usage=usage, cost_usd=measured, steady_cost_usd=steady,
            format_ok=text.startswith("EXPRESSION:"),
        )
        if msg.stop_reason == "refusal" and msg.stop_details:
            rec["refusal_category"] = msg.stop_details.category
    except anthropic.APIStatusError as e:
        rec["error"] = f"{type(e).__name__} {e.status_code}: {e.message}"
    except anthropic.APIConnectionError as e:
        rec["error"] = f"connection: {e}"
    return rec


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--setups", nargs="*", default=list(SETUPS))
    ap.add_argument("--ids", nargs="*", type=int)
    ap.add_argument("--langs", nargs="*", default=LANGS)
    args = ap.parse_args()
    load_key()
    client = anthropic.Anthropic()

    done = set()
    if RESULTS.exists():
        for line in RESULTS.read_text(encoding="utf-8").splitlines():
            r = json.loads(line)
            if "error" not in r and r.get("stop_reason") == "end_turn":
                done.add((r["setup"], r["id"], r["lang"]))
    sentences = [s for s in SENTENCES if not args.ids or s["id"] in args.ids]
    lock = threading.Lock()
    totals = {k: [0, 0.0] for k in args.setups}

    def worker(key):
        # One thread per setup: Lookups within a setup run one after another, like a reader would.
        for lang in args.langs:
            for s in sentences:
                if (key, s["id"], lang) in done:
                    continue
                rec = one_lookup(client, key, s, lang)
                with lock:
                    with RESULTS.open("a", encoding="utf-8") as f:
                        f.write(json.dumps(rec, ensure_ascii=False) + "\n")
                    totals[key][0] += 1
                    totals[key][1] += rec.get("cost_usd", 0)
                    status = rec.get("error") or rec.get("stop_reason")
                    print(f"{key} #{s['id']:>2} {lang:<7} {status:<10} first words {rec.get('ttft_s')} s, "
                          f"${rec.get('cost_usd', 0):.4f}", flush=True)

    threads = [threading.Thread(target=worker, args=(k,)) for k in args.setups]
    for t in threads:
        t.start()
    for t in threads:
        t.join()
    for k, (n, c) in totals.items():
        print(f"Setup {k}: {n} Lookups, ${c:.3f}")


if __name__ == "__main__":
    main()
