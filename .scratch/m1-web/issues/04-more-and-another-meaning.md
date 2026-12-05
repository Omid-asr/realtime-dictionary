# 04: "Example and more" and "Not this meaning?"

**What to build:** the two links under the meaning work. «مثال و توضیح بیشتر» adds one Example with its Persian version, and Details only when they matter, in the same panel. "Not this meaning?" replaces the answer with the next most likely Sense and marks the first answer rejected. Spec: [Milestone 1](../spec.md), "The local API" (More, Another meaning); contract: [Explanation contract](../../v1/issues/11-explanation-contract.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 03 The full panel.

**Status:** resolved

- [x] A click on «مثال و توضیح بیشتر» streams one Example (English, left-to-right, the Expression marked) and its Persian version below the meaning; Details lines appear only when the model wrote them.
- [x] The More request ends with the one-line reminder from the re-test; Explain gets none.
- [x] More is saved with the Lookup, and is shown again free when the Lookup is repeated.
- [x] A click on "Not this meaning?" streams a new Explanation in place of the first; the first answer is kept and marked rejected; it is always a new model call.
- [x] When the model answers that the sentence allows no other reading, the panel says so in one line, the first answer stays on screen, and it stays marked rejected.
- [x] Each More and Another meaning call has its own ledger row and cost.

## Comments

**2026-12-05, the More half is built; "Not this meaning?" is not.** The user tried the panel in Chrome and missed the Example, so the link «مثال و توضیح بیشتر» was built first, on its own. Tests: 120 in the tray app (seam 1; 22 new), 66 in a real browser (seam 2; 14 new). All of it was tested with the fake Claude only: no More has been asked of the real Claude from the app yet. The look was checked by eye on screenshots.

### How it works

- **The local API has `POST /more`.** In: `{ "lookupId": "…" }`. Out: the same kind of stream as Explain: `start`, `line` events, `end` (or a `notice`). A `lookupId` that is not an id answers 400; one that is no saved Lookup answers 404.
- **The request to Claude is the one the re-test used.** The tray app takes the text it sent for Explain (saved with the Lookup), changes its first line to `Operation: More`, adds the answer the reader is looking at inside `<explanation>`, and ends with the one-line reminder. System blocks, model and effort are those of Explain. Explain gets no reminder.
- **The Example arrives whole,** as one `line` event with `spans`: where the Expression's words are in it, read from the `[[ ]]` marks the model wrote. The event's text has no marks. TRANSLATION and the Details arrive in pieces as they are written.
- **More is saved in a table of its own, `more`,** one row per answer it was opened under, with the lines as the model wrote them (marks included), the prompt version, model and effort. The Notebook file is now **version 2**; a version-1 file gains the table when the app starts, and keeps everything it had.
- **A saved More costs nothing again.** A second click for the same Lookup replays the saved lines (`start` says `repeat: true`). A repeat of the Lookup itself carries its saved More right after the Explanation, in the same reply, so the panel shows it at once and offers no link.
- **Each More call has its own ledger row** (`operation` is `more`), tied to the Lookup, with its cost. A call that fails after tokens were spent has its row too.
- **In the panel** the link stands under the equivalents once the Lookup is saved. A click replaces it with «در حال یافتن مثال…»; then come the Example (English, left-to-right, the Expression lit up in the colour of the page highlight), its Persian version, and the Details when there are any. The saved line stays last.
- **More travels on a channel of its own** from the page to the background script, opened at the click. The channel the Explanation came on may be closed by then, with the background script asleep; a test puts it to sleep and checks that a fresh one answers.

### Decisions made while building

- **More belongs to the answer it was opened under,** not only to the Lookup, so that when "Not this meaning?" replaces the answer, the old Example doesn't stay attached to the new meaning.
- **A Lookup that was not saved has no link.** More is asked for by the saved Lookup's id.
- **Two clicks at once make one model call:** the second waits for the first and gets the same answer.
- **When no Example comes,** the panel says so in one line where the link was, the Explanation stays, and the link is back to try again. A More that lacks its EXAMPLE (or, in Persian, its TRANSLATION) counts as failed and is not saved.
- **Wording that is mine, not from an approved prototype:** the line «نشد مثال بیاورم. دوباره امتحان کنید.», and the small words before the two Details, «تفاوت:» and «دقت کنید:». The link's text and «در حال یافتن مثال…» are the approved ones.
- **Found on the way, and fixed for Explain too:** when the connection to the tray app broke right after a complete answer, the extension replaced that answer with "couldn't explain this". An answer that has said how it ends now stays.
- **Not checked on the Test Set:** More on instructions version 3. The `<explanation>` block no longer has an `IN THIS SENTENCE` line, which the re-test's block had ([ADR 0004](../../../docs/adr/0004-a-lookup-explains-the-expression-only.md)).

### Review (two reviewers, standards and spec)

Neither found anything missing in the More half, a broken documented rule, or a severe bug. The spec reviewer compared the request with the re-test's: the reminder, the layout of the reader's turn, and the system blocks, model and effort are the same.

Taken up:

- **The lines of More now go by the Explanation Language,** as the contract has them: a Persian answer may carry DIFFERENCE and WATCH OUT, an English one DETAIL and WATCH OUT. A line of the other language is left out, like any line with an unknown label.
- **The Example's Persian version is no longer called a "translation" in the panel's code:** the glossary keeps that word for a selected stretch put into Persian. Only the model's label, `TRANSLATION`, keeps it.
- **More is now in the glossary.**
- Comments that still spoke of the Explanation only.

Left as they are, on purpose:

- **Reading the Lookup for More happens before the reply starts.** If the Notebook can't be read at that moment, the tray app answers with an error, not a notice; the reader still gets the "no Example" line.
- **When a new answer is folded into an older Lookup of the same Expression,** More is asked with the saved, older Explanation, not the one just shown. Both are for the same Expression in the same sentence.
- **Marks are read in the EXAMPLE line only.** The instructions ask for marks nowhere else in More.
- **The $20 stop is not in this ticket** (ticket 16); it will have to cover More too.

**2026-12-05, "Not this meaning?" is built; the ticket is done.** Tests: 140 in the tray app (seam 1; 20 new), 100 in a real browser (seam 2; 19 new). All of it was tested with the fake Claude only: Another meaning has not been asked of the real Claude from the app yet. The look was checked by eye on screenshots.

### How "Not this meaning?" works

- **The local API has `POST /another-meaning`.** In: `{ "lookupId": "…" }`. Out: the same kind of stream as Explain. The lines are those of an Explanation (HIGHLIGHT with its `spans`, KIND with the kind in Persian), or the one line `NO OTHER READING`. The `end` carries the same Lookup id. 400 and 404 as for More.
- **The request to Claude is the one the re-test used.** The text sent for Explain (saved with the Lookup), with its first line changed to `Operation: Another meaning`, then the rejected answer inside `<rejected>`. No reminder line. System blocks, model and effort are those of Explain.
- **It is always a new model call.** Nothing is replayed from the Notebook for this operation.
- **The first answer is kept and marked rejected;** the new answer is saved after it (`position` 2, 3, …) and is the one the Lookup shows from then on. The Lookup's own row takes the new answer's Expression, dictionary form and highlight, so a repeat shows the new answer, free.
- **No other reading:** nothing new is saved, the first answer stays marked rejected, and the panel keeps it on screen with the model's one line under it.
- **Each call has its own ledger row** (`operation` is `another-meaning`), tied to the Lookup, with its cost. A call that fails after tokens were spent, or that ends in `NO OTHER READING`, has its row too.
- **In the panel** the link «این معنی نیست؟» stands in the bottom line, at the other end from «در دفترچه ذخیره شد», once the Lookup is saved. A click replaces it with «در حال یافتن معنی دیگر…» while the first answer stays on screen. With the first line of the new Explanation the panel is emptied and filled again line by line; the page lights up the new Expression's words; at the end the saved line and both links are back, so the reader can ask once more.
- **It travels on a channel of its own,** like More, so it works after the background script has slept.

### Decisions made while building "Not this meaning?"

- **The answer is marked rejected at the click, before Claude is asked.** The click is the reader's judgement of the answer; it holds when the call then fails, when no key is set, or when the call ends in "no other reading" (spec: "the click is the reader's judgement").
- **A Lookup whose every answer is rejected still shows its last answer.** After "no other reading", after a call that failed, and while another meaning is being written, a Ctrl+click on the word is a free repeat that shows the answer the panel was showing. It is not asked of Claude again. The rule for the answer on show is now: the last one not rejected; when all are rejected, the last one. The rejected mark stays for the review of bad answers.
- **A second click names every answer rejected so far.** The `<rejected>` block then holds them all, the first one first, with an empty line between them, so that the model does not offer the first reading again. The first click sends exactly the tested shape. The shape with several answers was not in the re-test.
- **After "no other reading" the link is gone:** asking again won't help. After a failure it is back, to try again.
- **When the call breaks off midway,** the panel puts the first answer back, whole, with one line under it.
- **While another meaning is on its way there is no link for More,** and an Example still on its way is dropped. When the first answer stays (no other reading, or a failure), its Example stays if it was open, and the link is back if it was not. The new answer has its own link and its own More (More belongs to the answer it was opened under).
- **A word is a repeat of a Lookup only through the answer the Lookup shows now.** A word that was part of the rejected Expression but not of the new one ("turned", when "turned it down" gave way to "down" alone) is looked up afresh.
- **Wording that is mine, not from an approved prototype:** «در حال یافتن معنی دیگر…» and «نشد معنی دیگری پیدا کنم. دوباره امتحان کنید.». The link's text «این معنی نیست؟» is the approved one. The "no other reading" line is the model's own, in the Explanation Language.
- **Not built here:** "Turn off on this site" in the bottom line (ticket 14), and the link on a name's panel (ticket 06).
- **Not checked on the Test Set:** Another meaning on instructions version 3. The `<rejected>` block no longer has an `IN THIS SENTENCE` line, which the re-test's block had ([ADR 0004](../../../docs/adr/0004-a-lookup-explains-the-expression-only.md)).

### Review of "Not this meaning?" (two reviewers, standards and spec)

Neither found anything missing in the three boxes, or a broken rule in `CLAUDE.md` or the ADRs. The spec reviewer compared the first click's request with the re-test's: the same.

Taken up:

- **A Lookup left with no answer to show was asked of Claude again** on the next Ctrl+click, for money, and most likely got the same reading back as a second copy. While another meaning was being written, the same click could even save a second Lookup. Now such a Lookup shows its last answer, free (the second decision above).
- **A word of the rejected Expression stayed a repeat of the Lookup** and showed the new answer, which is about another word (the last decision above).
- **More for an answer the reader rejected could land under the answer that replaced it,** when the click for the new answer's More came before the old More had ended. More in the making is now told apart by the answer, not by the Lookup.
- **Lines the model writes after `NO OTHER READING`** are not shown; the tray app saves nothing for such an answer, and the panel now agrees with it.
- **The More link came back** where the first answer stays.
- **"Another meaning" is now in the glossary,** and the comments that still named only Explain and More were corrected.

Left as they are, on purpose:

- **Another meaning is asked about the word the Lookup was first pointed at,** also when the reader reached the Lookup through another of its words. The request is made from the saved Lookup, as for More.
- **The label of "no other reading" is checked in three places** (the shape of the answer, the saving, the panel), each for its own purpose.
- **Reading the Lookup happens before the reply starts,** as for More: if the Notebook can't be read at that moment, the tray app answers with an error, not a notice; the reader still gets the one line.
- **`end` says `saved: true` after "no other reading".** It means the Lookup is in the Notebook; no new answer was saved. The panel does not use it there.
- **The $20 stop** (ticket 16) will have to cover Another meaning too.
