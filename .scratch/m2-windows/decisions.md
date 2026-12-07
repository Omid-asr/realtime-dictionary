# Milestone 2: decisions before the spec

Settled with the user on 2026-12-07 (`STEP-BY-STEP.md`, step E1), in a `/grill-with-docs` session. This is the input for `/to-spec` (step E2), which writes `spec.md` beside this file.

Not committed yet: this file, `GLOSSARY.md`, `STEP-BY-STEP.md` (E1 ticked, E2 and the E4 table) and a note in ticket 19. Commit them with the spec.

Start from these too:

- the [Windows capture test](../v1/issues/08-windows-capture-test.md) and its rules for capture;
- the Milestone 2 decisions in the Comments of [ticket 19](../m1-web/issues/19-translate-selected-text.md);
- the [Milestone 1 spec](../m1-web/spec.md);
- `GLOSSARY.md`: **Reading app** is new, and **Translation** and **Reading Source** were reworded in this session.

## What the milestone is

Lookups and Translations in the Windows **reading apps**, through the tray app from Milestone 1, with the same panel as on web pages. The Meaning Engine, the Notebook, the cost limits and the settings are reused.

## Decided with the user

### 1. Where the dictionary works: reading apps only

The dictionary works where the user reads, not in every program.

- **Reading apps** are the browsers (through the extension, as now) and, on Windows, the PDF readers, the ebook readers, the Kindle app and Word. Every other program is left alone: Ctrl+click, double-click and the rest keep their own meaning there (for example choosing several files in File Explorer).
- **Five reading apps are tried and approved by hand:** Acrobat, Foxit, the Kindle app, Thorium and Word. Acrobat matters most for other people, since it is the usual default for PDFs. (On this PC Foxit is the default.)
- **A ready list of other well-known PDF and ebook readers** comes with the app, untried. The dictionary tries them as they are: they may work well, partly, or not at all. The user wants this, and does not want the app kept out of readers nobody tested.
- **The main window lists the Windows reading apps.** Each one can be turned off. The reader can also add another program they read in, chosen from the programs open at that moment.
- **The panel's last line** in a Windows reading app is «در این برنامه خاموش شود» / "Turn off in this program", like "Turn off on this site".
- **PowerPoint, Excel and Outlook are not on the ready list.** This replaces the 2026-12-05 note in ticket 19 that the Office programs join. The reader can add them by hand. Ctrl+click is their own everyday tool (choosing several emails, cells or shapes), and they get nothing special.
- At first the user's answer was read as "every program", and the user corrected it: "only in the readers, where we are reading". Guards for every program (a built-in off list, letting clicks on list items through, double-click only in some programs) were discussed for that reading and **dropped**. Every trigger (Ctrl+click, double-click, Dictionary Mode) works the same in every reading app.

### 2. Translation: the same gesture as on web pages

- The reader selects text the usual way, then Ctrl+clicks on the selection. That is a Translation.
- Ctrl+click on a word outside the selection is a Lookup, and the selection stays.
- A selection of one word is a Lookup of that word.
- How the app knows the click was on the selection is a technical matter (see below). The text itself is taken as a copy would take it (ticket 19's decision): a simulated Ctrl+C, then the clipboard is put back.

### 3. Links in Word: the Lookup wins

In Word, Ctrl+click is how a link opens. As in the browser, Ctrl+click on a word in a link looks the word up, and the link does not open. To open a link in Word, the reader right-clicks it. The same holds for links in the other reading apps (footnotes in Thorium and the Kindle app).

### 4. Text that can't be copied: a box, and the panel says so

- **The box:** the reader holds Ctrl and drags a box around the text. On release, the text in the box is read off the screen (OCR) and translated.
- **The panel tells the reader, at that moment.** The user insisted on this: the reader can't know what to do otherwise. When a Ctrl+click on a selection brings no text, the panel shows one line instead of a Translation, in the reader's language: "This text can't be copied. Hold Ctrl and drag a box around it." Then the box does its work. This covers:
  - a copy that is refused (a locked PDF, a Kindle book whose copy limit is used up);
  - a copy that brings only a picture (a scanned page, a picture in Word).
- The box is for Translation only, and only in the Windows reading apps.

### 5. PDFs inside Chrome and Edge: the last ticket of this milestone

A PDF opened in the browser's own viewer (for example by clicking a link to a paper) is a reading place too. The extension can't run there, so the tray app reads it like any other reading app. The browser has to tell the tray app which tab shows a PDF, because everywhere else in the browser the extension does the work. It comes after the five reading apps work.

## Chosen by Claude (technical, each can change)

The user was told the first three.

- **The panel is the same panel.** Reuse the extension's panel (`extension/src/content/panel.js`, `panel-position.js`) in a topmost, never-activated window that hosts WebView2 and is served by the tray app, as the main window's pages already are. That way the wording, right-to-left, the Vazirmatn font, the text size and the links are not built twice.
  - **Verify first:** a WebView2 window that a click never activates. The prototype's tkinter panel used `WS_EX_NOACTIVATE` and `MA_NOACTIVATE`; WebView2 draws in another process.
  - If WebView2 can't be kept from taking focus, the fallback is a native WinForms panel.
- **Word: its own text first.** Try UI Automation's text pattern in Word (the range at the point, the selection) for the word, the sentence and the selection; OCR otherwise. Word was not in the capture test.
- **Lookups in a reading app that gives no title** go to General with the app's name beside it ([ADR 0002](../../docs/adr/0002-untitled-lookups-go-to-general.md)).
  - The five tried apps give their titles: the window title for Acrobat, Foxit, Thorium and Word (the document's name), and UI Automation for the Kindle app.
  - For an untried reading app, use its window title only where it plainly has the "<title> - <app>" shape. Otherwise use General.
- **Telling a Translation from a Lookup** (the open question of ticket 19):
  - **Word:** ask Word for the selection through UI Automation.
  - **Elsewhere:** the app already grabs the window at the Ctrl+click. If the clicked word sits on a selection colour (unlike the page's own background), the app sends a copy. If the copy holds more than one word, it is a Translation. If it holds no text, the panel shows the "draw a box" line. Otherwise it is a Lookup, and the clipboard is left as it was.
  - The reader's own highlights in Kindle and Acrobat are coloured too. A copy then brings nothing, so those still need care: maybe the drag the mouse hook saw is needed as well.
  - Settle this per reader in the hands-on test.
- **Hooks:**
  - The low-level mouse and keyboard hooks run on their own thread.
  - Ctrl+click is swallowed only when the window under the pointer belongs to a reading app that is on. Cache the decision by process, so the hook answers at once.
  - The browsers are left to the extension, except for the PDF tab (decision 5).
- **Capture:**
  - `PrintWindow` with full content, then `Windows.Media.Ocr` (en-GB, else en-US). If the capture is black, grab the screen instead.
  - Per-monitor DPI awareness is already set in the tray app.
  - OCR needs a versioned target framework (for example `net10.0-windows10.0.19041.0`).
  - The OCR band, the enlargement and the sentence rules are in the capture test.
- **Ctrl twice** flips Dictionary Mode while a reading app is in front. The short notice shows by the pointer, since there is no page to show it on.
- **The dragged panel's place in Windows reading apps** is kept in screen terms, apart from its place in the browser.
- **The list of Windows reading apps belongs to the PC**, unlike the sites turned off: programs differ from device to device.
- **Keep the Explanation Language open to more languages.** The user chose this on 2026-12-07 as a later development opportunity, not part of this milestone: English text explained in about ten languages (Persian, English, Arabic, French, German, Spanish, Brazilian Portuguese, Norwegian, Swedish, Chinese). So don't build the Windows panel and its wording as if Persian and English were the only two. Reading text in other languages was discussed and dropped: the text read stays English, so "the text is English" may stay in the capture code (the OCR language, the rule for what counts as a word).
- **Speed target:** as on web pages (first words in about 1.5 s), plus the screen reading. That is about 0.3 s, and up to about 1 s for Acrobat's small print at ×3 until cropping to the column is tried.

## Where Milestone 1's code stands (survey, 2026-12-07)

- **The panel lives only in the extension.** The tray app has no panel, no hooks, no OCR, no UI Automation and no overlay windows.
  - Its windows are WinForms forms hosting WebView2, with pages under `tray/src/RealtimeDictionary/Pages/`.
  - The small window takes focus and closes when it loses it, so it is no model for the panel.
- **Requests assume a web page.** `ExplainRequest` and `TranslateRequest` require Chrome or Edge and an http(s) address.
  - `LookupRunner.NewLookupFrom` takes the source's identity from the address.
  - `reading_source.address` is UNIQUE and nullable, and `lookup.reading_app` holds the browser.
  - A book has no address, so it needs its own identity. Decide in the spec whether the same title in two apps is one book.
  - `LookupRunner.ExplainAsync`, `TranslateAsync`, `MoreAsync` and `AnotherMeaningAsync` return event streams, so a Windows panel can be driven in-process or over the same local API.
- **General** has its fixed id, but no code writes a Lookup to it yet.
- **Settings keyed by site** (`SitesOff`, `ReaderSettings.WhyNothingStarts`, "Turn off on this site") need a reading-app counterpart. `PanelPosition` is in page pixels.
- **What reaches the model for Explain** is the Explanation Language and the marked sentence only. The text before and after does not go to the model. OCR misreads ("betyl" for "beryl") therefore reach the model as they are. The capture test suggested sending a line or two of context; any change to the Explain prompt follows the Quality bar (Claude suggests a check, the user decides).
- **Install:** self-contained single file in `%LOCALAPPDATA%\Programs\Realtime Dictionary`. It already starts at sign-in through the per-user Run key.

## Facts about this PC

- Word (Microsoft 365, `Office16\WINWORD.EXE`), Acrobat (`Acrobat DC\Acrobat\Acrobat.exe`), Foxit PDF Reader (the default for `.pdf`), Thorium and the Kindle app 1.2.4426.0 are installed. Outlook is in use.
- OCR languages installed: en-US, en-GB.
- Windows 11 Enterprise, no administrator rights.
  - The low-level hooks and screen capture worked in the Python prototype.
  - Check early that a .NET build with a global keyboard hook isn't stopped by the PC's security software.

## Still to try by hand (in the tickets, by Claude where it can drive the reader itself)

- Word: Lookups, Translation, links.
- Each reader: the selection-colour check, copy, the "draw a box" line, and the box itself.
- Left untested by the capture test: a second monitor, dark and sepia themes, a sentence across a page break, and whether the panel covers Kindle's own menu after a double-click.
- Claude runs these checks itself wherever it can drive the reader. The user tries only what truly needs them, at step E4.
