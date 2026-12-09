# 15: Translation in the Kindle app

**What to build:** to be settled in triage. Ticket 09's hand checks couldn't translate a selection in the Kindle app. Once a highlight colour has been chosen there, the Kindle app turns every selection of more than one word into a highlight and drops the selection, so the copy brings nothing. Whether a simulated Ctrl+C copies a selection there at all isn't known either. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means", "Copies and the clipboard" and story 62; [ticket 09](09-translation-in-the-reading-apps.md) and its Comments.

**Blocked by:** none. Ticket 10 (the box) changes what the reader sees here today.

**Status:** needs-triage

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
