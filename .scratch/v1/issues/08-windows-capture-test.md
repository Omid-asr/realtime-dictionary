# Windows capture test

Type: prototype
Status: open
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
