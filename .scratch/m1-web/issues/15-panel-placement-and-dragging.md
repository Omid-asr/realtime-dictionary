# 15: Where the panel sits, and dragging it

**What to build:** the panel never covers the paragraph being read, and the reader can drag it anywhere; later panels open where it was left. Decisions: [Popup design](../../v1/issues/05-popup-design.md) (see its comments) and [Windows capture test](../../v1/issues/08-windows-capture-test.md).

**Blocked by:** 03 The full panel; 07 The app by the clock.

**Status:** ready-for-agent

- [ ] The panel opens at the right edge of the window when that doesn't cover the clicked paragraph's column; otherwise at the left edge; otherwise (text across the whole window) as a card just above or below the sentence.
- [ ] The reader can drag the panel with the mouse; dragging never selects page text or closes the panel.
- [ ] After a drag, later panels open where it was left, on other pages and after the browser or the app restarts.
- [ ] The Panel settings have "Put the panel back", which returns it to the automatic placement.
- [ ] The panel stays fully inside the window when the window is made smaller.
