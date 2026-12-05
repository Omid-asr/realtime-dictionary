# Re-test of the minimal Explanation: summary

Ticket: [Re-test the minimal Explanation](../../issues/17-retest-minimal-explanation.md). Run on 2026-12-05 by Claude alone.

- Final prompt: [system-prompt-v2.txt](system-prompt-v2.txt) (5,675 tokens, cached for 1 hour). The More request ends with a one-line reminder (`MORE_REMINDER` in [retest.py](retest.py)).
- Model: Sonnet 5.5, effort low, adaptive thinking (it never thought: 0 thinking tokens), server-side refusal fallback.
- Scripts: [retest.py](retest.py) runs the Test Set, [retest_check.py](retest_check.py) does the automatic checks, [retest_judge.py](retest_judge.py) has Opus 5.5 compare each answer with the answer key. Raw data: `retest-results.jsonl`, `retest-judge.jsonl`.

## Persian quality: Opus 5.5 against the answer key

| Round | What changed | As good | Worse | Different meaning |
|---|---|---|---|---|
| r5 | first full check | 33 | 21 | 0 |
| r6 | stricter equivalents, HIGHLIGHT keeps articles, literal Expression is the plain word | 34 | 20 | 0 |
| **r8 (final)** | linking /r/ allowed in the pronunciation | **33** | **21** | **0** |
| old1 | **the approved prompt, run again unchanged** | 30 | 22 | 2 (#29, #34) |

The last row is the noise floor. The answer key is one sample of the model's answers. A fresh run of the same, approved prompt gives different equivalents each time, and Opus marks about 40% of them "worse" than the approved one. Most "worse" flags in every round are a weak or invented equivalent («نون و پنیر» for "a piece of cake", «لمس انسانی» for "the personal touch", «پته‌ی چیزی را ریختن روی آب» for "let the cat out of the bag"). Both prompts make them. So the minimal Explanation keeps the Persian quality, and it gave no answer with a wrong meaning.

## The other checks (final round)

| Check | Result |
|---|---|
| Literal traps 29 and 30 | both read literally (the approved prompt missed #29 again in its re-run) |
| British IPA | 49/54 right; the 5 misses come from a too-small Expression (`great` for "Oh great", `Sherlock` for "Nice work, Sherlock"), not from the transcription |
| HIGHLIGHT | 47/54 right; misses leave out `take` in "take … with a pinch of salt" (#28, #36), `can` in "can take it or leave it", `Oh`, `Nice work` |
| More: Detail lines | in 10/54 answers (the old prompt wrote WATCH OUT in 54/54); Opus calls 5 of them padding and misses 7 it would have written |
| Format | 52/54 clean; #35 kept the `[[ ]]` marks in HIGHLIGHT; #40 leaked a Latin-letter draft into EQUIVALENTS |
| English and "Another meaning" (4 sentences each) | right format; "Another meaning" says `NO OTHER READING` where there is none |

How the Detail lines came down: the rules alone (r1 to r3) left them in 38 to 46 of 54 answers. The one-line reminder at the end of the More request brought them to 7 to 11. Effort medium for More added padding, and effort medium for Explain produced no thinking at all, so both stay at low.

## Cost and speed (final round, 54 Persian Lookups)

| | First words: median / slowest 10% / slowest | Whole answer: median / slowest 10% | Output tokens | Cost per call |
|---|---|---|---|---|
| Explain (first view) | 0.84 s / 1.04 s / 1.47 s | 2.79 s / 3.04 s | 250 | $0.0032 |
| More | 0.82 s / 1.05 s / 1.25 s | 1.86 s / 2.58 s | 100 | $0.0026 |

Both speed targets of the Quality bar are met: first words within ~1.5 s, the first view within ~3 s.

**A month** (900 Lookups, one More in five, 90 cache writes of the 5,675-token prompt): $2.91 + $0.46 + $1.99 = **about $5.40**, not the estimated ~$3. A first view is cheaper than before ($0.0032 against $0.0043), but the prompt grew from 3,341 to 5,675 tokens, so the hourly cache writes cost more. The old shape was about $5.05 a month without Examples.

**This re-test cost $8.22:** $3.00 for the Sonnet runs and $5.22 for the Opus checks (four full checks at about $1.30 each).
