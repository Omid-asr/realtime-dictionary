# Windows capture: Acrobat, Foxit, Kindle and an EPUB reader

Research for ticket [01 Windows capture](../issues/01-windows-capture.md). Written 2026-12-03.

Every claim links to a source in the [Sources](#sources) list at the end, for example [S1].

- Microsoft docs, vendor docs and source code are **primary** sources.
- Forum posts, blogs and vendor marketing are marked **(user report)** or **(vendor blog)**. They are weaker evidence.
- Some facts were checked read-only on this PC on 2026-12-03 (installed versions, registry values, OCR languages). These are marked **(checked on this PC)**.

---

## 1. Short answer

1. **Kindle for PC no longer exists.** Amazon stopped supporting the legacy "Kindle for PC" app on 30 June 2026 [S30][S31]. The replacement is a new Microsoft Store app, **"Amazon Kindle: Reading App"**. It runs only on Windows 11 x64, was first available on 1 June 2026, and was last updated on 2 December 2026 [S32]. Amazon doesn't document how the new app is built. Most of the Kindle answers below must therefore come from the hands-on test.
2. **No single method gets all three things: word, sentence and title.**
   - **Simulated Ctrl+C** copies only the selection. It can give the word, but it can never give the sentence.
   - **The sentence** must come from UI Automation (UIA) or from OCR.
   - **The title** comes from the reader's window title. This works for every reader except Kindle, where it is unknown.
3. **OCR is the only method that works in every reader.** It even works for Kindle and for copy-protected PDFs, and it doesn't touch the reader at all. Windows' built-in OCR returns each word with its position on the screen [S9]. The helper can then find the word under the cursor and the lines around it. English OCR is already installed on this PC, and the largest image it accepts is 10,000 px (checked on this PC).
4. **UIA is promising only for the Chromium-based EPUB readers (Thorium, Readest).** Chromium has supported UIA natively, and by default, since version 138 [S17]. Its text support includes the current selection and the text at a screen point [S18].
   - Acrobat and Foxit expose PDFs only through the older MSAA interface: some paragraph text, but no selection [S20][S21].
   - In Acrobat, an accessibility client can trigger a modal "untagged document" dialog [S25], which steals focus. A recent user report also describes a slowdown [S23].
5. **A popup that doesn't steal focus is well supported by Windows.** Use a top-most tool window with `WS_EX_NOACTIVATE`, show it without activating it, and refuse activation on mouse clicks [S4][S5][S6]. Details are in section 6.
6. **Recommended free EPUB reader: Thorium Reader** (3.5.1).
   - Its window title contains the book title [S40].
   - It is Chromium-based, so it should expose the selection and the sentence through UIA [S17][S18].
   - Ctrl+C works for books without DRM [S40].
   - It is built for screen readers, and since version 3.3 it no longer changes its layout just because an accessibility client connects [S42].
   - Second choice: Readest. Fallback: calibre's viewer.
7. **Kindle Cloud Reader (now "Kindle for Web") isn't a better route.** In the browser, its page text is scrambled glyph codes [S36][S37]. The browser extension therefore can't read the word or the sentence, and OCR is needed there too. It is only useful as a fallback, if the desktop app blocks screen capture.

### What this changes in BUILD-GUIDE's capture hypothesis

BUILD-GUIDE says: "reads the selection through UI Automation, falls back to a simulated Ctrl+C … and as a last resort runs Windows' built-in OCR". Three corrections:

- **OCR is a routine step, not a last resort.** Ctrl+C can't deliver the sentence. For Acrobat, Foxit, calibre and SumatraPDF, the realistic pipeline is "Ctrl+C for the exact word or phrase, then OCR for the sentence".
- **Use UIA per reader, not first everywhere.** Use it first in Chromium-based readers. Skip it in Acrobat unless the test shows it is safe.
- **"Kindle for PC" must become the new Kindle app.**

---

## 2. Per-reader table (the deliverable)

Confidence scale:

- **High**: primary source, or source code.
- **Medium**: the API exists, but nobody has shown it working in this reader.
- **Low**: unknown, or contradicted by evidence.

The last column is about focus. Every method below reads text without moving focus. It lists only the known risks.

| Reader (version) | Selected word / phrase | Sentence around it | Book or document title | Best method (in order) | Confidence | Focus risk |
|---|---|---|---|---|---|---|
| **Adobe Acrobat 64-bit** (26.003.22182 on this PC) | Ctrl+C. Fails if the PDF forbids copying [S26]. | OCR around the selection. UIA/MSAA paragraph text is only a maybe [S20]. | Window title: the file name, or the PDF's own Title if the PDF asks for it [S27][S28]. | Ctrl+C, then OCR. UIA off unless the test says it is safe. | Word **High**. Sentence **Medium** (OCR). Title **High**. | UIA/MSAA may trigger the modal "untagged document" dialog [S25] and a slowdown [S23]. |
| **Foxit PDF Reader** (2024.2.3, 32-bit, on this PC) | Ctrl+C. Same copy-permission caveat. | OCR. MSAA/PDDom like Acrobat is a maybe [S22]. | Window title: the file name, or the PDF Title when set [S29] (user report). | Ctrl+C, then OCR. | Word **High**. Sentence **Medium**. Title **Medium-High**. | Unknown whether Foxit has an Acrobat-style tagging prompt. Test it. |
| **Kindle: new "Amazon Kindle: Reading App"** (Store, 2026) | OCR of the word under the cursor. UIA unknown [S33][S34]. Ctrl+C unknown, and it may use up the book's copy limit [S35] (vendor blog). | OCR. | Unknown. Fallback: an "Active Source" the user picks once, or OCR of the book header. | OCR ("point at a word, press the key"). | **Low-Medium** overall. Depends on the app not blocking screen capture (unknown). | None known for OCR. Ctrl+C may pop up a "copy limit" message [S35]. |
| **Kindle for Web** (read.amazon.com, in Chrome or Edge) | OCR. The page text is scrambled, so neither the extension nor Ctrl+C gets real text [S36][S37]. | OCR. | Browser tab title (contents unverified). | OCR. Use only if the desktop app fails. | **Medium-Low**. Should work, but it is no better than the app. | None for OCR. |
| **Thorium Reader 3.5.1** (Electron 41 / Chromium 146) | UIA `GetSelection` [S18], or Ctrl+C. | UIA: expand to the paragraph, then cut out the sentence. OCR as fallback. | `Thorium - <book title>` [S40]. | UIA, then Ctrl+C, then OCR. | Word **High** (Ctrl+C), **Medium** (UIA). Sentence **Medium**. Title **High**. | Low. Thorium no longer switches layout when an accessibility client appears [S42]. |
| **Readest 0.12.x** (Tauri / WebView2) | UIA (WebView2 is Chromium) [S44][S17], or Ctrl+C. | UIA paragraph, or OCR. | `Readest - <book title>` since Aug 2026 [S45]. | Same as Thorium. | **Medium**. Its accessibility is less proven than Thorium's. | Unknown. |
| **calibre E-book viewer** (9.19.0) | Ctrl+C. | OCR. UIA is unlikely to work: a screen reader can't read the viewer text [S47] (user report), and the author says accessibility must come from Qt WebEngine [S47]. | `<book title> [EPUB] — E-book viewer` [S46]. | Ctrl+C, then OCR. | Word **High**. Sentence **Medium** (OCR). Title **High**. | Low. |
| **SumatraPDF** (3.6.1 stable) | Ctrl+C. | OCR. Its UIA text support covers PDF, XPS and DjVu only, not EPUB, and is only in pre-release builds [S49]. | `<file name> - [<book title>] - SumatraPDF` [S51]. | Ctrl+C, then OCR. | Word **High**. Sentence **Medium**. Title **High**. | Low. |

---

## 3. How each capture method works, and its limits

### 3.1 UI Automation (UIA)

- **What it offers.** For apps that support the Text pattern, the helper can:
  - read the user's selection (`GetSelection`);
  - get an empty text position at a screen point (`RangeFromPoint`) [S7];
  - grow a range to a word, line, paragraph, page or the whole document (`ExpandToEnclosingUnit`) [S8].
- **There is no "sentence" unit.** The units are Character, Format, Word, Line, Paragraph, Page and Document [S1]. If the app doesn't support a unit, the range grows to the next larger unit it does support [S8]. The helper must therefore take the paragraph (or a few lines) and cut out the sentence with its own code.
- **Threading.** Make UIA calls from a separate thread that owns no windows and uses COM's multithreaded mode. Calling from the UI thread can make the client very slow or unresponsive [S10].
- **Timeout.** By default, UIA waits up to 20 seconds for an unresponsive app [S11]. The helper should set a much shorter timeout, so that a stuck reader can't freeze the popup.
- **Focus.** UIA only reads; it doesn't move focus. But some apps react when an accessibility client appears:
  - Acrobat may show a tagging dialog [S25];
  - older Thorium versions switched to scroll mode [S42].

### 3.2 Simulated Ctrl+C, then restoring the clipboard

- **Sending the keys.** `SendInput` types Ctrl+C into the foreground window, which is the reader, so focus doesn't move. Two traps [S12]:
  - It is subject to UIPI: it fails silently against an app running as administrator. **Readers must not run elevated.**
  - It doesn't reset the keyboard state. If the user is still holding the hotkey's modifiers (for example Alt), the reader receives Ctrl+Alt+C instead. The helper must wait until the modifiers are released, or send key-ups first.
- **Knowing the copy happened.** `GetClipboardSequenceNumber` goes up whenever the clipboard contents change [S13]. If it doesn't change within a short wait, either nothing was selected or copying is blocked. Fall back to OCR.
- **Restoring the clipboard.** Save the user's clipboard first, then write it back afterwards.
  - When writing it back, add the `ExcludeClipboardContentFromMonitorProcessing` format. Then the restore isn't added to Win+V history or to cloud sync [S3].
  - The reader's own copy can't be marked this way, because the reader writes it, not the helper. **If Windows clipboard history is on, each looked-up word will appear in Win+V history** (and sync to other devices if cloud clipboard is on) [S3].
- **What it can't do.** It delivers only the selection: the exact word or phrase, never the sentence.
- **When it is blocked:**
  - PDFs whose security settings forbid copying [S26];
  - Kindle's per-book copy limit [S35] (vendor blog);
  - LCP-protected books in Thorium [S40].

### 3.3 OCR around the cursor (Windows.Media.Ocr)

- **What it gives.** `OcrEngine.RecognizeAsync` returns lines, and each line contains words with their text and position [S9].
  - The helper captures a region around the cursor, finds the word under the cursor (or the word Ctrl+C returned), then walks back and forward across lines to the sentence boundaries.
  - Installed OCR languages on this PC: en-US, en-GB and nb. `MaxImageDimension` = 10000 (checked on this PC; property documented in [S9b]).
- **Why it is the universal fallback.** It reads pixels, so it doesn't depend on the reader's internals. It also never touches the reader, so it can't steal focus.
- **Limits:**
  - **It doesn't know what is selected.** Fine when Ctrl+C has given the exact word: just find that word in the OCR result. In Kindle (no Ctrl+C), the user points at a word instead. A **multi-word phrase selected in Kindle** would need the helper to detect the highlight colour. That is unproven; the test should check it.
  - **It is blocked if the app hides its window from screen capture** (`SetWindowDisplayAffinity`). Such a window then shows no content, or doesn't appear at all, in captures [S14].
    - The legacy Kindle app reportedly didn't do this [S35] (vendor blog).
    - **The new Kindle app is unknown.**
  - **It needs care with layout:** hyphenated line breaks, two-column PDFs, small fonts, dark or sepia themes.
- **Not needed:** the newer Windows AI text-recognition API is for Copilot+ PCs and packaged apps [S15]. `Windows.Media.Ocr` is enough.
- **DPI.** Make the helper Per-Monitor V2 DPI-aware (via its manifest), so that cursor positions, UIA rectangles and screenshot pixels use the same coordinates [S16].

### 3.4 The title

`GetWindowText(GetForegroundWindow())` gives the reader's window title. Strip the reader-specific suffix; the formats are in the table above. The UIA client for that window is not needed for this.

---

## 4. Reader-by-reader evidence

### 4.1 Adobe Acrobat (64-bit)

- **On this PC:**
  - Adobe Acrobat (64-bit) **26.003.22182**.
  - Protected Mode is on (`HKCU\Software\Adobe\Adobe Acrobat\DC\Privileged\bProtectedMode = 1`).
  - Plug-ins include `Accessibility.api`, `PDDom.api` and `MakeAccessible.api`.
- **How Acrobat exposes text.** Acrobat exports PDF content through **MSAA** (an older accessibility interface) plus its own COM interfaces [S20].
  - Document and page objects return nothing for the selection. Adobe's SDK describes **no way to read the user's current text selection**.
  - A content element's value is all the text in that element.
  - Hit-testing is coarse.
  - Headers and footers are not exposed [S20].
- **No UIA.** NVDA's Acrobat support uses IAccessible plus the PDF DOM. It doesn't use UIA or the user's selection [S21]. A 2023 community question asking Adobe for a UIA roadmap has no answer [S24].
  - So, through UIA, the best Acrobat can give is the "LegacyIAccessible" value of the element under the cursor: paragraph-ish text. **Medium-Low** confidence.
- **Risk: Acrobat reacts to accessibility clients.**
  - There is a preference *Enable assistive technology support* (Preferences > Accessibility).
  - A November 2026 **user report** on Reader 26.2 says Acrobat's `Accessibility.api` saturated the UI thread when driven through Oleacc/UIAutomationCore. Turning that preference off fixed it [S23].
  - Separately, the *Confirm before tagging documents* preference (Reading category) makes Acrobat show a **modal** dialog, "Reading an untagged document with assistive technology". It appears when an accessibility client reads an untagged PDF [S25]. That source is a 2015 post by Adobe's accessibility lead, and the dialog would steal focus. **Test whether the helper triggers it.**
- **Copying.** Acrobat's security settings can block copying while still allowing screen-reader access [S26]. For such PDFs, Ctrl+C fails; OCR still works.
- **Protected View and Protected Mode** [S19]:
  - **Protected View** opens untrusted files (for example downloads) read-only, with an "Enable All Features" bar.
  - **Protected Mode** is a sandbox that is on by default and invisible to the user.
  - A 2018 **user report** says a screen reader didn't work until "Enable All Features" was clicked [S19b]. **Test Ctrl+C on a downloaded PDF.**
- **Title.** The title bar shows the file name, or the PDF's Title when the PDF sets *Initial View > Show: Document Title* (`DisplayDocTitle`) [S27].
  - A preference, *Always use file name as document title*, exists on the continuous track (user report) [S28].
  - The app suffix may say "Acrobat Pro/Standard (64-bit)" even in Reader mode (user report) [S28].

### 4.2 Foxit PDF Reader

- **On this PC:** **2024.2.3.25184, 32-bit** (installed in `Program Files (x86)`). Plug-ins include `PDFAccessibility.fpi`, `pddomproxy.dll` and a `JAWSScripts` folder. That matches an Acrobat-style MSAA plus PDF-DOM model.
- **Accessibility.**
  - Foxit says it extended its "PDDom interface (API)" and worked with an NVDA expert [S22].
  - Its docs say NVDA and JAWS work, with *Accessibility > Reading Option* for page or document delivery and reading order [S22b].
  - These are Editor docs; the Reader may differ.
  - No statement about UIA was found. **Treat Foxit like Acrobat:** Ctrl+C plus OCR.
- **32-bit reader, 64-bit helper.** UIA works across the two (it uses a 32/64 helper). Elements can become invalid if passed between threads, so catch errors [S10].
- **Title.** Foxit also shows the PDF's Title instead of the file name when the PDF sets it (user report pointing to a Foxit KB article) [S29].

### 4.3 Kindle: the new "Amazon Kindle: Reading App"

- **Facts from the Store listing** [S32] (product 9P8JQ0JJSTLL):
  - packaged desktop app with `runFullTrust`;
  - x64 only, Windows 11 (build 22000) or later;
  - about 558 MB download;
  - first available 2026-06-01, last updated 2026-12-02.
  - The description lists highlights, notes and "select a word to see its definition". **It doesn't mention copying.**
- **No public technical description.** No primary source says what framework the app uses. A claim that it is "UWP" comes from an AI-written news site and doesn't fit `runFullTrust`, so it is ignored. The test should look inside with Accessibility Insights or Inspect.
- **Screen readers: conflicting statements.**
  - Amazon's help page says "Kindle for Windows" supports Narrator, NVDA and JAWS, including reading by character and word [S33]. Part of that page is carried over from the legacy app.
  - The launch coverage said **"expanded screen reader support, including character- and word-level reading" was "coming soon"** [S34].
  - Narrator is a UIA client, so some UIA text may exist. **UIA text: Low-Medium; must be tested.**
  - The legacy app's screen-reader support (through IAccessible2, as NVDA's `kindle.py` shows) no longer matters [S38].
- **Keyboard and reading aloud.** Amazon's shortcut list has no copy shortcut. The app has its own "Assistive Reader" text-to-speech (Ctrl+A) [S39].
- **Copying.**
  - No official information for the new app.
  - In the legacy app, copying was capped per book by the publisher. Users report ~10% and a "copy limit" message [S35] (vendor blog / user reports).
  - The vendor blog claims the cap is counted per account [S35]. **The helper should not send Ctrl+C in Kindle**: it could use up the user's allowance and pop up a message.
- **Screen capture.** The legacy app reportedly didn't block screenshots [S35] (vendor blog). **The new app is untested.** This is the single biggest Kindle risk.
- **Title.** Unknown. Fallbacks:
  - the UIA name of the book element, if the app exposes one;
  - OCR of the book title shown in the reader header;
  - an "Active Source" the user picks once per session (the same design as Android).
- **DRM.** The app encrypts and sandboxes its book files [S30]. That is irrelevant here, because capture reads the screen, not the files.

### 4.4 Kindle for Web (formerly Kindle Cloud Reader)

- **The name changed:** "Kindle Cloud Reader is now known as Kindle for Web" [S36b].
- **The page text in the browser isn't real text.**
  - An open-source project that studied it found that the reader draws text from its own glyph data, "not a stable semantic text DOM" [S36].
  - A developer write-up says the DOM holds scrambled glyph codes that only Amazon's font maps back to letters [S37].
  - So **the browser extension can't read the word or the sentence**, and copy-paste gives garbage or is blocked [S37][S35b] (vendor blog).
- **OCR of the browser window works**, because it reads the pixels [S35b][S36].
- **Verdict.** Usable, but no better than the desktop app. Use it only if the new desktop app blocks screen capture.

### 4.5 Thorium Reader (recommended)

- **Version.** 3.5.1, released 2026-09-02, using Electron 41 (Chromium 146) [S41]. Free and open source.
- **UIA support:**
  - Chromium-based apps have used native UIA by default since Chromium 138 [S17].
  - Chromium's UIA text code implements `GetSelection`, `RangeFromPoint`, `DocumentRange`, and word, line, paragraph and page units [S18].
  - Electron turns accessibility on automatically when assistive technology is present [S43].
- **Screen readers.** EDRLab says Thorium works with JAWS, NVDA and Narrator [S42].
  - Since 3.3, Thorium's "screen reader mode" (scroll layout, no automatic reading-location tracking) needs an explicit checkbox. The reason: "third-party applications can request the same privileges as assistive technology", which caused false detections [S42].
  - Thorium's code still listens for Electron's accessibility signal, but it applies the mode only when that checkbox is on [S42b]. **So the helper's UIA queries shouldn't change Thorium's layout.**
- **Title.** The reader sets `document.title` to `Thorium - <title from the EPUB metadata>` [S40]. Electron's native window title follows the page title unless the app blocks it [S43b].
- **Copying.** Thorium intercepts the clipboard only for LCP-protected publications [S40]. Ctrl+C works normally for DRM-free EPUBs.
- **Unverified.** Whether UIA reaches into Thorium's book `<webview>`, and whether the first query is slow. Both are test items.

### 4.6 calibre E-book viewer

- **Version.** calibre 9.19.0, released 2026-11-21 [S46].
- **Title.** The viewer sets its window title to `<book title> [<format>] — E-book viewer` [S46]. This is the clearest title of all the candidates.
- **UIA.** The viewer is Qt WebEngine. Qt's Windows accessibility has used UIA since Qt 5.11, with a Text pattern provider [S48].
  - However, a March 2025 **user report** says NVDA can't read the viewer's text.
  - The calibre author replied that "any accessibility linkages have to come from" Qt WebEngine, and suggested the built-in read-aloud instead [S47].
  - **UIA text: Low.** Plan on Ctrl+C plus OCR.

### 4.7 SumatraPDF

- **Version.** Stable 3.6.1, released 2026-04-06 [S50].
- **UIA.** Its UIA provider was **debug-builds only** until a 2026-07-28 commit enabled it in release builds. As of now, that is pre-release builds only [S49].
  - It covers **PDF, XPS and DjVu**, not EPUB [S49].
  - It returns the real selection and supports `RangeFromPoint` (added in August 2026). Its "paragraph" is just the line [S49b].
- **EPUB.** EPUB uses SumatraPDF's own simple e-book formatter, not a browser engine [S52].
- **Title.** `<file name> - [<document title>] - SumatraPDF` [S51].
- **Verdict.** Fine for EPUB with Ctrl+C plus OCR. Possibly useful later as a PDF reader with real UIA, once a stable release ships it.

### 4.8 Readest (second choice)

- **Version and engine.** 0.12.26, released 2026-11-26. Tauri app, so on Windows it renders with Microsoft Edge WebView2, which is Chromium [S44].
- **Title.** Since a pull request merged on 2026-08-07, each window is titled `Readest - <Book Title>` [S45].
- **Verdict.** Same capture approach as Thorium, but its screen-reader track record is much shorter.

---

## 5. Recommended capture order per reader

Run all of this on a background thread, with short timeouts. On the hotkey:

1. Record the foreground window, its title, its process name and the cursor position.
2. Pick the reader profile from the process name.
3. Run the steps below.

- **Thorium / Readest:**
  1. UIA `GetSelection` gives the word.
  2. Expand to the paragraph and cut out the sentence.
  3. If UIA returns nothing, use Ctrl+C for the word and OCR for the sentence.
- **Acrobat / Foxit / calibre / SumatraPDF:**
  1. Ctrl+C gives the exact word or phrase. Restore the clipboard afterwards.
  2. OCR the area around the cursor.
  3. Find that word in the OCR result.
  4. Cut out the sentence.
  5. If Ctrl+C gives nothing (copy-protected PDF), use the OCR word under the cursor.
- **Kindle (app or web):** OCR only. The user points at the word, or selects it, and presses the hotkey. The title comes from the Active Source.

---

## 6. Showing the popup next to the cursor without taking focus

Windows supports this directly:

- **Create** the popup with the extended styles:
  - `WS_EX_NOACTIVATE`: clicking it doesn't make it the foreground window, and it isn't on the taskbar [S4];
  - `WS_EX_TOPMOST`: it stays above normal windows even when inactive [S4];
  - `WS_EX_TOOLWINDOW`: it isn't on the taskbar or in Alt+Tab [S4].
- **Show** it without activating it: `ShowWindow(SW_SHOWNOACTIVATE)`, or `SetWindowPos(HWND_TOPMOST, …, SWP_NOACTIVATE | SWP_SHOWWINDOW)` (the same pattern as Microsoft's example in [S6]).
- **Refuse activation on clicks:** return `MA_NOACTIVATE` from `WM_MOUSEACTIVATE`. Buttons in the popup can then be clicked without activating it [S5].
- **Why this matters here.** Just after the hotkey, the helper may be allowed to take the foreground. "The calling process received the last input event" is one of the conditions in [S6]. So a plain "show window" could steal focus from the reader. This is an inference from the docs; the test confirms it.
- **Framework equivalents** (if the helper isn't raw Win32):
  - WPF: `ShowActivated = false` [S53] (still add `WS_EX_NOACTIVATE` for clicks).
  - WinForms: override `ShowWithoutActivation` [S54].
  - Electron: `showInactive()` plus `focusable: false` [S55].
- **Consequence: the popup never gets keyboard input** (Esc won't reach it). Close it on:
  - the next press of the hotkey;
  - a click elsewhere;
  - the mouse leaving it;
  - a timer.
- **Position.** Place it at the cursor, clamped to the monitor's work area, with Per-Monitor V2 DPI awareness [S16].

**Hotkey.** Use `RegisterHotKey`, which posts `WM_HOTKEY` to the helper. Focus stays on the reader [S2].

- It fails if another app has already registered that combination.
- Windows-key combinations are reserved for the system, and F12 is reserved for debuggers.
- `MOD_NOREPEAT` stops key auto-repeat from firing the hotkey again [S2].
- Pick a combination that clashes with no reader shortcut and no keyboard-layout switch. The user switches between Persian and English.

---

## 7. EPUB reader recommendation: Thorium Reader

Install **Thorium Reader 3.5.1** (free, open source, from EDRLab) [S41]. Why:

1. **Title for free.** The reader window is titled `Thorium - <book title>`, taken from the EPUB's metadata [S40].
2. **The best chance of word plus sentence without touching the clipboard.** It is Chromium-based with native UIA, which can return the selection and the paragraph [S17][S18]. EDRLab builds and tests it for screen readers, including Narrator, which is itself a UIA client [S42].
3. **It won't react to the helper.** Since 3.3, its screen-reader layout changes only happen when the user ticks a checkbox. They no longer happen just because an accessibility client connects [S42].
4. **Ctrl+C plus OCR still work** as a fallback for DRM-free books [S40].
5. **Actively maintained.** 3.5.1 was released in September 2026, and a 3.6 beta is on Electron 44 [S41].

If the test shows that UIA doesn't reach Thorium's book text:

- Try **Readest**: same Chromium engine, and the title is in the window [S44][S45].
- Otherwise use **calibre's viewer**: best title format, but only Ctrl+C plus OCR [S46][S47].

Not recommended:

- **SumatraPDF for EPUB**: no UIA for EPUB [S49], and its e-book formatter is simpler [S52].
- **Kindle for EPUB**: Kindle accepts dragged-in personal documents [S32], but OCR would then be the only option.

---

## 8. What the hands-on test (ticket 08) must verify

Do this for each reader: Acrobat, Foxit, the new Kindle app, Thorium, plus Kindle for Web as a fallback. Record the reader versions.

**Focus and popup (all readers)**
1. After pressing the hotkey and seeing the popup, the reader still has focus: the mouse wheel, arrow keys and Page Down still work in the reader.
2. The popup appears next to the cursor and on top.
   - It is not on the taskbar or in Alt+Tab.
   - Clicking it doesn't activate it.
   - Try it on a scaled display (125% or 150%) and, if available, on a second monitor.
3. The popup closes in the planned way (next hotkey, click elsewhere or timer). It doesn't cover the reader's own selection menu in a way that breaks it.
4. The hotkey doesn't trigger anything in the reader. A hotkey with modifiers doesn't turn the injected Ctrl+C into another shortcut (for example Ctrl+Alt+C).

**Word, sentence and title (all readers)**

5. For each method (UIA, Ctrl+C, OCR), record whether it gets:
   - one selected word;
   - a selected multi-word phrase;
   - the full sentence, including a sentence that spans two lines and one that crosses a page break.
6. The title: record the exact window-title string. Check it with two documents open (Acrobat tabs, Foxit tabs).
7. The clipboard: put known text on the clipboard first, run a capture, then check that the clipboard is unchanged. Check what Win+V history shows.
8. OCR quality: accuracy on the reader's normal font and size, in light and dark or sepia themes, and on a two-column PDF. Note how long it takes from hotkey to popup.

**Acrobat and Foxit**

9. Does UIA `ElementFromPoint` over the page return paragraph text (LegacyIAccessible Value)?
   - Does it work for a tagged PDF and for an untagged PDF?
   - Is *Enable assistive technology support* on?
10. **After a UIA query, does Acrobat show the "Reading an untagged document with assistive technology" dialog, or slow down (CPU)?** If it does, the helper must not use UIA in Acrobat.
11. A PDF downloaded from the internet (Protected View): does Ctrl+C work before "Enable All Features"?
12. A PDF that forbids copying: Ctrl+C fails cleanly, and the OCR fallback gives the word and the sentence.

**Kindle (new app)**

13. Screen capture: does a capture of the Kindle window show the text, or a black or empty area?
14. Inspect the window with Accessibility Insights or Inspect.exe. Does the book page expose text, a Text pattern or a selection? What is the window title, and does any element carry the book title?
15. Does Kindle's selection menu have Copy? Does Ctrl+C put text on the clipboard? Does it show a copy-limit message? Test this once, by hand, not from the helper.
16. "Point at a word and press the hotkey" with OCR: is the right word found? Is the right sentence found? Can a phrase selected in Kindle be detected by its highlight colour?
17. Kindle for Web in the browser: OCR works there too. What is the tab title?

**Thorium**

18. Does UIA `GetSelection` return the selected text inside the book view? Does expanding to the paragraph give the surrounding sentence? Is the first query noticeably slow?
19. Thorium stays in its normal paginated layout while the helper is in use.

**Decide per reader** (as ticket 08 asks): UIA, Ctrl+C plus OCR, or OCR only. Then decide whether the new Kindle app is supported directly, through OCR, or not at all.

---

## 9. Top risks

1. **The new Kindle app may block screen capture.** Without OCR, Kindle would have no capture path, unless the app exposes text through UIA.
2. **Acrobat may react badly to UIA queries.** Expected effects: a modal tagging dialog (steals focus) and/or a CPU slowdown [S23][S25]. Mitigation: don't use UIA in Acrobat, and use Ctrl+C plus OCR there.
3. **OCR sentence quality.** Line-wrapped and hyphenated sentences, columns and small fonts make sentence boundaries error-prone. The helper should send a little extra context (one or two lines) to the Meaning Engine rather than trust one exact sentence.
4. **Clipboard side effects.** With clipboard history on, looked-up words appear in Win+V history. With cloud clipboard on, they also sync to other devices [S3]. Some unusual clipboard formats may not restore perfectly.
5. **Kindle's copy limit.** If Ctrl+C is ever used in Kindle, it may spend the book's copy allowance [S35] (vendor blog).
6. **Changing apps.** The Kindle app is new and still changing: it was updated on 2 December 2026, and its screen-reader support was promised as "coming soon" [S32][S34]. Acrobat's accessibility behaviour has also changed across 2025-2026 updates [S23]. Capture must be re-tested after major updates.

---

## 10. Not verified (left for the hands-on test)

- **The new Kindle app:** its framework, UIA exposure, copy behaviour, screen-capture behaviour and window title.
- **Thorium:** whether Chromium's UIA reaches into its book `<webview>` (likely, but not shown).
- **Acrobat:** whether the "untagged document" dialog still exists in the current Acrobat and is triggered by a plain UIA client. The only source is from 2015.
- **Foxit:** whether it has an equivalent tagging prompt or accessibility preference.
- **Readest:** how its accessibility behaves on Windows.
- **Clipboard history:** whether it is on for this user. The registry value wasn't present (not determined).

---

## Sources

Microsoft (primary)
- [S1] TextUnit enumeration: https://learn.microsoft.com/en-us/windows/win32/api/uiautomationcore/ne-uiautomationcore-textunit
- [S2] RegisterHotKey: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey
- [S3] Clipboard formats (Cloud Clipboard and Clipboard History formats): https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats
- [S4] Extended window styles: https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles
- [S5] WM_MOUSEACTIVATE: https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-mouseactivate
- [S6] SetForegroundWindow (foreground rules, no-activate example): https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow
- [S7] IUIAutomationTextPattern::RangeFromPoint: https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nf-uiautomationclient-iuiautomationtextpattern-rangefrompoint
- [S8] IUIAutomationTextRange::ExpandToEnclosingUnit: https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nf-uiautomationclient-iuiautomationtextrange-expandtoenclosingunit
- [S9] OcrEngine class: https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine
- [S9b] OcrEngine.MaxImageDimension: https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine.maximagedimension
- [S10] UIA threading issues: https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-threading
- [S11] IUIAutomation2::TransactionTimeout: https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nf-uiautomationclient-iuiautomation2-put_transactiontimeout
- [S12] SendInput: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput
- [S13] GetClipboardSequenceNumber: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getclipboardsequencenumber
- [S14] SetWindowDisplayAffinity: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity
- [S15] Windows AI APIs overview (Copilot+ PC requirement for OCR via AI APIs): https://learn.microsoft.com/en-us/windows/ai/overview and https://learn.microsoft.com/windows/ai/windows-ai-comparison
- [S16] Setting the default DPI awareness for a process: https://learn.microsoft.com/en-us/windows/win32/hidpi/setting-the-default-dpi-awareness-for-a-process
- [S53] WPF Window.ShowActivated: https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.showactivated
- [S54] WinForms Form.ShowWithoutActivation: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.form.showwithoutactivation

Chromium, Electron, Tauri, Qt (primary)
- [S17] Chrome for Developers, "Native UI Automation for Windows in Chromium" (default from Chrome 138): https://developer.chrome.com/blog/windows-uia-support-update
- [S18] Chromium source, UIA text provider: https://github.com/chromium/chromium/blob/main/ui/accessibility/platform/ax_platform_node_textprovider_win.cc (GetSelection, RangeFromPoint, DocumentRange) and `ax_platform_node_textrangeprovider_win.cc` (text units)
- [S43] Electron accessibility tutorial (auto-enable with assistive tech): https://www.electronjs.org/docs/latest/tutorial/accessibility
- [S43b] Electron BrowserWindow, `page-title-updated` event: https://www.electronjs.org/docs/latest/api/browser-window
- [S55] Electron BrowserWindow (`showInactive`, `focusable`, `setAlwaysOnTop`): https://www.electronjs.org/docs/latest/api/browser-window
- [S44] Tauri webview versions ("Tauri uses WebView2 … based on Microsoft Edge"): https://v2.tauri.app/reference/webview-versions/
- [S48] Qt UIA text provider source: https://contribute.qt-project.org/doc/d5/dd8/qwindowsuiatextprovider_8cpp_source.html (Qt 5.11 changed the Windows back end from MSAA to UIA)

Adobe
- [S19] Adobe, "Protected View / Protected Mode" help page: https://helpx.adobe.com/acrobat/desktop/protect-documents/use-protected-view/protect-view-mode.html
- [S19b] (user report, 2018) JAWS and Protected View: https://community.adobe.com/t5/acrobat-discussions/jaws-screen-reader-and-protected-mode-view/m-p/10202900
- [S20] Acrobat SDK, "Reading PDF files through MSAA": https://developer.adobe.com/acrobat-pdfl-sdk/guides/accessibility/msaa-pdf
- [S21] NVDA source, Adobe Acrobat support: https://github.com/nvaccess/nvda/blob/master/source/NVDAObjects/IAccessible/adobeAcrobat.py
- [S23] (user report, Nov 2026) "Reader 26.2.22031.0 accessibility API process enumeration saturates UI thread; disabling assistive technology resolves it": https://community.adobe.com/questions-12/reader-26-2-22031-0-accessibility-api-process-enumeration-saturates-ui-thread-disabling-assistive-technology-resolves-it-1656620
- [S24] (unanswered question, 2023) Adobe roadmap for UI Automation: https://community.adobe.com/t5/acrobat-discussions/adobe-roadmap-for-microsoft-ui-automation-support/td-p/13561369
- [S25] WebAIM list post (2015, by Adobe's accessibility lead) on the "Reading an untagged document with assistive technology" dialog and *Confirm before tagging documents*: https://webaim.org/discussion/mail_message?id=27633
- [S26] Adobe, "Accessibility features in PDFs" (screen-reader access while preventing copying): https://helpx.adobe.com/acrobat/using/accessibility-features-pdfs.html
- [S27] W3C WCAG technique PDF18 (Title + DisplayDocTitle, Acrobat Initial View): https://www.w3.org/WAI/WCAG22/Techniques/pdf/PDF18.html
- [S28] (user reports) Acrobat title bar, file name vs title; 64-bit title suffix: https://community.adobe.com/t5/acrobat-reader-discussions/how-to-display-file-name-instead-of-title/m-p/11027793 and https://community.adobe.com/t5/enterprise-teams-discussions/acrobat-64-bit-title-change/td-p/13105848

Foxit
- [S22] Foxit blog, "Foxit's role in the future of accessible math" (PDDom interface, NVDA): https://www.foxit.com/blog/foxits-role-in-the-future-of-accessible-math/
- [S22b] Foxit PDF Editor help, screen reader and reading options: https://resource-cms.foxit.com/foxit-pdf-editor-for-windows/read-and-interact-with-pdf-with-screen-reader and https://resource-cms.foxit.com/foxit-pdf-editor-for-windows/change-reading-options-for-the-current-document
- [S29] (user report) Foxit shows title instead of file name, with Foxit KB link: https://community.adobe.com/t5/acrobat-reader-discussions/how-to-display-file-name-instead-of-title/m-p/12513174

Amazon Kindle
- [S30] The eBook Reader blog, new Kindle app for Windows (2026-06-04): https://blog.the-ebook-reader.com/2026/06/04/new-kindle-reading-app-for-windows-now-available-to-download/ and BGR on the discontinuation: https://bgr.com/2156691/kindle-for-pc-app-discontinued-replacement/
- [S31] Amazon help, Kindle for Windows Keyboard Shortcuts ("The Legacy Kindle app (previously called Kindle for PC) isn't supported as of June 30, 2026"): https://www.amazon.com/gp/help/customer/display.html?nodeId=GPC7U392HH93VPC8
- [S32] Microsoft Store listing, "Amazon Kindle: Reading App" (product 9P8JQ0JJSTLL; read through the Store's product API on 2026-12-03): https://apps.microsoft.com/detail/9p8jq0jjstll
- [S33] Amazon help, Kindle for Windows Accessibility Features: https://www.amazon.com/gp/help/customer/display.html?nodeId=THeuWI7Sk3JBsE0j4y
- [S34] Impress Watch (Forest), launch article listing "coming soon" features (2026-06-16): https://forest.watch.impress.co.jp/docs/news/2117504.html
- [S35] (vendor blog, sells OCR tools) Kindle desktop copy limits and screenshots: https://textmuncher.com/blog/kindle-desktop-app-copy-not-working
- [S35b] (vendor blog) Kindle Cloud Reader copy: https://textmuncher.com/blog/kindle-cloud-reader-copy-not-working
- [S36] Antigraph (open source), "content access approaches" (Cloud Reader renders from glyph data, not a text DOM): https://github.com/sebastian-software/antigraph/blob/main/docs/content-access-approaches.md
- [S36b] Kindle for Web landing page: https://read.amazon.com/landing
- [S37] Developer write-up, "Why no text-to-speech tool can read Kindle Cloud Reader": https://dev.to/vin_xu_e23f6af14388f72812/why-no-text-to-speech-tool-can-read-kindle-cloud-reader-and-how-i-fixed-it-with-ocr-5f81
- [S38] NVDA source, legacy Kindle for PC support (IAccessible2): https://github.com/nvaccess/nvda/blob/master/source/appModules/kindle.py
- [S39] Amazon help, Kindle for Windows Keyboard Shortcuts (Assistive Reader): same page as [S31]

EPUB readers
- [S40] Thorium source, `src/renderer/reader/components/Reader.tsx` (window title, LCP clipboard interception): https://github.com/edrlab/thorium-reader/blob/develop/src/renderer/reader/components/Reader.tsx
- [S41] Thorium releases (3.5.1, 2026-09-02) and `package.json` at v3.5.1 (Electron 41): https://github.com/edrlab/thorium-reader/releases and https://github.com/edrlab/thorium-reader/blob/v3.5.1/package.json
- [S42] Thorium docs, "Reading with a screen reader": https://thorium.edrlab.org/en/th3/500_accessibility/311_screenreaders
- [S42b] Thorium source, `src/main/redux/sagas/app.ts` (accessibility signal gated by the screen-reader setting): https://github.com/edrlab/thorium-reader/blob/develop/src/main/redux/sagas/app.ts
- [S45] Readest PR #5547, "name the open book in the window title" (merged 2026-08-07): https://github.com/readest/readest/pull/5547
- [S46] calibre source, `src/calibre/gui2/viewer/ui.py` (`update_window_title`), and release v9.19.0: https://github.com/kovidgoyal/calibre/blob/master/src/calibre/gui2/viewer/ui.py
- [S47] (user report plus the calibre author's reply, March 2025) calibre viewer and NVDA: https://www.mobileread.com/forums/showthread.php?p=4498438; calibre bug "Screen Reader Support" (Won't Fix): https://bugs.launchpad.net/calibre/+bug/1883775
- [S49] SumatraPDF commit 250f677d, "Enable canvas UI Automation for screen readers in release builds (fixes #321)" (2026-07-28; supported types PDF, XPS, DjVu): https://github.com/sumatrapdfreader/sumatrapdf/commit/250f677d
- [S49b] SumatraPDF source, `src/uia/DocumentProvider.cpp` and `src/uia/TextRange.cpp`: https://github.com/sumatrapdfreader/sumatrapdf/tree/master/src/uia
- [S50] SumatraPDF releases (3.6.1, 2026-04-06): https://github.com/sumatrapdfreader/sumatrapdf/releases
- [S51] SumatraPDF source, `src/SumatraPDF.cpp` (`SetFrameTitleForTab`): https://github.com/sumatrapdfreader/sumatrapdf/blob/master/src/SumatraPDF.cpp
- [S52] SumatraPDF source, `src/shared/EngineEbook.cpp` (EPUB engine): https://github.com/sumatrapdfreader/sumatrapdf/blob/master/src/shared/EngineEbook.cpp
