# Meaning quality test

Type: prototype
Status: open
Blocked by: 04
Map: [Realtime Dictionary v1](../map.md)

## Question

How good are the candidate Meaning Engine setups on the user's own test sentences? Run every sentence in `notes/hard-sentences.md` through the 2 or 3 setups from the Meaning Engine options research, in English and in Persian, following the Persian rules already learned (top of `notes/hard-sentences.md`). Measure time to the first words and cost per lookup.

The user rates each answer: **3** = what a native speaker understands, **2** = close but loses nuance, **1** = wrong, and says what was missing. Uses the API key in `.env` (never printed). Deliver the ratings, the winning setup, and the draft prompt that produced it.
