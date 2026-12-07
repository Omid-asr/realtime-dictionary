# 01: First Lookup in a PDF reader

**What to build:** the reader Ctrl+clicks a word in an ordinary paragraph of a PDF in Foxit or Acrobat, and a panel at the right edge of the reading app's window streams the Explanation of that word in that sentence, while the reading app keeps its focus. The Lookup is saved in General, with the reading app's name. This is the thinnest path through the new reading side of the tray app: the desktop interface (the one outer edge for Windows) and its fake for the tests; the low-level hooks on their own thread, for Ctrl+click only; the five tried reading apps known by their program files, all on, with no list in the main window yet; the picture of the window and Windows' own OCR with the capture test's rules for the word and the sentence; "where it was read" of the Windows kind; Explain called in-process; and the panel window, a WebView2 page served by the tray app that runs the extension's own panel script. Titles, the placement rules, the highlight, the other triggers and Translation come in later tickets. Spec: [Milestone 2](../spec.md), sections "What is built where", "The hooks", "Reading the screen", "Requests and the Meaning Engine" and "The panel window".

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] **Verified first, and written into this ticket:** a topmost WebView2 window that a click never activates (`WS_EX_NOACTIVATE`, and `MA_NOACTIVATE` on a click), not on the taskbar or in Alt+Tab. If it can't be kept from taking focus, the panel is the native WinForms fallback with the same lines and wording tables, and the ticket says so.
- [ ] **Also verified and written in:** a .NET program with global low-level hooks runs on this PC without its security software stopping it; the program file names of Acrobat, Foxit, the Kindle app, Thorium and Word as installed here.
- [ ] Ctrl+click with the left button on a word in Foxit and in Acrobat is swallowed (the press and the release) and opens a panel at the right edge of the reading app's window that streams the Explanation (pronunciation, the Expression and its kind, the meaning, the Persian equivalents) in the Explanation Language, at the reader's text size.
- [ ] The reading app keeps the keyboard focus: with the panel open, the arrow keys still scroll the PDF. The panel's ✕ closes it without activating it.
- [ ] A Ctrl+click in a program that isn't a reading app, and in Chrome or Edge, reaches that program untouched. A plain click, a double-click, the wheel and Ctrl with a key always reach the reading app.
- [ ] A Ctrl+click on empty space or a picture in a reading app does nothing and makes no call.
- [ ] The hook procedures never wait: whether a window belongs to a reading app is answered from a cache by process, filled off the hook's thread.
- [ ] The word and the sentence follow the capture test's rules: the ±320 px band, the enlargement by text height, the word rule (at least one Latin letter, apostrophes and hyphens inside, letters with digits, addresses skipped), line-end hyphens joined, pieces of one printed line joined, and the stops (a paragraph or heading break, a change of text size, a full stop except after abbreviations and initials).
- [ ] OCR uses English (en-GB, else en-US, else any English language installed). The tray app's target framework is a versioned Windows one.
- [ ] The Lookup is saved in General, with the reading app's display name and its trigger. Repeats are free; a name and `NO EXPLANATION` are not saved, as on web pages.
- [ ] Explain takes "where it was read" of either kind. The extension's door still accepts only a web page; its tests are unchanged and pass.
- [ ] The panel's page is served by the tray app and runs the extension's own panel script, with no second copy of it. The extension's tests still pass in Chromium and in Edge.
- [ ] **Seam 1 extended:** the tray app under test starts its reading side against a fake desktop, with Windows' OCR real on fixture pictures. Tests cover: swallowed and let-through events; the word and the sentence from a Foxit and an Acrobat picture of the test book; the Lookup saved in General with the app's name (read from the Notebook's file); the start, lines and end sent to the panel's page.
- [ ] **Seam 2:** the Windows panel's page, loaded in the test browser with the reading side's messages played by the test, shows a streamed Explanation right to left in the panel's font.
- [ ] Measured on the real apps and written into this ticket: from the Ctrl+click to the first words, and the time of the picture and of OCR.

## Hand checklist

For the agent, on the real programs with the test book (driving them with sent input and screenshots where it can):

- [ ] A Lookup in Foxit and in Acrobat: the right word, the right sentence, the panel at the right edge.
- [ ] The reading app kept its focus: the arrow keys scroll with the panel open, and a click on ✕ doesn't move the focus.
- [ ] A Ctrl+click in File Explorer still chooses several files.
