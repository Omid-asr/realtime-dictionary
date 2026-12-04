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

Decide, per reader, which capture method part 2 will use, and whether the Kindle app is supported through screen reading (OCR), through Kindle for Web, or not at all. Also settle how the panel closes on Windows, since it can't receive Esc by itself (a click outside it should close it, as on web pages), and what happens to the highlight when the reader scrolls. Use the 19-point checklist in [research/windows-capture.md](../research/windows-capture.md). The test may live in its own folder; use `/handoff` if the session moves there.
