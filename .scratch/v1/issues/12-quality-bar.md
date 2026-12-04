# Quality bar: quality, speed and cost

Type: grilling
Status: open
Blocked by: 06, 11
Map: [Realtime Dictionary v1](../map.md)

## Question

What counts as good enough to ship part 1, and to keep it good later?

- Pass mark on the test sentences: for example, no answer rated 1, no literal trap (sentences 29 and 30) turned into an idiom, and a minimum share of 3s in Persian.
- Speed: how soon the first words must appear, and how soon the whole explanation.
- Cost: per lookup, staying within $20 a month.
- Model and settings are already decided in the [Meaning quality test](10-meaning-quality-test.md): Sonnet 5.5, effort low. Its Persian ratings are the baseline: 42/54 native, 2 wrong, and one literal trap missed (#29). What remains: what would trigger a re-test, or a switch to Opus.
- How the test set is kept: no bilingual reviewer, so the user's own reviewed answers in `notes/hard-sentences.md` are the reference.

**Changed by the [Explanation contract](11-explanation-contract.md):** the answer is now a minimal first view (British IPA, Expression and kind, meaning, Persian equivalents without register notes, the sentence in Persian). One Example plus Details comes from a second call, only on click. The 42/54 baseline was for the old, fuller answer, so the new shape is re-run on the 54 sentences in [Re-test the minimal Explanation](17-retest-minimal-explanation.md), against the pass mark set here, before it becomes the baseline. That re-test checks that the equivalents don't get worse without DIFFERENCE, that the British IPA is right, that HIGHLIGHT names the right words, and that the More call leaves out Details that aren't needed.
