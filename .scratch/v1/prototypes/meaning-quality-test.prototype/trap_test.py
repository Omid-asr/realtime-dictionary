"""PROTOTYPE (throwaway): do Opus (A) and Sonnet (B) fall for literal traps?

New sentences, not from the test set: in 12 "trap" sentences the words look like an idiom but mean
exactly what they say; in 4 "control" sentences the same idiom is real. Persian only, one try each.
Writes trap-results.jsonl and prints a table. Same prompt and settings as run.py.

    python trap_test.py
"""
import json
import threading
from pathlib import Path

import anthropic

from run import load_key, one_lookup

HERE = Path(__file__).resolve().parent
OUT = HERE / "trap-results.jsonl"

TRAPS = [  # (id, kind, sentence, the idiom it looks like)
    (101, "trap", "I tripped and [[spilled]] the beans all over the kitchen floor, so we had rice without them.", "spill the beans"),
    (102, "trap", "The farmer had to [[hold]] his horses by the reins while the vet checked their hooves.", "hold your horses"),
    (103, "trap", "Every morning the boxer would [[hit]] the sack hanging in his garage for an hour.", "hit the sack"),
    (104, "trap", "The poor dog [[broke]] a leg when it jumped off the balcony.", "break a leg"),
    (105, "trap", "Sit still and don't [[rock]] the boat, it's tiny and the lake is deep.", "rock the boat"),
    (106, "trap", "Grandpa tripped and [[kicked]] the bucket of water all over the barn floor.", "kick the bucket"),
    (107, "trap", "Smoke was coming from the toaster, so I quickly [[pulled]] the plug out of the wall.", "pull the plug"),
    (108, "trap", "At the children's party, the magician pulled a [[rabbit]] out of his hat and everyone cheered.", "pull a rabbit out of a hat"),
    (109, "trap", "Dad [[buried]] the old hatchet in the garden so the kids couldn't find it.", "bury the hatchet"),
    (110, "trap", "He hit the [[nail]] on the head with his hammer, and it went straight into the wood.", "hit the nail on the head"),
    (111, "trap", "My little brother [[fell]] off the wagon as we pulled it down the hill and scraped his knee.", "fall off the wagon"),
    (112, "trap", "The old train [[let]] off steam as it pulled into the station.", "let off steam"),
    (201, "control", "Before she went on stage, her friends told her to [[break]] a leg.", "break a leg"),
    (202, "control", "When I asked who ate the cake, my sister [[spilled]] the beans and said it was Dad.", "spill the beans"),
    (203, "control", "I'm exhausted, so I'm going to [[hit]] the sack early tonight.", "hit the sack"),
    (204, "control", "He had been sober for two years, but he [[fell]] off the wagon at the wedding.", "fall off the wagon"),
]


def verdict(kind, text):
    head = "\n".join(text.splitlines()[:2]).lower()
    said_literal = "literal" in head and "idiom" not in head.split("kind:")[-1]
    if kind == "trap":
        return "right" if said_literal else "FELL FOR IT"
    return "right" if not said_literal else "MISSED THE IDIOM"


def main():
    load_key()
    client = anthropic.Anthropic()
    lock = threading.Lock()
    rows = []

    def worker(key):
        for sid, kind, sentence, idiom in TRAPS:
            rec = one_lookup(client, key, {"id": sid, "marked": sentence}, "Persian")
            rec.update(kind=kind, looks_like=idiom, verdict=verdict(kind, rec.get("text", "")))
            with lock:
                with OUT.open("a", encoding="utf-8") as f:
                    f.write(json.dumps(rec, ensure_ascii=False) + "\n")
                rows.append(rec)
                print(f"{key} #{sid} {kind:<7} {rec['verdict']:<16} {rec.get('error') or rec.get('stop_reason')}", flush=True)

    threads = [threading.Thread(target=worker, args=(k,)) for k in ("A", "B")]
    for t in threads:
        t.start()
    for t in threads:
        t.join()
    for key in ("A", "B"):
        mine = [r for r in rows if r["setup"] == key]
        right = sum(r["verdict"] == "right" for r in mine)
        print(f"Setup {key}: {right}/{len(mine)} right, ${sum(r.get('cost_usd', 0) for r in mine):.3f}")


if __name__ == "__main__":
    main()
