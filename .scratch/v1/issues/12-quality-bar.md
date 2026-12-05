# Quality bar: quality, speed and cost

Type: grilling
Status: resolved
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

## Answer

Settled with the user in a grilling session (2026-12-04). The user's two rules: **no more long rating sessions** (the blind rating of 54 answers took too much of their time), and **no check starts on its own**.

**Quality**
- **No numeric pass mark.** The 42/54 baseline stays as a record, not a target.
- **Answer key:** the answers the user already approved: the 42 Sonnet answers rated 3, and for the other 12 the reviewed Persian in `notes/hard-sentences.md`.
- **How a check runs:** Claude re-runs the Test Set, and Opus 5.5 compares each new Persian answer with the answer key. Claude also checks what needs no judgement of Persian: both literal traps (29, 30) right, the British IPA, and HIGHLIGHT. The user sees only the answers flagged as worse or different (usually a few) and decides on each.
- **When a check runs:** only when the user says yes. Claude suggests a check when there is a reason, such as a prompt change, a new model, Anthropic retiring the current model, or many bad answers in daily use. Each suggestion gives a one-line reason and the cost.
- The first check is [Re-test the minimal Explanation](17-retest-minimal-explanation.md), now run by Claude alone.
- English answers aren't checked, because Persian is the measure of quality.
- Technical rule (Claude): Test Set sentences never go into the prompt's worked examples, so checks stay honest.

**Bad answers in daily use**
- The panel stays as it is. «معنی دیگری؟» is for a wrong meaning: the first answer is kept and marked rejected.
- In the Notebook, each saved Lookup can carry a **Flag**, «جواب خوب نبود», with an optional short note. It is for answers whose meaning is right but whose Persian is weak.
- Flagged and rejected Lookups join the Test Set, so it grows from the user's real reading. They are always shown at the next check, and the answer the user approves becomes their key.

**Model**
- Sonnet 5.5, effort low, stays.
- The app's window shows, for the current month: the number of Lookups, how many were rejected or flagged, and the cost.
- If bad answers (rejected + flagged) pass about **1 in 30 Lookups** in a month, Claude suggests improving the prompt first (cheap). If that isn't enough, Claude suggests switching to Opus 5.5: about twice the cost, ~$6 a month with the minimal Explanation, still well under $20. The user decides.

**Speed** (web pages in Chrome and Edge; Lookups that need OCR get their own target in part 2)
- From the click to the first words in the panel: at most about **1.5 s**.
- To the whole first view: at most about **3 s**.
- The app records the time of every Lookup. If it is usually slower, Claude suggests a fix.
- Measured so far (Sonnet, old answer): first words 0.7 s median, 1.2 s for the slowest 10%; whole answer 4.1 s. The minimal Explanation is estimated at ~2.5 s.

**Cost**
- The cost of every Lookup is recorded; the month's total is shown in the app's window.
- At **$10** in a month: one short notice. Normal use is about $3, so reaching $10 means something is wrong.
- At **$20**: Lookups stop until the month ends, and the panel says so in one line. The same cap is set as a spend limit on the Anthropic account, as a safety net in case the app itself goes wrong.
- Expected: about $0.0026 per Lookup, ~$3 a month.

**Carry forward:**
- **Re-test the minimal Explanation:** rewritten as a check Claude runs alone, with no blind rating.
- **Notebook model:** store the Flag and its note, the rejected mark, and each Lookup's cost and time.
- **Settings (fog):** the app's window also shows the month's Lookups, bad answers and cost, and the $10 notice and $20 stop.
- **Part 1 spec:** stream the answer to meet the speed targets; set the spend limit on the Anthropic account.

Glossary: added **Flag** and **Test Set**. No ADR: every choice here is easy to change later.

## Comments

**2026-12-05, changed by [Re-test the minimal Explanation](17-retest-minimal-explanation.md):** Opus flags about 21 of 54 answers "worse" even for an unchanged prompt, so "usually a few" did not hold. In later checks the user sees only answers with a different meaning, and Claude compares the "worse" count with a fresh run of the approved prompt. Normal use now costs about $5.40 a month, not ~$3; the $10 notice and $20 stop stay.

**2026-12-05, from [Main window and settings](20-main-window-and-settings.md):** the $10 notice is a Windows notification, once, plus a yellow box in the app's two windows until the month ends; nothing in the panel. The $20 stop (and the workspace limit) also raise a Windows notification, once.

**2026-12-05, from the [Milestone 1 spec](../../m1-web/spec.md):** the user asked for the model to be a setting. The Lookup settings gain a row with Haiku 5.5, Sonnet 5.5 and Opus 5.5; Sonnet stays the default.
