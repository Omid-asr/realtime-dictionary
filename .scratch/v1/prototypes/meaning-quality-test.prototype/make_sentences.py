"""PROTOTYPE (throwaway): turn notes/hard-sentences.md into sentences.json.

Each item keeps the user's reviewed reference answer, so the rating page can show it.
The tapped word is marked [[like this]] in `marked`, which is what the model sees.
"""
import json
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[3] / "notes" / "hard-sentences.md"

text = SOURCE.read_text(encoding="utf-8")
items = []
category = ""
for block in re.split(r"\n(?=## |### )", text):
    head = block.splitlines()[0]
    if head.startswith("## ") and re.match(r"## [A-Z]\. ", head):
        category = head[3:].strip()
        continue
    m = re.match(r"### (\d+)\. (.+)", head)
    if not m:
        continue

    def field(label):
        f = re.search(r"- \*\*" + re.escape(label) + r":\*\* (.+)", block)
        return f.group(1).strip() if f else ""

    persian = re.search(r"<div dir=\"rtl\">(.*?)</div>", block, re.S)
    sentence = field("Sentence")
    tap = field("Tap")
    hits = list(re.finditer(r"(?<![A-Za-z])" + re.escape(tap) + r"(?![A-Za-z])", sentence, re.I))
    if len(hits) != 1:
        raise SystemExit(f"Sentence {m.group(1)}: tapped word {tap!r} found {len(hits)} times")
    h = hits[0]
    items.append({
        "id": int(m.group(1)),
        "title": m.group(2).strip(),
        "category": category,
        "sentence": sentence,
        "tap": tap,
        "marked": sentence[: h.start()] + "[[" + h.group(0) + "]]" + sentence[h.end():],
        "expected_expression": field("Expression"),
        "expected_meaning": field("Meaning here"),
        "why_tricky": field("Why it's tricky"),
        "reference_persian": persian.group(1).strip() if persian else "",
    })

(HERE / "sentences.json").write_text(json.dumps(items, ensure_ascii=False, indent=1), encoding="utf-8")
print(f"{len(items)} sentences written; ids {items[0]['id']}..{items[-1]['id']}")
