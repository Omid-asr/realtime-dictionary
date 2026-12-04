# Meaning quality test

Type: prototype
Status: resolved
Blocked by: 04, 16
Map: [Realtime Dictionary v1](../map.md)

## Question

How good are the candidate Meaning Engine setups on the user's own test sentences? Run every sentence in `notes/hard-sentences.md` through the setups from the Meaning Engine options research, plus one more: **AI + dictionary entries**, where the matching entries from the dictionary chosen in [English–Persian dictionary data: sources and licences](16-dictionary-data.md) go into the prompt next to the sentence. This shows whether dictionary entries make the Explanations better. Run it as an A/B with the same model, with and without entries, following the test design in that ticket's Answer. Run each in English and in Persian, following the Persian rules already learned (top of `notes/hard-sentences.md`). Measure time to the first words and cost per lookup.

The user rates each answer: **3** = what a native speaker understands, **2** = close but loses nuance, **1** = wrong, and says what was missing. Uses the API key in `.env` (never printed). Deliver the ratings, the winning setup, and the draft prompt that produced it.

## Comments

**2026-12-04, round 1 under way.** The prototype is in [prototypes/meaning-quality-test.prototype/](../prototypes/meaning-quality-test.prototype/):

- `system-prompt.txt` is the draft prompt (about 3,340 tokens, cached for 1 hour). Its worked examples are not from the test set.
- `run.py` sends all 54 sentences to setups A (Opus 5.5, effort low), B (Sonnet 5.5, effort low) and C (Haiku 5.5, thinking off), in English and Persian, and writes `results.jsonl`.
- `rate.py` serves the blind rating page at http://localhost:8765 and saves to `ratings.json`. Start it again with `.venv/Scripts/python rate.py` from that folder; the `.venv` folder is local only. If it is missing, run `python -m venv .venv` and `.venv/Scripts/python -m pip install anthropic`.
- `summary.py` writes `summary.md`: ratings, time to first words and cost for each setup.
- Round 2, the A/B with dictionary entries, follows on the round 1 winner.

**2026-12-04, round 1 rated (Persian only).** The user rated all 162 Persian answers (blind). They decided not to rate the English answers: **Persian is the measure of quality**, and the Persian ratings are enough to choose the setup. The results are in `summary.md`:

- **A (Opus 5.5):** 44 native, 8 close, 2 wrong (#14 thin, #21 not ideal). It got both literal traps right.
- **B (Sonnet 5.5):** 42 native, 10 close, 2 wrong. One of the wrong answers is literal trap #29, which it turned into the idiom (it did the same in the trial). The other is #38.
- **C (Haiku 5.5):** 29 native, 21 close, 4 wrong. Two of those were answered in English instead of Persian (#17 and #30). The other two are #16 and #51.
- **Speed:** first words in about 0.7 s for all three.
- **Cost per month (900 Persian Lookups):** about $9.83 for Opus, $5.05 for Sonnet and $0.23 for Haiku.

**2026-12-04, extra literal-trap check: Opus vs Sonnet.** Opus and Sonnet scored almost the same, and Sonnet's only clear weakness was turning literal trap #29 into an idiom. So, with the user's go-ahead, both models got 16 new sentences (`trap_test.py`, results in `trap-results.jsonl`, Persian, one try each, about $0.23):

- 12 traps, where the words look like an idiom but mean what they say (spill the beans, hold his horses, hit the sack, broke a leg, rock the boat, kicked the bucket, pulled the plug, a rabbit out of his hat, buried the hatchet, hit the nail on the head, fell off the wagon, let off steam).
- 4 controls, where the same idiom is real.

**Both got 16 out of 16 right.** The script flagged Sonnet's answer to "rock the boat" because its KIND line mentions the idiom. Read by hand, the answer is correct: it says the reading is literal. Sonnet's miss on #29 does not repeat, so Sonnet's weakness is not a pattern. As agreed with the user, **Sonnet 5.5 (effort low) is chosen**: about the same quality as Opus at half the cost (about $5 a month).

## Answer

**Winning setup: B, `claude-sonnet-5-5` with effort `low`** and adaptive thinking, plus the server-side refusal fallback. The prompt is [system-prompt.txt](../prototypes/meaning-quality-test.prototype/system-prompt.txt), cached for 1 hour. Every Lookup read it from the cache. Its Persian quality matches Opus at half the cost.

**Ratings.** The user rated blind, on the 54 test sentences, in Persian only. They chose not to rate English, because Persian is the measure of quality. Full tables are in [summary.md](../prototypes/meaning-quality-test.prototype/summary.md).

| Setup | 3 native | 2 close | 1 wrong | Literal traps 29 / 30 | First words (median / slowest 10%) | Whole Persian answer (median) | Per Persian Lookup | 900 Persian Lookups a month |
|---|---|---|---|---|---|---|---|---|
| A. Opus 5.5, effort low | 44 | 8 | 2 (#14, #21) | right / right | 0.8 s / 1.0 s | 4.6 s | $0.0083 | ~$9.83 |
| **B. Sonnet 5.5, effort low** | **42** | **10** | **2 (#29, #38)** | **wrong / right** | **0.7 s / 1.2 s** | **4.1 s** | **$0.0043** | **~$5.05** |
| C. Haiku 5.5, thinking off | 29 | 21 | 4 (#16, #17, #30, #51) | right / wrong | 0.6 s / 0.8 s | 2.1 s | $0.0002 | ~$0.23 |

- **Sonnet's answers rated 2:** #18 pathetic, #19 quite, #20 Oh great, #22 Nice work Sherlock, #31 someone's Waterloo, #32 a pinch of salt (as advice), #44 the odd one out, #51 flat out, #52 jam-packed, #53 chuffed to bits. Most are about tone: sarcasm, British register, understatement. The user left no notes saying what was missing.
- **Why not Opus:** its only edge was literal trap #29. In an extra check of 16 new sentences, Sonnet got all 16 right, as Opus did (see the comment above). That edge is not worth twice the cost. Switching later is one setting.
- **Why not Haiku:** only about half of its answers were native-quality. Twice it ignored the Explanation Language and answered in English (#17, #30).
- **Cost measured lower than estimated.** The Meaning Engine options research estimated ~$6–8 a month for Sonnet with Examples calls included. Measured, without Examples calls, it is ~$5, well inside the $20 budget.
- **The whole round 1 cost about $1.40,** including the trial and the trap check.

**The draft prompt that produced it:** [system-prompt.txt](../prototypes/meaning-quality-test.prototype/system-prompt.txt). It is about 3,340 tokens and has these parts:
- Step 1, find the Expression and the Sense, literal first.
- Step 2, the labelled lines: EXPRESSION, KIND, MEANING, then DETAIL in English, or EQUIVALENTS and DIFFERENCE in Persian, then IN THIS SENTENCE and WATCH OUT.
- The 11 Persian rules.
- Five worked examples, none from the test set.

The Explanation Language goes in a second, uncached system block. The sentence goes in the user turn as `<sentence>…[[word]]…</sentence>`. Request code: [run.py](../prototypes/meaning-quality-test.prototype/run.py).

**Dictionary entries: dropped.** The user decided not to run the planned A/B with dictionary entries, and I agreed. Sonnet's misses are about Persian nuance, which Wiktionary (English only) can't help with. Lexicala, the only candidate with Persian, needs a sign-up and consent for paid-app use, and the Meaning Engine options research expects little gain for top models. **Part 1 uses no dictionary data.** It can be reconsidered if real use shows quality problems.

**Carry forward:**
- **Explanation contract:** start from the labelled lines above. Also send the Explanation Language in the user turn, or check the language of the reply. Haiku ignored it when it was only in the system prompt.
- **Quality bar:** use these ratings as the baseline: 42/54 native and 2 wrong. On literal traps, one miss in the test set (#29) and 12 of 12 right on the new ones. The test harness here can be re-run on any prompt change.
- **Not measured:** English quality (not rated), Examples calls, and answers when the sentence comes from OCR.
