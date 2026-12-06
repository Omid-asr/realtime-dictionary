# 15: Where the panel sits, and dragging it

**What to build:** the panel never covers the paragraph being read, and the reader can drag it anywhere; later panels open where it was left. Decisions: [Popup design](../../v1/issues/05-popup-design.md) (see its comments) and [Windows capture test](../../v1/issues/08-windows-capture-test.md).

**Blocked by:** 03 The full panel; 07 The app by the clock.

**Status:** ready-for-agent

**From 13:** the panel's width follows the text size (`--text-scale` in `content/panel.js`): 315, 350 or about 403 px. The placement should measure the panel as drawn, as `keepInWindow` does, not count on 350 px. "Put the panel back" needs its English in the windows' table, `ENGLISH` in `Pages/language.js`.

**From 14:** the panel's bottom line ends with two links, one under the other, from the moment the panel opens: «این معنی نیست؟» and «در این سایت خاموش شود» (the `links` group in `content/panel.js`). So the panel is a line taller than before, even while it waits for the answer. Neither link is a grip: the drag skips anything with `data-action`.

- [ ] The panel opens at the right edge of the window when that doesn't cover the clicked paragraph's column; otherwise at the left edge; otherwise (text across the whole window) as a card just above or below the sentence.
- [x] The reader can drag the panel with the mouse; dragging never selects page text or closes the panel.
- [x] After a drag, later panels open where it was left, on other pages and after the browser or the app restarts.
- [ ] The Panel settings have "Put the panel back", which returns it to the automatic placement.
- [x] The panel stays fully inside the window when the window is made smaller.

## Comments

**2026-12-05, dragging is built ahead of its turn; placement and "Put the panel back" are not.** The user tried the panel in Chrome, found it fixed in place, and asked for the dragging that had been agreed. So the three boxes that need nothing from ticket 07 were built now: dragging, opening where it was left, and staying inside the window. Tests: 81 (15 new) in a real browser (seam 2). The tray app is not touched.

### How it works

- **Any part of the panel that is not a button is the grip.** The strip along its top shows the move cursor, as a window's title bar would; the meaning, the Example and the empty parts can be grabbed too. The ✕, the link «مثال و توضیح بیشتر», the "couldn't explain this" line and the panel's own scrollbar are not grips.
- **A press becomes a drag after the mouse has moved 4 pixels,** so a click with a slightly unsteady hand moves nothing.
- **The mouse belongs to the panel until its button is let go.** The page under it hears nothing of the drag: nothing is selected there, the focus stays where it was, and nothing closes.
- **The position is kept by the nearer side edge:** how far the panel is from the left or the right edge of the window, whichever is nearer, and how far from the top. A panel left by the right edge is by the right edge in a window of any width.
- **The panel is always drawn whole inside the window.** While dragging it stops at the window's edges. When the window is made smaller, or the panel grows as More arrives, it moves just enough to fit, and goes back when there is room again. What is remembered is where the reader left it, not where it was squeezed to.
- **Later panels open where the last one was left:** on the same page, after a reload, on other pages (pages already open hear of it at once), and after the browser or the tray app restarts.

### Decisions made while building

- **For now the position is kept by the browser for the extension** (`chrome.storage.local`, under `panelPosition`), not by the tray app. The spec lists it among the settings the tray app hands out, but that exchange does not exist yet. All of it is in one small file, `extension/src/content/panel-position.js`. When the settings exchange and "Put the panel back" are built, that file changes: it asks the tray app when the page loads and when its tab gains focus, and tells it of a drag. The key in the browser's storage must then be taken over or removed, or "Put the panel back" could not clear it. Until then: Chrome and Edge each remember their own position, and a drag is remembered even when the tray app is not running.
- **Until "Put the panel back" exists there is no way back to the automatic place** other than dragging the panel there. It can never be lost: it is always whole inside the window.
- **Not tested:** a real restart of the browser (the tests' browser starts with an empty profile each time), and a page on another website. Both rest on what the browser promises for an extension's storage.

### Review (two reviewers, standards and spec)

Neither found a broken rule or anything missing in the three boxes. Taken up:

- **A drag also ends when the mouse is taken from the panel some other way** (the reader switches to another window in the middle of it), so the panel can't be left following the mouse.
- **The move cursor stays for the whole drag.**
- **In a window too small for the panel,** its top and its right end (where the ✕ is) are the parts that stay in sight, and the place kept is never outside the window.
- **Tests added:** a panel opening in a window smaller than the one it was left in; text the reader had selected in the page stays selected through a drag; and, in a browser that draws scrollbars (the test browser draws none unless a test asks), the panel's own scrollbar scrolls it and moves nothing, and the panel stops short of the window's scrollbar.

Checked and found not to be a fault: a press on the panel's own scrollbar. The browser keeps the mouse moves that follow such a press, so it never becomes a drag; a test now holds that.

Left as they are, on purpose:

- **On a page whose whole document is transformed** (a rare page style), the panel was already drawn in the wrong place, and a drag there starts with a jump.
- **A Ctrl+click in the first moments of a page,** before the kept position has been read, opens the panel at the right edge; the next one opens where it was left.
- **The nearer-edge rule and the whole panel as the grip** are this ticket's own choices; the spec says only "drag the panel anywhere" and "open where it was left".
