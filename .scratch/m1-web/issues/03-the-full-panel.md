# 03: The full panel

**What to build:** the panel looks and behaves as approved in the popup design: the Expression lights up in the page and in the sentence repeated at the top of the panel, Persian reads right-to-left in Vazirmatn while English stays left-to-right, the panel follows the page's light or dark look, never takes focus, and closes cleanly. It also shows one line when no answer came or the tray app isn't running. Spec: [Milestone 1](../spec.md), section "The extension on the page"; design: `.scratch/v1/prototypes/popup-design.prototype.html`.

**Blocked by:** 01 First Lookup, end to end.

**Status:** ready-for-agent

- [ ] While the panel is open, every HIGHLIGHT word is highlighted in the page, including the parts of a split Expression ("turned … down"), without changing the page's structure; the highlight stays while the page scrolls.
- [ ] The reader's sentence is repeated at the top of the panel with the Expression highlighted.
- [ ] The first view shows, in order: the pronunciation, the Expression and its kind, the sentence, the meaning, the Persian equivalents, the sentence in Persian. The kind is shown in Persian from the fixed table.
- [ ] Persian text is right-to-left and right-aligned in Vazirmatn (carried inside the extension); English text (the Expression, the sentence) is left-to-right and left-aligned, also inside a Persian panel. The panel's own labels are Persian.
- [ ] The panel follows the page's light or dark look, and the page's styles can't change it.
- [ ] The panel never takes the keyboard focus: scrolling and typing in the page keep working while it is open.
- [ ] Esc, a click outside the panel, or the panel's ✕ closes it and clears the highlight.
- [ ] When no answer arrives, the panel shows "Couldn't explain this, click to try again" (in the Explanation Language), and a click retries.
- [ ] When the tray app can't be reached, the panel shows "The dictionary app isn't running. Open it from the Start menu." The extension doesn't start the app.
