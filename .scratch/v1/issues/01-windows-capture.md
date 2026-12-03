# Windows capture: Acrobat, Foxit, Kindle for PC and an EPUB reader

Type: research
Status: resolved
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

## Answer

Full findings, the per-reader table with sources, and a 19-point checklist for the hands-on test: [research/windows-capture.md](../research/windows-capture.md).

**Correction: Kindle for PC no longer exists.** Amazon ended it on 30 June 2026. The replacement is the Microsoft Store app **"Amazon Kindle: Reading App"** (Windows 11 x64 only). Amazon doesn't document how it is built, so most Kindle answers can only come from the hands-on test. Below, "the Kindle app" means this new app.

**No single method gets the word, the sentence and the title.**
- Ctrl+C copies only the selection, so it never gives the sentence. OCR (reading the screen, built into Windows, with English already installed on this PC) is a routine step for the sentence, not a last resort.
- OCR is the only method that works in every reader.
- UI Automation looks promising only in Chromium-based readers.

| Reader | Best method | Confidence |
|---|---|---|
| Acrobat 64-bit (26.003 on this PC) | Ctrl+C for the word, OCR for the sentence, window title for the title | word high, sentence medium, title high |
| Foxit (2024.2.3, 32-bit) | Same as Acrobat | word high, sentence medium, title medium-high |
| The Kindle app | OCR only (point at a word and press the hotkey). Title unknown, so the user picks the book once per session. | low-medium |
| Kindle for Web (Cloud Reader) | OCR only; its page text is scrambled, so an extension can't read it | medium-low; a fallback only |
| Thorium | UI Automation, then Ctrl+C, then OCR. Window title is "Thorium - <book title>". | medium overall, title high |
| calibre viewer | Ctrl+C plus OCR | medium |
| SumatraPDF | Ctrl+C plus OCR | medium |

**EPUB reader to install: Thorium Reader 3.5.1** (free). Its window title contains the book title. It is Chromium-based and built for screen readers, so UI Automation should give the selection and its paragraph without touching the clipboard. Backups if UI Automation fails there: Readest, then calibre's viewer.

**Popup without taking focus:** Windows supports this directly with an always-on-top tool window that refuses activation. The catch: it can't receive keys, so Esc won't reach it by itself. It must close on the next hotkey, a click elsewhere or a timer, unless Esc is caught some other way while the popup is showing.

**Top risks:**
1. The Kindle app may block screen capture, which would leave Kindle with no capture path.
2. Acrobat may react badly to UI Automation (an "untagged document" dialog that steals focus, or a CPU slowdown), so use Ctrl+C plus OCR there.
3. OCR may split sentences wrongly with hyphenation, columns or small fonts.
4. If Windows clipboard history is on, every looked-up word lands in Win+V.
5. Ctrl+C in Kindle could use up a book's copy limit.
