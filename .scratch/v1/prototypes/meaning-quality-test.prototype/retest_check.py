"""PROTOTYPE (throwaway): automatic checks and numbers for one re-test round (ticket 17).

    python retest_check.py r1

Checks the labelled lines, HIGHLIGHT against the sentence, literal traps 29 and 30, Persian spelling,
how often More writes DIFFERENCE / DETAIL / WATCH OUT, and cost and speed.
"""
import json
import re
import statistics as st
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
SENTENCES = {s["id"]: s for s in json.loads((HERE / "sentences.json").read_text(encoding="utf-8"))}
EXPLAIN = {"Persian": ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS", "IN THIS SENTENCE"],
           "English": ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "IN THIS SENTENCE"]}
MORE_ORDER = ["EXAMPLE", "TRANSLATION", "DIFFERENCE", "DETAIL", "WATCH OUT"]
KINDS = {"phrasal verb", "idiom", "proverb", "fixed phrase", "compound word", "slang", "sarcasm",
         "understatement", "word", "literal"}
REGISTERS = {"informal", "formal", "British", "American"}
LABEL = re.compile(r"^([A-Z][A-Z ]+):\s?(.*)$")


def lines(text):
    out = []
    for raw in text.splitlines():
        if raw.strip():
            m = LABEL.match(raw.strip())
            out.append((m.group(1), m.group(2)) if m else (None, raw))
    return out


def load(round_, explain_from=None):
    """The newest record per call in this round; Explain answers can come from another round."""
    latest, borrowed = {}, {}
    for line in (HERE / "retest-results.jsonl").read_text(encoding="utf-8").splitlines():
        r = json.loads(line)
        if r.get("round") == round_:
            latest[(r["op"], r["id"], r["lang"])] = r
        elif explain_from and r.get("round") == explain_from and r["op"] == "Explain":
            borrowed[(r["op"], r["id"], r["lang"])] = r
    return {**borrowed, **latest}


def highlight_problem(h, s):
    """Each part must appear in the sentence, in order, and the marked word must be in one part."""
    sentence, tap = s["sentence"], s["tap"]
    parts = [p.strip() for p in h.split("|")]
    pos = 0
    for p in parts:
        i = sentence.find(p, pos)
        if not p or i < 0:
            return f"'{p}' not found in order"
        pos = i + len(p)
    if not any(re.search(rf"\b{re.escape(tap)}\b", p, re.I) for p in parts):
        return f"marked word '{tap}' missing"
    return None


def check_explain(r, s, lang):
    probs = []
    ls = lines(r["text"])
    got = [l for l, _ in ls]
    if got != EXPLAIN[lang]:
        probs.append(f"lines {got}")
    d = dict(ls)
    if "HIGHLIGHT" in d and (p := highlight_problem(d["HIGHLIGHT"], s)):
        probs.append(f"HIGHLIGHT {p}")
    kind = [k.strip() for k in d.get("KIND", "").split(",")]
    if kind and (kind[0] not in KINDS or any(k not in REGISTERS for k in kind[1:])):
        probs.append(f"KIND '{d.get('KIND')}'")
    pr = d.get("PRONUNCIATION", "")
    if not (pr.startswith("/") and pr.endswith("/")):
        probs.append(f"PRONUNCIATION '{pr}'")
    if s["id"] in (29, 30) and kind[0] != "literal" and "اصطلاح نیست" not in d.get("MEANING", ""):
        probs.append(f"literal trap read as '{d.get('KIND')}'")
    if lang == "Persian":
        persian = " ".join(v for k, v in ls if k in ("MEANING", "EQUIVALENTS", "IN THIS SENTENCE"))
        if re.search("[يك]", persian):
            probs.append("Arabic ي or ك")
        if re.search(r"[0-9]", re.sub(r"[A-Za-z][A-Za-z0-9 '\-]*", "", persian)):
            probs.append("Latin digits in Persian")
        if re.search("[A-Za-z]", d.get("EQUIVALENTS", "")):
            probs.append("Latin letters in EQUIVALENTS")
        if "(" in d.get("EQUIVALENTS", "") or "（" in d.get("EQUIVALENTS", ""):
            probs.append("note in EQUIVALENTS")
        n_eq = len(re.findall("«", d.get("EQUIVALENTS", "")))
        if not 1 <= n_eq <= 3:
            probs.append(f"{n_eq} equivalents")
    return probs


def check_more(r, lang):
    probs = []
    ls = lines(r["text"])
    got = [l for l, _ in ls]
    allowed = [l for l in MORE_ORDER if not (lang == "English" and l in ("TRANSLATION", "DIFFERENCE"))
               and not (lang == "Persian" and l == "DETAIL")]
    if None in got or any(l not in allowed for l in got) or got != sorted(got, key=allowed.index):
        probs.append(f"lines {got}")
    need = ["EXAMPLE"] + (["TRANSLATION"] if lang == "Persian" else [])
    if any(l not in got for l in need):
        probs.append("missing EXAMPLE/TRANSLATION")
    if any(l in ("DIFFERENCE", "DETAIL", "WATCH OUT") and len(v.strip()) < 15 for l, v in ls):
        probs.append("empty optional line")
    if "[[" not in dict(ls).get("EXAMPLE", ""):
        probs.append("EXAMPLE not marked")
    return probs, [l for l in got if l in ("DIFFERENCE", "DETAIL", "WATCH OUT")]


def pct(xs, q):
    xs = sorted(xs)
    return xs[min(len(xs) - 1, int(round(q * (len(xs) - 1))))]


def main(round_, explain_from=None):
    res = load(round_, explain_from)
    for lang in ("Persian", "English"):
        ids = sorted(i for (op, i, l) in res if op == "Explain" and l == lang)
        if not ids:
            continue
        print(f"\n== {round_} {lang}: {len(ids)} sentences")
        bad = 0
        detail_counts = {"DIFFERENCE": 0, "DETAIL": 0, "WATCH OUT": 0}
        with_any = 0
        for i in ids:
            s = SENTENCES[i]
            ex = res[("Explain", i, lang)]
            mo = res.get(("More", i, lang))
            probs = check_explain(ex, s, lang) if "text" in ex else [ex.get("error", "no text")]
            if mo and "text" in mo:
                p2, extra = check_more(mo, lang)
                probs += [f"More: {p}" for p in p2]
                for l in extra:
                    detail_counts[l] += 1
                with_any += bool(extra)
            for r in (ex, mo):
                if r and r.get("fallback_ran"):
                    probs.append(f"{r['op']} served by fallback {r.get('served_by')}")
            if probs:
                bad += 1
                print(f"  #{i} {s['title']}: " + "; ".join(probs))
        print(f"  automatic problems: {bad}/{len(ids)} sentences")
        n_more = sum(1 for i in ids if ("More", i, lang) in res)
        if n_more:
            print(f"  More with any Detail line: {with_any}/{n_more}; " +
                  ", ".join(f"{k} {v}" for k, v in detail_counts.items()))
        for op in ("Explain", "More"):
            rs = [res[(op, i, lang)] for i in ids if (op, i, lang) in res and "usage" in res[(op, i, lang)]]
            if not rs:
                continue
            t1 = [r["ttft_s"] for r in rs if r.get("ttft_s")]
            tt = [r["total_s"] for r in rs]
            out = [r["usage"]["output_tokens"] for r in rs]
            print(f"  {op}: first words median {st.median(t1):.2f} s, slowest 10% {pct(t1, .9):.2f} s, max {max(t1):.2f} s; "
                  f"whole answer median {st.median(tt):.2f} s, slowest 10% {pct(tt, .9):.2f} s; "
                  f"output tokens median {st.median(out):.0f}; cost per call ${st.mean(r['steady_cost_usd'] for r in rs):.4f}")


if __name__ == "__main__":
    main(*(sys.argv[1:] or ["r1"]))
