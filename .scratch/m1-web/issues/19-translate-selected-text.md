# 19: Translate selected text

**What to build:** the reader selects any stretch of text on a web page (part of a sentence, a sentence, a paragraph, several paragraphs), holds Ctrl and clicks on the selection, and the panel streams its Persian Translation. This is a second thing the app does beside the Lookup: a Lookup explains one Expression in its sentence; a Translation renders a whole stretch of text. Spec: [Milestone 1](../spec.md), "Translation" in the user stories, and the Translate operation in "The local API".

**Why it is here:** the user asked for it on 2026-12-05, reversing the earlier choice to leave selections alone. The user wants it everywhere the app works; this ticket is the web page part. Word, the PDF readers and the Kindle app get it in Milestone 2 (see Comments).

**Blocked by:** 03 The full panel, 05 Clicks on unusual places.

**Status:** ready-for-agent

- [ ] With text selected, Ctrl+click on the selection opens the panel and streams the Translation of exactly the selected text; the selection stays selected.
- [ ] Ctrl+click on a word outside the selection is a Lookup as before, and the selection is left alone.
- [ ] A selection that is a single word is a Lookup of that word, not a Translation.
- [ ] The panel shows the Translation as it arrives, right to left, in the panel's font and text size, with no pronunciation, kind or equivalents. It closes the same ways as for a Lookup. A new Lookup or Translation replaces it.
- [ ] A Translation is not saved in the Notebook, and the panel does not say "Saved to Notebook". Its cost is added to the month's total like any other model call, and the $10 notice and the $20 stop apply to it.
- [ ] A selection of more than about 1,500 words gets one line in the panel saying it is too long to translate at once, and no model call is made.
- [ ] Nothing happens for a selection in a text field or an editable area, on a site turned off, or while paused.
- [ ] The tray app has a Translate operation that streams: in, the selected text and the page's title, address and website; out, a start event, the Translation in pieces, and an end event or a notice. It uses the model the reader chose for Lookups, with its own short instructions: natural Persian, the whole text, nothing added and nothing left out, nothing but the Translation.
- [ ] Both test seams cover it: the tray app's server with the fake Claude (the request sent, the streamed pieces, the size limit, the cost counted), and the extension in a real browser with the fake tray app (what is sent for a selection, what the panel shows, a click outside the selection, a one-word selection).

## Comments

**2026-12-05, decisions with the user.**

- The user wants Translation of selected text "in all cases": web pages, Word, PDFs, and the Kindle app where it can be done.
- **Cost is not a concern:** each user pays for their own use. No extra confirmation before a long Translation.
- **No quality test for Translation:** the user does not want a re-test like the one for Explanations. The instructions are written once and tried by hand.

**Choices made by Claude while writing this ticket** (each is easy to change):

- The trigger is Ctrl+click on the selection, so the reader has one gesture to remember. A right-click menu entry can be added later.
- The Translation is always into Persian, also when the Explanation Language is English.
- Translations are not saved: the Notebook is for Expressions to learn.
- The limit of about 1,500 words keeps one Translation to a few pages.

**For Milestone 2** (recorded in `STEP-BY-STEP.md`, step E1):

- **Word and the other Office programs** (PowerPoint, Excel, Outlook) join the list of supported Windows programs, for Lookups and for Translation. The capture method from the [Windows capture test](../../v1/issues/08-windows-capture-test.md) (read the window under the pointer by OCR; swallow the Ctrl+click) is not tied to one program, but none of the Office programs was in that test. They need the same hands-on test. Word may also give its text and its selection exactly, without OCR; try that first.
- **Translation in programs that give no text** (Acrobat, Foxit, Thorium, the Kindle app): the reader holds Ctrl and drags a box around the text, and the app reads that area by OCR. The reader's own selection is not used there, because its colour made OCR misread words in Foxit (3 of 8 in the capture test). This works in the Kindle app too.
