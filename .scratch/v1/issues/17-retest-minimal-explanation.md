# Re-test the minimal Explanation

Type: task
Status: resolved
Blocked by: 11, 12
Map: [Realtime Dictionary v1](../map.md)

## Question

Does the minimal Explanation from the [Explanation contract](11-explanation-contract.md) keep the Persian quality of the answer the user already approved?

**Claude runs this alone (AFK).** No blind rating: the user won't do another rating session ([Quality bar](12-quality-bar.md)). The user sees only the answers flagged below, and only if there are any.

Rewrite the draft prompt ([system-prompt.txt](../prototypes/meaning-quality-test.prototype/system-prompt.txt)) for the new shape:
- **Explain:** `EXPRESSION`, `HIGHLIGHT`, `PRONUNCIATION` (British IPA), `KIND`, `MEANING`, `EQUIVALENTS` (no register notes), `IN THIS SENTENCE`.
- **More:** `EXAMPLE`, `TRANSLATION`, then `DIFFERENCE`, `DETAIL` and `WATCH OUT`, each only when it really matters.

Re-run the 54 sentences in Persian on Sonnet 5.5 (effort low) with the existing harness. Then check:
- **Persian, against the answer key:** Opus 5.5 compares each new answer with the user's approved one (the 42 Sonnet answers rated 3; for the other 12, the reviewed Persian in `notes/hard-sentences.md`). It flags answers that are worse or mean something different. This also covers the Persian equivalents without DIFFERENCE in the first call.
- **Literal traps:** sentences 29 and 30 must be read literally.
- **British IPA:** right for each Expression.
- **HIGHLIGHT:** names the right words, including split phrasal verbs.
- **More:** leaves out Details that aren't needed (the old prompt wrote WATCH OUT every time).
- **Cost and speed** against the estimates and the Quality bar: about $0.0026 per Lookup; first words within ~1.5 s and the first view within ~3 s.

If something fails, fix the prompt and run it again before showing the user anything. Never put Test Set sentences into the prompt's worked examples. The resolution lists what was flagged and what the user decided.

## Comments

**2026-12-05, Claude: results, waiting for the user's decision.** Full numbers: [retest-summary.md](../prototypes/meaning-quality-test.prototype/retest-summary.md). Final prompt: [system-prompt-v2.txt](../prototypes/meaning-quality-test.prototype/system-prompt-v2.txt).

- **Persian holds.** Final round: 33 as good, 21 worse, 0 different meaning. A re-run of the approved prompt, checked the same way, scored 30 / 22 / 2. Opus marks about 40% of any fresh run "worse" than the approved sample (mostly a weak or invented equivalent), so "worse" is noise at this level.
- **Literal traps** 29 and 30 right; IPA 49/54; HIGHLIGHT 47/54; More writes a Detail line in 10/54 answers (was 54/54).
- **Speed** meets the Quality bar. **Cost** about $5.40 a month, not ~$3 (bigger cached prompt). The re-test cost $8.22.
- **Open question for the user:** the Quality bar says the user sees every answer flagged "worse or different, usually a few". That is 21 answers here, even though a re-run of the approved prompt gets as many. Claude recommends showing only answers with a **different meaning** (none this time), and counting "worse" against a re-run of the approved prompt.

**2026-12-05, the user:** saw the results and wants no further review. The model was settled long ago in the [Meaning quality test](10-meaning-quality-test.md): Sonnet stays, and checks must not reopen it. (Opus 5.5 was only the checker here, never a candidate.)

## Answer

Run by Claude alone (2026-12-05). **The minimal Explanation keeps the Persian quality, so it becomes the baseline:** [system-prompt-v2.txt](../prototypes/meaning-quality-test.prototype/system-prompt-v2.txt) on Sonnet 5.5, effort low, with a one-line reminder at the end of every More request (`MORE_REMINDER` in [retest.py](../prototypes/meaning-quality-test.prototype/retest.py)). Numbers and method: [retest-summary.md](../prototypes/meaning-quality-test.prototype/retest-summary.md).

**What was flagged**
- **Persian:** 0 answers with a different meaning; 21 of 54 "worse", mostly a weak or invented third equivalent. A re-run of the approved prompt, unchanged, got 22 "worse" and 2 with a different meaning. So the "worse" flags are the model's normal variation from one run to the next, not the new shape.
- **Literal traps** 29 and 30: both read literally (the approved prompt missed #29 again in its re-run).
- **British IPA** 49/54 and **HIGHLIGHT** 47/54: the misses come from an Expression cut too short or a dropped word (`take` in "take … with a pinch of salt", `Oh` in "Oh great"), not from the transcription.
- **More:** a Detail line in 10 of 54 answers (the old prompt wrote WATCH OUT in all 54); Opus calls 5 of them padding and misses 7.
- **Format:** 52/54 clean; one answer kept the `[[ ]]` marks in HIGHLIGHT, one leaked Latin letters into EQUIVALENTS.
- **Speed** meets the [Quality bar](12-quality-bar.md): first words 0.84 s median (1.47 s at worst), whole first view 2.79 s median.
- **Cost:** $0.0032 per first view, $0.0026 per More: **about $5.40 a month, not ~$3**. The prompt that makes the short answer grew to 5,675 tokens, and its hourly cache writes cost more. Still far below the $10 notice. The re-test itself cost $8.22.

**What the user decided**
- No answer was shown for review: none had a different meaning, and the user asked for no further review.
- For later checks, Claude applies its recommendation, which follows the user's "no long rating sessions" rule: the user sees only answers with a **different meaning**. Claude compares the number of "worse" flags with a fresh run of the approved prompt and tells the user only if it is clearly higher. The user can change this.
- Checks never reopen the model choice: Sonnet 5.5 stays unless the Quality bar's 1-in-30 rule triggers.

**Carry forward to the part 1 spec**
- App-side guards for rare format slips: strip `[[ ]]` from HIGHLIGHT, drop an equivalent that contains Latin letters, ignore unlabelled lines, and keep the last complete answer if the model repeats itself.
- The More request ends with the one-line reminder; Explain gets none (a reminder there made the model correct itself mid-answer).
- Expected cost in the app's window: ~$5.40 a month.
- Possible later prompt work, not needed now: better third equivalents (both prompts sometimes invent one).
