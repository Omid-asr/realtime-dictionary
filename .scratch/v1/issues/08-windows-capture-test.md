# Windows capture test

Type: prototype
Status: open
Blocked by: 01, 07
Map: [Realtime Dictionary v1](../map.md)

## Question

Does "select a word, press a key, see the meaning without leaving the reader" really work in each Windows reader? Build a throwaway tray app, using the methods the Windows capture research found: hotkey → grab the selection, its sentence and the title → show a popup next to the cursor without taking focus (the popup can show the captured text instead of a real meaning).

The user tries it in Acrobat, Foxit, the Kindle app and Thorium, and fills in this table:

| Reader | Selected word captured? | Whole sentence captured? | Title correct? | Reader kept focus (scrolling still works)? |
|---|---|---|---|---|

Decide, per reader, which capture method part 2 will use, and whether the Kindle app is supported through screen reading (OCR), through Kindle for Web, or not at all. Also settle how the popup closes on Windows, since it can't receive Esc by itself. Use the 19-point checklist in [research/windows-capture.md](../research/windows-capture.md). The test may live in its own folder; use `/handoff` if the session moves there.
