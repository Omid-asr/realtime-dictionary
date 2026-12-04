# Collect 20 more real sentences

Type: task
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

The test set in `notes/hard-sentences.md` has 32 sentences. Grow it to about 50 with sentences from the user's **own reading**: words or expressions that actually confused them.

HITL. The user only needs to give each sentence and the word they would select. Claude fills in Expression, Meaning here, Why it's tricky and the Persian, and the user reviews them. Done when the file holds about 50 reviewed sentences.

## Answer

Done: [notes/hard-sentences.md](../../../notes/hard-sentences.md) now holds **54 reviewed sentences**. The 22 new ones (33–54, section "L. From your own reading") come from the user's own reading; Claude filled in Expression, Meaning here, Why it's tricky and the Persian, and the user reviewed them.

- **Corrections from the review:** 36 (a pinch of salt: lead with "look at it with some doubt"; checked against Merriam-Webster, Cambridge and Oxford), 44 (add «وصله‌ی ناجور»), 45 (add «توجه و صمیمیت در برخورد» and «رنگ‌وبوی شخصی»), 46 (oblivious: unaware *especially when one would be expected to notice*). The other 18 were accepted as written.
- **Two new Persian rules** (6 and 7 in the file's rules list): name the attitude, not only the action; keep the condition built into the word.
- **What the new set adds:** mostly British informal idioms; a third context for "a pinch of salt" with "pinch" as the pointed word (36); a plausible wrong reading to avoid ("held up" at an airport is not a robbery, 49); three idioms for "very happy" whose Persian should differ in shade (39, 53, 54).
- The **Tap** field now means "the word you would point at" (point, don't select).
- **For the Meaning quality test:** the cost estimate in "Meaning Engine options" was for 32 sentences; with 54 it scales to about $2.50 for all three setups in both languages.
