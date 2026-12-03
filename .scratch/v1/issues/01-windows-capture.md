# Windows capture: Acrobat, Foxit, Kindle for PC and an EPUB reader

Type: research
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

For each Windows reader the user will support (Adobe Acrobat 64-bit, Foxit PDF Reader, **Kindle for PC**, and candidate free EPUB readers such as Calibre's viewer, Thorium, SumatraPDF and others), can a small background app on Windows 11, triggered by a global hotkey, get all three of:

1. the selected word or phrase,
2. the sentence around it, and
3. the book or document title,

**without taking focus away from the reader**?

For each reader, which method works: UI Automation (TextPattern / selection), a simulated Ctrl+C that restores the clipboard afterwards, or Windows' built-in OCR around the cursor? Note known blockers: Kindle for PC copy limits and DRM, Acrobat's accessibility settings and protected mode. Also check whether Kindle Cloud Reader in the browser is a usable alternative for Kindle on PC. How can the popup be shown always-on-top next to the cursor without stealing focus?

Then **recommend one free EPUB reader** for the user to install: the one that works best with this capture.

Deliver a per-reader table (word / sentence / title / method / confidence), the EPUB reader recommendation, and a list of what the hands-on Windows capture test must verify.
