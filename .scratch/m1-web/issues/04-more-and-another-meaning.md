# 04: "Example and more" and "Not this meaning?"

**What to build:** the two links under the meaning work. «مثال و توضیح بیشتر» adds one Example with its Persian version, and Details only when they matter, in the same panel. "Not this meaning?" replaces the answer with the next most likely Sense and marks the first answer rejected. Spec: [Milestone 1](../spec.md), "The local API" (More, Another meaning); contract: [Explanation contract](../../v1/issues/11-explanation-contract.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 03 The full panel.

**Status:** ready-for-agent

- [ ] A click on «مثال و توضیح بیشتر» streams one Example (English, left-to-right, the Expression marked) and its Persian version below the meaning; Details lines appear only when the model wrote them.
- [ ] The More request ends with the one-line reminder from the re-test; Explain gets none.
- [ ] More is saved with the Lookup, and is shown again free when the Lookup is repeated.
- [ ] A click on "Not this meaning?" streams a new Explanation in place of the first; the first answer is kept and marked rejected; it is always a new model call.
- [ ] When the model answers that the sentence allows no other reading, the panel says so in one line, the first answer stays on screen, and it stays marked rejected.
- [ ] Each More and Another meaning call has its own ledger row and cost.
