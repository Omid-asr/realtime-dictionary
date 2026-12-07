# 01: First Lookup in a PDF reader

**What to build:** the reader Ctrl+clicks a word in an ordinary paragraph of a PDF in Foxit or Acrobat, and a panel at the right edge of the reading app's window streams the Explanation of that word in that sentence, while the reading app keeps its focus. The Lookup is saved in General, with the reading app's name. This is the thinnest path through the new reading side of the tray app: the desktop interface (the one outer edge for Windows) and its fake for the tests; the low-level hooks on their own thread, for Ctrl+click only; the five tried reading apps known by their program files, all on, with no list in the main window yet; the picture of the window and Windows' own OCR with the capture test's rules for the word and the sentence; "where it was read" of the Windows kind; Explain called in-process; and the panel window, a WebView2 page served by the tray app that runs the extension's own panel script. Titles, the placement rules, the highlight, the other triggers and Translation come in later tickets. Spec: [Milestone 2](../spec.md), sections "What is built where", "The hooks", "Reading the screen", "Requests and the Meaning Engine" and "The panel window".

**Blocked by:** None (can start immediately).

**Status:** resolved

- [x] **Verified first, and written into this ticket:** a topmost WebView2 window that a click never activates (`WS_EX_NOACTIVATE`, and `MA_NOACTIVATE` on a click), not on the taskbar or in Alt+Tab. If it can't be kept from taking focus, the panel is the native WinForms fallback with the same lines and wording tables, and the ticket says so.
- [x] **Also verified and written in:** a .NET program with global low-level hooks runs on this PC without its security software stopping it; the program file names of Acrobat, Foxit, the Kindle app, Thorium and Word as installed here.
- [x] Ctrl+click with the left button on a word in Foxit and in Acrobat is swallowed (the press and the release) and opens a panel at the right edge of the reading app's window that streams the Explanation (pronunciation, the Expression and its kind, the meaning, the Persian equivalents) in the Explanation Language, at the reader's text size.
- [x] The reading app keeps the keyboard focus: with the panel open, the arrow keys still scroll the PDF. The panel's ✕ closes it without activating it.
- [x] A Ctrl+click in a program that isn't a reading app, and in Chrome or Edge, reaches that program untouched. A plain click, a double-click, the wheel and Ctrl with a key always reach the reading app.
- [x] A Ctrl+click on empty space or a picture in a reading app does nothing and makes no call.
- [x] The hook procedures never wait: whether a window belongs to a reading app is answered from a cache by process, filled off the hook's thread.
- [x] The word and the sentence follow the capture test's rules: the ±320 px band, the enlargement by text height, the word rule (at least one Latin letter, apostrophes and hyphens inside, letters with digits, addresses skipped), line-end hyphens joined, pieces of one printed line joined, and the stops (a paragraph or heading break, a change of text size, a full stop except after abbreviations and initials).
- [x] OCR uses English (en-GB, else en-US, else any English language installed). The tray app's target framework is a versioned Windows one.
- [x] The Lookup is saved in General, with the reading app's display name and its trigger. Repeats are free; a name and `NO EXPLANATION` are not saved, as on web pages.
- [x] Explain takes "where it was read" of either kind. The extension's door still accepts only a web page; its tests are unchanged and pass.
- [x] The panel's page is served by the tray app and runs the extension's own panel script, with no second copy of it. The extension's tests still pass in Chromium and in Edge.
- [x] **Seam 1 extended:** the tray app under test starts its reading side against a fake desktop, with Windows' OCR real on fixture pictures. Tests cover: swallowed and let-through events; the word and the sentence from a Foxit and an Acrobat picture of the test book; the Lookup saved in General with the app's name (read from the Notebook's file); the start, lines and end sent to the panel's page.
- [x] **Seam 2:** the Windows panel's page, loaded in the test browser with the reading side's messages played by the test, shows a streamed Explanation right to left in the panel's font.
- [x] Measured on the real apps and written into this ticket: from the Ctrl+click to the first words, and the time of the picture and of OCR.

## Hand checklist

For the agent, on the real programs with the test book (driving them with sent input and screenshots where it can):

- [x] A Lookup in Foxit and in Acrobat: the right word, the right sentence, the panel at the right edge.
- [x] The reading app kept its focus: the arrow keys scroll with the panel open, and a click on ✕ doesn't move the focus.
- [x] A Ctrl+click in File Explorer still chooses several files.

## Comments

**2026-12-07, built.** Tests: 559 in the tray app (19 new in `ReadingAppLookupTests.cs`, seam 1, and 6 in `PrintedTextTests.cs` for the word rules no fixture picture holds; the paid one skipped; the reading side's tests skip themselves on a Windows with no English text recognition) and 235 in a real browser, in Chromium and in Edge (7 new in `extension/tests/windows-panel.spec.js`, seam 2). The Notebook's file is unchanged (no new version): a reading app's Lookup goes to General, which every Notebook already has.

**The reader's try** (a trial copy): a Lookup in Foxit was right. In Acrobat, at a larger zoom than its default, Windows misread the word and the model answered NO EXPLANATION; the cause and the measurements are in ticket 04, with a skipped test that reproduces it. The panel also showed "Turn off on this site" under that line, which a reading app's panel must never show: fixed in the panel's own styles, with a seam-2 test.

**Code review** (standards and spec, two reviewers). Fixed: a picture Windows couldn't take no longer stalls the reading side for good; a refused hook or text recognition no longer stops the app from starting; Pause is checked before the panel's links and try again; the timing a panel sends is checked as the extension's is; the capture test's abbreviations and the extension's address rule are followed in full; the panel window is closed with the app; unused fields went. Already built here ahead of tickets 02 and 04 (the links, the light or dark look, the timing, the black-picture fallback): noted in those tickets. Left for ticket 02, written there: `windows-panel.js` repeats `main.js`'s handling of a reply's events, to be shared when the notices come.

### Verified first

- **The panel window never takes the focus.** A throwaway WebView2 window with `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST`, shown without activation and answering `WM_MOUSEACTIVATE` with `MA_NOACTIVATE`, was shown over Foxit and clicked (its text, a link, its ✕): Foxit stayed the foreground window with the same focused control each time, the clicks reached the page as trusted clicks, and the arrow keys kept scrolling Foxit with the panel open and after ✕. Not on the taskbar, not in Alt+Tab. `WM_MOUSEACTIVATE` never reaches the form itself (WebView2's own child window answers it), and the styles are enough. No native fallback is needed. The hidden window is activated once, inside the app, when its web view is made at the app's start; never after. That doesn't take the front of the screen: a copy started as Windows starts it at sign-in (`--background`), with Foxit in front, made its web view 1.5 s in, and Foxit stayed in front throughout (checked every 20 ms for 12 s).
- **Global low-level hooks run on this PC**: a .NET program's `WH_MOUSE_LL` and `WH_KEYBOARD_LL` hooks heard every event; the security software didn't stop them.
- **Program files as installed here:** `Acrobat.exe` (64-bit Acrobat; the older 32-bit `AcroRd32.exe` is also known), `FoxitPDFReader.exe`, `Kindle.exe` (a packaged app, `AMZNKindle.AmazonKindleReadingApp`), `Thorium.exe`, `WINWORD.EXE`.
- **Windows' text recognition here:** en-GB, en-US and Norwegian installed; it takes pictures up to 10,000 pixels across.

### Measured on the real apps (the test book, page 6)

| | Picture (taken at the press) | Text read | First words | Whole answer |
|---|---|---|---|---|
| Foxit, first Lookup in the window (×3) | 108 ms | 1,107 ms | 3.5 s | 4.9 s |
| Foxit, later Lookups (text height known: ×1) | ~110 ms | 98 ms | 1.2 s | 2.1 s |
| Acrobat, small text (×3) | 127 ms | 818 ms | 2.1 s | 3.5 s |

Times from the release of the Ctrl+click, as the panel's page measured them; the picture is taken at the press, beside the worker that reads the text, so it was always ready by the release. The first Lookup in a window reads a band of the whole window's width at ×3, because its text height isn't known yet: about a second of the wait. Cropping the band to the clicked column (spec, "The area") would cut that; it is not built yet.

### Hand checklist, as done

Driven with sent input on the real programs, with a trial copy of the app (`--trial-data-folder`) and the reading side's log (`RTD_READING_LOG=1`).
- Foxit: Ctrl+click on "rich" and on "entered" gave the right word and sentence; the panel opened at the right edge of Foxit's window and streamed a Persian Explanation. Acrobat: "who" in "A man entered who could hardly …", the same. Two Ctrl+clicks on empty space did nothing and made no call.
- Foxit stayed in front with the same focused control: six Down arrows scrolled it with the panel open; a click on ✕ closed the panel and left the focus; six Up arrows scrolled it after.
- File Explorer: a click on one file and a Ctrl+click on another left both chosen.
- A first Ctrl+click on a window the pointer has never moved over reaches the app (the process isn't known yet): sent input that jumps the pointer showed it. A reader's pointer always moves there first.

### How it works

- **`ReadingSide/`** holds the reading side: `IDesktop` (the one outer edge: hooks, windows, pictures, the panel), `WindowsDesktop` (Windows itself), `ReadingApps` (the five tried apps by program file, and a cache by process), `TextRecognition` (Windows' OCR, the band and the enlargement), `PrintedText` (the capture test's word and sentence rules, ported from `capture_test.py`, with the extension's word rule and address shapes), and `ReadingAppLookups` (hears the hooks, swallows a Ctrl+click's press and release over a reading app, and runs the Lookup).
- **The hooks' thread only decides.** A press with Ctrl over a known reading app is swallowed and its picture taken at once on another thread; the release is swallowed and the Lookup handed to a worker. Learning what a process is happens on the worker, from the pointer's moves (at most every 100 ms) and from clicks. Pause lets everything through, and is checked again before every model call the panel asks for (try again, More, Another meaning), as the extension's door does.
- **The word under the point** is the capture test's: a word whose box holds the point, give or take 3 pixels, else the nearest word within 40 pixels (a line's height counting three times), so a Ctrl+click just beside a word still finds it. The spec's "the OCR word whose box holds the point" is that rule in short. Full stops after the capture test's abbreviations ("Fig.", "No.", "pp.", "etc." and the titles), in capitals or not, and after a letter alone don't end a sentence; an address joined to a word by a dash ("online—example.com") is skipped as the extension skips it.
- **If Windows refuses the hooks or the text recognition**, the reading side stays off and the web pages' side runs as before.
- **"Where it was read"**: `ExplainRequest.ReadingApp` (the app's display name; the book's title comes with ticket 05). It is never read from JSON, so the extension's door still takes only web pages. Such a Lookup is saved in General with the app's name as its reading app.
- **The panel window** (`Ui/PanelWindow.cs`) shows `/app/panel`: `Pages/panel.html` and `windows-panel.js`, which load the extension's own `panel.js`, `panel-position.js` and `page-highlight.js`, built into the app from `extension/src/content` (no copy in the tray's folder). The messages between them are listed at the top of `windows-panel.js`. The page measures the panel at once after each message (a hidden web view draws no frames), and the window shows when it hears the size: at the right edge of the reading app's window, 16 CSS pixels in, as tall as the answer or the window allows.
- **`panel.js`** finds its font file beside its page when it runs outside the extension.
- **The target framework** is `net10.0-windows10.0.19041.0`, for Windows' OCR; the build adds `Microsoft.Windows.SDK.NET.dll` and `WinRT.Runtime.dll` (in `THIRD-PARTY-NOTICES.md`).
- **The tests' fake desktop** (`Support/FakeDesktop.cs`) plays the hooks' events over windows that show fixture pictures (`Pictures/`: Foxit and Acrobat on page 6, and Foxit's cover), with Windows' OCR real. At Acrobat's size Windows reads "Heavy" as "Heaty"; the test accepts that misread, as the spec does.