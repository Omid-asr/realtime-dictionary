# 15: Where the panel sits, and dragging it

**What to build:** the panel never covers the paragraph being read, and the reader can drag it anywhere; later panels open where it was left. Decisions: [Popup design](../../v1/issues/05-popup-design.md) (see its comments) and [Windows capture test](../../v1/issues/08-windows-capture-test.md).

**Blocked by:** 03 The full panel; 07 The app by the clock.

**Status:** resolved

**From 13:** the panel's width follows the text size (`--text-scale` in `content/panel.js`): 315, 350 or about 403 px. The placement should measure the panel as drawn, as `keepInWindow` does, not count on 350 px. "Put the panel back" needs its English in the windows' table, `ENGLISH` in `Pages/language.js`.

**From 14:** the panel's bottom line ends with two links, one under the other, from the moment the panel opens: «این معنی نیست؟» and «در این سایت خاموش شود» (the `links` group in `content/panel.js`). So the panel is a line taller than before, even while it waits for the answer. Neither link is a grip: the drag skips anything with `data-action`.

- [x] The panel opens at the right edge of the window when that doesn't cover the clicked paragraph's column; otherwise at the left edge; otherwise (text across the whole window) as a card just above or below the sentence.
- [x] The reader can drag the panel with the mouse; dragging never selects page text or closes the panel.
- [x] After a drag, later panels open where it was left, on other pages and after the browser or the app restarts.
- [x] The Panel settings have "Put the panel back", which returns it to the automatic placement.
- [x] The panel stays fully inside the window when the window is made smaller.

## Hand checklist

The agent checked the main window in a hidden browser, on a copy of the reader's own Notebook, and the panel in the test browser:

- [x] **The Panel section** has «جای پنل», with the line «اگر پنل را با ماوس جابه‌جا کرده‌اید، پنل بعدی دوباره خودش جایی باز می‌شود که پاراگراف را نپوشاند.» and the button «برگرداندن به جای اول», greyed out while the panel was never dragged.
- [x] **Once a page has left the panel somewhere,** the button is on. A click puts the panel back: the window says «پنل به جای اول برگشت.», the button greys out again, and the pages get no place from the app.
- [x] **English chosen,** the row reads "Where the panel sits", "If you have dragged the panel, the next one finds its own place again, where it doesn't cover the paragraph.", "Put the panel back", and after a click "The panel is back in its own place."
- [x] **On a page,** the panel by the right edge, by the left edge, and as a card under and over the sentence: seen in screenshots.

Left for the reader, on their installed copy once it has this ticket's build (ticket 17):

- [ ] **In Chrome,** on a news page with its text in a column, the panel opens by the right edge. Make the window narrow, or open a page whose text runs across the whole window: the panel opens as a card just under or over the sentence, not on it.
- [ ] **Drag the panel** somewhere, then Ctrl+click a word in Edge: it opens there too. In the main window's «پنل», click «برگرداندن به جای اول». Back in the browser, the next panel finds its own place again.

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

**2026-12-06, built: the panel's own place, the place kept by the app, and "Put the panel back".**

- **Tests:**
  - **Tray app:** 415 passed (the paid test skipped). New: `PanelPlaceTests.cs` (15).
  - **Browser:** 192 passed, on a copy of the extension that uses other ports, because the reader's own tray app was running; nothing of theirs was touched. New: `panel-placement.spec.js` (17). Two older tests changed: the hostile page in `full-panel.spec.js`, whose right-to-left text now leaves the left edge free, and a test in `dragging-the-panel.spec.js` that now waits for the panel to settle.
- **The Notebook file's tables did not change.** Where the reader left the panel is one more setting of this PC in the `setting` table, named `panel-position`, its value written as `{"side":"right","inset":316,"top":136}`. "Put the panel back" marks that row deleted; a later drag uses it again.

### How it works

**The panel's own place.** Until the reader drags it, and after "Put the panel back", the panel finds its place each time it opens. It measures itself first, as drawn: its width follows the text size.

1. **By the right edge,** 16 px in from it and from the top, when it then stays 16 px clear of the column of the paragraph clicked in.
2. **Otherwise by the left edge,** the same way.
3. **Otherwise a card by the sentence:** 16 px under it, centred under the clicked word as far as the window allows. It goes 16 px over the sentence instead when there is more room above and less than 360 px below. A card grows no taller than the room beside the sentence, and scrolls past that. A card over the sentence grows upward as the answer arrives, so its bottom stays where it was.
   - **A sentence almost as tall as the window** (under 160 px of room both above and below it): the card keeps clear of the clicked word's line instead, and covers some of the sentence.
   - **A card is never shorter than 80 px:** in a window that small, it covers some of the text.

The column is the box of the paragraph, heading or list item the word is in.

**A panel that found its own place keeps finding it** while the page is scrolled or the window resized, at most once a frame: a card follows its sentence, and a panel by an edge becomes a card when the window gets too narrow. Once dragged, it stays where the reader left it.

**Where the reader left it is kept by the app** now, as a setting of this PC, not by the browser. A drag is told to the app through the background script. The page it was dragged on uses it at once. Other open pages in the same browser hear of it at once; pages in the other browser hear of it when their tab next gains focus. Chrome and Edge share it. While the app isn't running, the place waits in the extension, as Ctrl twice does, and reaches the app when it next answers.

**"Put the panel back"** («برگرداندن به جای اول») is in the main window's Panel section, under «جای پنل». It is greyed out while the panel finds its own place. A click makes the app forget the place; an open page hears of it when its tab next gains focus.

**The place the browser kept before** (this ticket's first part kept it under `panelPosition` in the extension's storage) is handed to the app once, if the app has none, and the browser then forgets it.

### Decisions made while building

- **The place belongs to this PC,** not to the reader: it is a place on this screen. So it is a setting, like the switches, not a record for syncing like the sites turned off.
- **The page and the app check a place the same way:** a side, and two distances from 0 to 100,000 px. A place with a number missing is no place. A place a page sends that is no place is let go, not refused, so a change waiting with it is never stuck.
- **The sizes:** 16 px from the window's edges and from the text, as the panel already sat. 360 px under the sentence is enough for a card even when there is more room above: about a whole answer with its More (the prototype used 380 px). With under 160 px beside the sentence on both sides, keeping clear of the whole sentence would leave a card too small to read, so it keeps clear of the word's line. 80 px is the least a card can show: one line of the answer and its header.
- **A card follows its sentence** while the page is scrolled, until the reader drags it. A card left fixed in the window would end up over the text being read.
- **A card dragged away** is a panel like any other: it loses the card's height limit.

### Review

Two reviews ran: one against the project's standards, one against this ticket.

- **Fixed after the standards review:**
  - The app's four groups of reader settings travel together as one `ReaderSettings`, with one `Changed` event; the server holds them as `Settings`.
  - Keeping a place returns nothing: no caller used what it returned.
  - The windows' `Settings()` became `WindowSettings()`; an unused id left the page.
  - The farthest distance (100,000 px) is one named constant in each file that checks it, and the page's check lives with the page's settings.
  - Comments that still spoke of the old place (the server's `/settings`, the tray's `OnSettingsChanged`, the summary of `ReaderSettings`) were brought up to date.
  - A test that a bad place is let go now asks for exactly 200 OK.
- **Fixed after the review against this ticket:**
  - A sentence almost as tall as the window gave a card over the word: the card now keeps clear of the word's line.
  - A card stayed fixed in the window when the page was scrolled, and ended up over the text: it now follows its sentence until dragged, and a panel by an edge finds its place again when the window is resized.
  - This comment said every open page hears of a drag at once: pages in the other browser hear of it when their tab gains focus.

### Left on purpose

- **Numbers written as text** ("20") are read as numbers by the app, as for every request it gets; the extension never sends them.
- **Open pages hear of "Put the panel back" when their tab next gains focus,** as of every setting changed in the app.
- **The column is the box of the block clicked in.** A block much wider than its own text (rare) counts as wide, and the panel may open as a card where an edge had room. A button or label clicked in is its own column.
- **"Put the panel back" can be undone by a drag waiting in the other browser,** sent when the app next answers it. It needs a drag made while the app wasn't running, then "Put the panel back" before that browser was used again; Dictionary Mode changes that wait behave the same way.
- **Two words for one thing:** the app's `PanelPlace` keeps a `PanelPosition`, the setting is `panel-position`, and the windows are told `panelMoved`. Each name says what it is where it is used.
- **The page and the app check a place each in its own code.** The fake tray app in the browser tests uses the extension's check, so the two are kept alike by comments that point at each other, not by a test.
- **The side is a word** ("left", "right"), as the other choices kept by the app are.

### New wording

- **The Panel section:** «جای پنل» — «اگر پنل را با ماوس جابه‌جا کرده‌اید، پنل بعدی دوباره خودش جایی باز می‌شود که پاراگراف را نپوشاند.» — «برگرداندن به جای اول». After a click: «پنل به جای اول برگشت.».
- **English:** "Where the panel sits" — "If you have dragged the panel, the next one finds its own place again, where it doesn't cover the paragraph." — "Put the panel back" — "The panel is back in its own place." In the windows' table, `Pages/language.js`.
