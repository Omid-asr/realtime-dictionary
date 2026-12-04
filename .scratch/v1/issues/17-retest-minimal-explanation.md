# Re-test the minimal Explanation

Type: prototype
Status: open
Blocked by: 11, 12
Map: [Realtime Dictionary v1](../map.md)

## Question

Does the minimal Explanation from the [Explanation contract](11-explanation-contract.md) keep the Persian quality and pass the mark set in [Quality bar](12-quality-bar.md)?

Rewrite the draft prompt ([system-prompt.txt](../prototypes/meaning-quality-test.prototype/system-prompt.txt)) for the new shape:
- **Explain:** `EXPRESSION`, `HIGHLIGHT`, `PRONUNCIATION` (British IPA), `KIND`, `MEANING`, `EQUIVALENTS` (no register notes), `IN THIS SENTENCE`.
- **More:** `EXAMPLE`, `TRANSLATION`, then `DIFFERENCE`, `DETAIL` and `WATCH OUT`, each only when it really matters.

Re-run the 54 sentences on Sonnet 5.5 (effort low) with the existing harness. Let the user rate the Persian answers blind, as before.

Also check:
- the Persian equivalents don't get worse without DIFFERENCE in the first call;
- the British IPA is right;
- HIGHLIGHT names the right words, including split phrasal verbs;
- More leaves out Details that aren't needed (the old prompt wrote WATCH OUT every time);
- cost and speed against the estimates: about $0.0026 per Lookup and the whole answer in about 2.5 s.
