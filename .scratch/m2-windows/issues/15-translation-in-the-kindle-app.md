# 15: Translation in the Kindle app

**What to build:** in the Kindle app, a passage is translated through the box (ticket 10), which uses none of the book's copy limit. A Ctrl+click on a selection or highlight there gets the "can't be copied" line, which already says to drag a box. The rule that takes a Kindle citation off a copy is narrowed, so it can't cut a reader's own paragraph. Ticket 09's hand checks couldn't translate a selection in the Kindle app: once a highlight colour has been chosen there, the Kindle app turns every selection of more than one word into a highlight and drops the selection, so the copy brings nothing. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means", "Copies and the clipboard" and story 62; [ticket 09](09-translation-in-the-reading-apps.md) and its Comments.

**Blocked by:** none.

**Status:** resolved

- [x] **The citation rule:** `SelectedText.WithoutKindleCitation` takes the last paragraph off only when it holds "Kindle Edition", as every citation the Kindle app adds does. A reader's own last paragraph with "(p. 12)", "(Loc. 123)" or "Location 123" in it stays.
- [x] **The spec** says, under the Kindle app, that a passage there is translated through the box, and why (the Kindle app turns a selection into a highlight once a colour has been chosen).
- [x] **Seam 1:** a copy ending in a citation with "Kindle Edition" loses it; a copy whose last paragraph has a page reference and no "Kindle Edition" keeps it; a Ctrl+click on a highlight in the Kindle app, with a drag seen and a copy of nothing, gets the line.

## Hand checklist

For the agent, on the reader's Kindle app (a trial copy, `RTD_READING_LOG=1`):

- [ ] A drag that the Kindle app turns into a highlight, then a Ctrl+click on it: the "can't be copied" line.
- [ ] A box round the passage: its Translation, and no copy made (the book's copy limit untouched).

## What was seen

On 2026-12-09, in the Kindle app installed on this PC, on the reader's own book (page 2, two columns), with a trial copy of the tray app and `RTD_READING_LOG=1`.

- **Before any highlight colour was chosen:** a double-click on a word, then its selection's handle dragged slowly along the line, left a grey selection with the Kindle app's menu (Highlight, Note, Copy, Share). The first «Highlight» asked for a colour.
- **Once yellow was chosen:**
  - Every selection of more than one word became a yellow highlight when the handle was let go, and the selection was gone. A short drag, a slow drag and a drag to the line's end all did this.
  - It stayed after the Kindle app was restarted.
  - Nothing found turns it off: the gear menu, the page settings («Aa»), the «⋮» menu, the colour row. Clicking the ticked colour removes that one highlight only.
  - So any reader who has ever highlighted in the Kindle app is likely in this state. The reader's Kindle app on this PC is in it now, since the check.
- **Other ways to select don't work there:**
  - a plain drag on the text selects nothing;
  - Shift with a click drops the selection;
  - Shift with the arrow keys doesn't extend it (the arrows turn pages);
  - Escape drops it.
- **A Ctrl+click on the highlight just made:**
  - The app saw the drag, and took the highlight's yellow for a selection's colour.
  - It copied, and nothing came (1016 ms), so nothing started, as ticket 09 does for now.
  - The clipboard was put back, with its marks.
  - From ticket 10 on, this shows the "can't be copied" line, which points to the box.
- **Copies:**
  - A Ctrl+C on a highlight selected by a click copied nothing.
  - The Kindle app's list of keyboard shortcuts has no key for copying.
  - Its menu's «Copy» copied the plain text, 41 characters, with no citation line. The copy held only text formats (Unicode text, text, locale).
  - That was the book's one copy for the check.

So this version of the Kindle app adds no citation. Ticket 09's rule that takes a citation off (`SelectedText.WithoutKindleCitation`) is then a risk. It removes the last paragraph after a blank line whenever that paragraph holds "Kindle Edition", "(p. 12)", "(Loc. 123)" or "Location 123". A reader's own two paragraphs, the second with a page reference in it, would lose the second. Triage may narrow the rule, for example to "Kindle Edition" only, or drop it.

## Options for triage

1. **Leave the Kindle app to the box** (ticket 10). Its "can't be copied" line already says to drag a box, and the box uses none of the book's copy limit.
2. **Copy through the Kindle app's own menu:** UI Automation's Invoke on the menu's «Copy» button, while the menu shows. The app already asks the Kindle app for the book's title through UI Automation. A highlight selected by a plain click shows that menu too, but a plain click clears the selection sign, so the Kindle app would need its own rule.
3. **Read the selection off the screen** in the Kindle app, as the box does, when a Ctrl+click lands on a selection's or a highlight's colour with a sign seen.

To check first, on a Kindle app where no highlight colour has been chosen (another PC, or after a reinstall): whether a simulated Ctrl+C copies a grey selection.

## Comments

**2026-12-09, triaged: ready for the agent, option 1.** The box already works in the Kindle app, uses none of the book's copy limit, and the line points to it, so the reader can translate there today. Option 2 (the Kindle app's own «Copy» through UI Automation) would spend the copy limit and need a rule of its own for a plain click; option 3 is the box without the drag. Either can come back in Part G (polish) if the box is a bother in daily use. The citation rule is narrowed because this version of the Kindle app adds no citation, and the wide rule could cut a reader's own paragraph.

**2026-12-09, built and resolved, without the hand checks.** The reader asked to finish the Windows app today, so the Kindle app wasn't driven; the box there is met in daily use.
- `SelectedText.WithoutKindleCitation` takes the last paragraph off only when it names the "Kindle Edition". The new `SelectedTextTests` (3) check a citation taken off, and a last paragraph with "(p. 12)" or "Location 345" kept. A Ctrl+click whose copy brings nothing gets the line in every reading app, before anything done only for the Kindle app; ticket 10's tests in `ReadingAppTranslationTests` play it in Foxit, and no Kindle test of its own was added.
- The spec's "Copies and the clipboard" says a passage in the Kindle app is translated through the box.
- `dotnet test tray`: 831 passed, 1 skipped (the real Claude). The reader's own copy is installed again with this build.
