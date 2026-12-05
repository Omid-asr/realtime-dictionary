# 04: "Example and more" and "Not this meaning?"

**What to build:** the two links under the meaning work. «مثال و توضیح بیشتر» adds one Example with its Persian version, and Details only when they matter, in the same panel. "Not this meaning?" replaces the answer with the next most likely Sense and marks the first answer rejected. Spec: [Milestone 1](../spec.md), "The local API" (More, Another meaning); contract: [Explanation contract](../../v1/issues/11-explanation-contract.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 03 The full panel.

**Status:** ready-for-agent

- [x] A click on «مثال و توضیح بیشتر» streams one Example (English, left-to-right, the Expression marked) and its Persian version below the meaning; Details lines appear only when the model wrote them.
- [x] The More request ends with the one-line reminder from the re-test; Explain gets none.
- [x] More is saved with the Lookup, and is shown again free when the Lookup is repeated.
- [ ] A click on "Not this meaning?" streams a new Explanation in place of the first; the first answer is kept and marked rejected; it is always a new model call.
- [ ] When the model answers that the sentence allows no other reading, the panel says so in one line, the first answer stays on screen, and it stays marked rejected.
- [ ] Each More and Another meaning call has its own ledger row and cost. (More: done. Another meaning: not yet.)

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
