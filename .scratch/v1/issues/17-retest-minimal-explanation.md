# Re-test the minimal Explanation

Type: task
Status: open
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
