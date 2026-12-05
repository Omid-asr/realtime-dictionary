# Windows capture test

Type: prototype
Status: resolved
Blocked by: 01, 07, 15
Map: [Realtime Dictionary v1](../map.md)

## Question

Does "point at a word, trigger, see the meaning without leaving the reader" really work in each Windows reader? Build a throwaway tray app, using the methods the Windows capture research found: point at a word (no selection) and trigger the way "How a lookup starts on the PC" settled → read the word under the pointer, its sentence and the title (OCR around the pointer, UI Automation where it works) → show the side panel at the right edge of the screen without taking focus, and highlight the Expression's words in the reader with a transparent, click-through overlay drawn over the word boxes OCR returns (see "Popup design"). The panel can show the captured text instead of a real meaning.

The user tries it in Acrobat, Foxit, the Kindle app and Thorium, and fills in this table:

| Reader | Selected word captured? | Whole sentence captured? | Title correct? | Reader kept focus (scrolling still works)? | Highlight sits on the right words? | Panel leaves the page readable? |
|---|---|---|---|---|---|---|

Decide, per reader, which capture method part 2 will use, and whether the Kindle app is supported through screen reading (OCR), through Kindle for Web, or not at all. Also settle how the panel closes on Windows, since it can't receive Esc by itself (a click outside it should close it, as on web pages), and what happens to the highlight when the reader scrolls. Use the 19-point checklist in [research/windows-capture.md](../research/windows-capture.md).

Facts from "Install the Windows test readers" ([07](07-install-test-readers.md)): the test books are in `test-books/` (the same book as PDF and EPUB) plus a downloaded Kindle book. **The Kindle app is built on WebView2 (Chromium)**, so try UI Automation there too, not only OCR. **Win+V clipboard history is on**, so check whether Ctrl+C lookups show up in it and decide whether that's acceptable. The test may live in its own folder; use `/handoff` if the session moves there.

## Comments

**2026-12-04, from [Notebook model](13-notebook-model.md):** a reader whose title isn't found sends its Lookups to **General**, with the reader's name beside them ([ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md)). Nothing is picked while reading, so the "Title correct?" column only decides whether that reader gets its own Reading Source or uses General.

**2026-12-04, from [Part 1 architecture](18-part-1-architecture.md):** if [ticket 19](19-part-1-setup-decisions.md) accepts the tray app as the part 1 backend, this test's throwaway tray app is the same kind of program, and part 2's capture will call the same engine inside it. Two cheap extra checks: a single `.exe` starts at sign-in, and listening on `127.0.0.1` raises no Windows Firewall prompt.

**2026-12-04, from [How a lookup starts on the PC](15-how-a-lookup-starts.md):** the trigger to test is **Ctrl+click**: a low-level mouse hook swallows the click so the reader never sees it, and the reader keeps focus. Also try the two opt-in triggers: **double-click** (the reader should still select the word as usual) and **Dictionary Mode** (resting on a word for ~0.7 s; check whether OCR on every rest is fast enough). Note anything a reader does on Ctrl+click itself, for example Thorium or the Kindle app on links.

## Answer

**2026-12-04/05, hands-on with the user.** "Point at a word, Ctrl+click, see the panel without leaving the reader" **works in all four readers, through OCR alone.** The user did every Ctrl+click, key press and drag below; Claude read the results from the prototype's log.

Readers tested: Acrobat Reader 64-bit 26.3.22182, Foxit PDF Reader 2024.2.3, the Kindle app ("Amazon Kindle: Reading App") 1.2.4426.0, Thorium 3.5.1. Windows 11 at 125% scaling, one monitor.

### The table

| Reader | Selected word captured? | Whole sentence captured? | Title correct? | Reader kept focus (scrolling still works)? | Highlight sits on the right words? | Panel leaves the page readable? |
|---|---|---|---|---|---|---|
| Acrobat | Yes | Yes. Its small default zoom (~11.5 px Times) needs ×3 OCR; one letter misread in a rare word ("betyl" for "beryl") | Yes: the PDF's Title, from the window title ("The Adventures of Sherlock Holmes \| Project Gutenberg") | Yes: ↓ scrolled with the panel open | Yes | Yes (right edge, clear of the page) |
| Foxit | Yes | Yes | Yes: the window title follows the active tab (two documents were open) | Yes | Yes | Yes. The window was maximized, so the panel opened as a card above or below the sentence |
| Kindle app | Yes | Yes, on a two-column page; words broken across lines ("con-siderably") were joined | Yes, through UI Automation (the book's Document element); the window title is only "Kindle" | Yes: → turned the page | Yes | First try **no**: the right-edge panel covered the right column. After the placement fix, yes |
| Thorium | Yes | Yes (a 7-line sentence) | Yes: window title "Thorium - <title>" | Yes: → turned the page | Yes | Yes |

**Speed**, from Ctrl+click to panel: about 0.2–0.4 s (capture 30–110 ms, OCR 80–320 ms). Acrobat's small print at ×3 took ~0.9–1.0 s, because the prototype OCRs the full window width.

### Decisions

- **Capture method: OCR of a `PrintWindow` capture in all four readers.** UI Automation (UIA) only for the Kindle book title. **No Ctrl+C anywhere.** UIA gives no page text in any of them:
  - Acrobat and Foxit: the page element answers with a null pointer. Acrobat showed no "untagged document" dialog and no CPU spike.
  - Thorium: exposes ~10 elements and no text.
  - Kindle: the page's Text pattern says "Not implemented". The Kindle window is a WinUI 3 window (`Microsoft.UI.Windowing.Window`).
- **Kindle is supported directly, through OCR.** It allows screen capture (display affinity 0), so Kindle for Web isn't needed. Re-test after big Kindle updates; Kindle for Web stays the fallback if a future version blocks capture.
- **How the panel closes:** any of these three. All three worked.
  - Esc, caught by a low-level keyboard hook and swallowed, so the reader never sees it.
  - A plain click outside the panel. That click still reaches the reader.
  - The panel's ✕.
- **The highlight on scroll:** the overlay is cleared by the mouse wheel and by paging keys (arrows, PgUp/PgDn, Home/End, Space). The panel stays open. This worked in all four readers.
- **Win+V:** OCR-only never touches the clipboard. So there are:
  - no Win+V entries;
  - no Kindle copy limit;
  - no trouble with copy-protected or Protected View PDFs.

  Checklist points 7, 11, 12 and 15 fall away.
- **Panel placement (refines "Popup design" on Windows).** A fixed right-edge panel covered the paragraph in a wide Kindle window. The rule that worked:
  1. A full-height panel at the right edge, if it misses the clicked paragraph's column.
  2. Otherwise at the left edge.
  3. Otherwise (the reader is maximized, with text across the screen) a card just above or below the sentence.

  The panel stays topmost and never takes focus. It isn't on the taskbar or in Alt+Tab. Clicking it doesn't activate it.
- **The user can drag the panel anywhere** (the user's request during the test). Later panels open where it was left. The user tried this and wants it.
- **Triggers** (from "How a lookup starts on the PC"):
  - **Ctrl+click:** the click is swallowed. No reader reacted to it.
  - **Double-click:** works, and the reader still selects the word as usual. But Foxit's blue selection made OCR misread 3 of 8 words ("mafi" for "man", "Bohemiå"). Fix: the app grabs the page at the **first** click and OCRs it only if a second click follows. After the fix, 8 of 8 were right.
  - **Dictionary Mode:** works; the panel comes 0.15–0.3 s after the rest. The user found **0.7 s right** ("no need to reduce it"). A rest on empty space must not open a panel.
- **Cheap checks for the tray app:**
  - **No firewall prompt on `127.0.0.1`.** A brand-new program that had no firewall rules listened on `127.0.0.1` and raised no prompt and no rule. The prototype's own Python already had old block rules, so it alone proved nothing.
  - **A single `.exe` at sign-in: not tried by hand.** It is the standard per-user Run key or Startup folder (no admin); it is left for "Part 1 setup: the tray app as the backend".

### Rules learned for capture (for part 2)

- **OCR area and enlargement.** OCR a band of ±320 px around the pointer. Enlarge ×3 below 15 px text height, ×2 below 20 px, ×1 above. At ×2, Acrobat's 11.5 px Times lost full stops ("door Then") and read "in" as "m".
- **Speed at ×3.** To keep ×3 fast, crop to the clicked column, not the whole window width. This is untested.
- **Sentence:** join line-end hyphens, and join OCR "lines" that are pieces of one printed line. Stop at:
  - a paragraph or heading break (line pitch more than 1.2× the usual);
  - a change of text size (the reader's toolbar and tab labels got glued into a sentence in Foxit before this);
  - a full stop, except after abbreviations (Mr., Dr. …) and initials.
- **Sentence cut by the window or page edge:** it is sent as far as it is visible, flagged "starts mid-sentence" or "no end found". Following research risk 3, part 2 should send a line or two of extra context to the Meaning Engine.

### Not tested

- A second monitor.
- Dark or sepia themes.
- Kindle for Web.
- Whether the panel covers Kindle's own selection menu after a double-click.
- A sentence that crosses a page break, beyond the flag above.

A multi-word selection isn't part of the design ("point, don't select").

### 19-point checklist (research section 8)

- **1–4 (focus and popup):** yes. On point 2: the panel opens at the side or by the sentence, not next to the cursor, as "Popup design" chose. It was tried at 125%, but not on a second monitor.
- **5 (word, sentence):**
  - One word and a sentence across lines: yes.
  - A phrase: not applicable.
  - A page break: flagged.
- **6 (titles):** see the table.
- **7, 11, 12, 15:** moot, because there is no clipboard use.
- **8 (OCR quality):** good at normal sizes. The two-column Kindle page was fine; themes were not tried.
- **9–10 (Acrobat and Foxit UIA):** no page text, no dialog, no slowdown.
- **13 (Kindle screen capture):** capture works.
- **14 (Kindle UIA):** the title only.
- **16 (Kindle word and sentence):** right word, right sentence.
- **17 (Kindle for Web):** not needed.
- **18 (Thorium UIA):** nothing.
- **19 (Thorium layout):** stays paginated.

### The prototype

[`prototypes/windows-capture.prototype/`](../prototypes/windows-capture.prototype/) is throwaway.

- `run.bat` starts the tray app (`capture_test.py`); add `--double-click` to turn that trigger on.
- `probe.py` reports what one reader exposes.
- `selftest.py` checks word and sentence capture without the mouse.
- `smoke.py` checks the panel and overlay without hooks.
- The log and the screenshots in `runs/` are not committed.
