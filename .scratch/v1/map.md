# Realtime Dictionary v1: map

Label: wayfinder:map

## Destination

A clear way to the **part 1 spec** (web pages in Chrome and Edge, plus the Meaning Engine and the Notebook), ready for `/to-spec`. The choices that shape all three parts must already be made: what the popup shows, the quality bar for Persian, how lookups are saved, and whether capture actually works in the Windows readers (Acrobat, Foxit, the Kindle app, an EPUB reader) and on Android.

## Notes

- **The user is not a coder.** In every session: one simple action per reply, in plain words. Claude does the technical work itself and asks for a simple go-ahead.
- **Skills:** grilling tickets call `grilling` + `domain-modeling`; prototype tickets call `prototype`; research tickets call `research`. Anything about Claude models, prompts or cost also calls `claude-api`.
- **Settled while charting** (these shape the destination):
  - **Point, don't select.** The user points at a word (hovers the mouse on the PC; the closest equivalent on the phone) and the app itself finds the word, reads the text around it, detects the Expression (idiom, phrasal verb ...) and shows the popup. The user never has to select a sentence. **But pointing alone never opens the popup**: resting the pointer on text is part of reading, so a deliberate action starts each Lookup: **Ctrl+click** on the PC, with double-click and Dictionary Mode as opt-in extras (decided in "How a lookup starts on the PC"; the phone's comes later).
  - **Personal first, sale later.** v1 is for the user only: no accounts, no app stores, no other users. Selling the app is a separate, later effort, but v1 must not close that door:
    - the API key stays on a backend, never inside an app;
    - no tricks an app store forbids (for example Google Play's rules on accessibility services);
    - only data and libraries whose licences allow a paid app;
    - the cost of every Lookup is tracked;
    - Lookups are stored so they can later belong to a user account.

    Any choice that only works for personal use is flagged in its ticket.
  - Platform order: (1) web pages in Chrome and Edge, (2) PDF, EPUB and Kindle on Windows, (3) Android (Samsung Galaxy S23). No iPhone.
  - Windows readers to support: Adobe Acrobat (64-bit), Foxit PDF Reader, **the Kindle app** ("Amazon Kindle: Reading App" from the Microsoft Store, which replaced Kindle for PC in June 2026), and **Thorium Reader** for EPUB.
  - Phone readers: Kindle, Chrome, and **ReadEra** for PDF.
  - API budget: up to **$20 a month**.
  - **One shared Notebook** across PC and phone. Syncing is built in part 3, but the part 1 Notebook must be designed for it.
  - **No bilingual reviewer.** The user's own review is the Persian quality bar. The Persian rules learned so far are in `notes/hard-sentences.md`.
  - **Persian is the measure of quality.** Quality decisions rest on the user's ratings of Persian answers. English answers are not rated (decided in the Meaning quality test).
  - Right-to-left applies only to Persian text. English always stays left-to-right and left-aligned.
- **Background:** `BUILD-GUIDE.md`, `notes/my-readers.md`, `notes/hard-sentences.md`, `GLOSSARY.md`.
- **Research findings** live in `.scratch/v1/research/<name>.md` on `master`. Each research ticket's Answer summarises them and links the file. (This differs from wayfinder's default of throwaway branches: git worktrees failed here, and plain files are easier for the user to read.) **Prototypes** follow the same rule: `.scratch/v1/prototypes/` on `master`.

## Decisions so far

<!-- one line per closed ticket: [title](issues/NN-slug.md): gist -->

- [Prior art: what existing pop-up dictionaries teach us](issues/03-prior-art.md): select then press a shortcut (double-click optional); the card never takes focus; highlight the Expression; save every Lookup with its sentence, source and Explanation; full export.
- [Meaning Engine options: model, speed and cost](issues/04-meaning-engine-options.md): three setups to test (Opus 5.5 low, Sonnet 5.5 low, Haiku 5.5); all fit $20/month on paper, Opus only just; the model finds multi-word Expressions itself; no dictionary data needed on paper, but the user wants a setup with dictionary entries tested too (see the Meaning quality test).
- [Windows capture: Acrobat, Foxit, Kindle for PC and an EPUB reader](issues/01-windows-capture.md): Kindle for PC is gone (the new Kindle app replaced it); OCR is needed for the sentence in every reader; Ctrl+C + OCR for the PDFs, OCR only for Kindle; install Thorium for EPUB; the popup can't take focus, so Esc needs special handling.
- [Android capture: Kindle, a PDF app and Chrome](issues/02-android-capture.md): no reader sends the sentence or a title; select the whole sentence, then tap the word in our card; Kindle likely only via Share (which brings the title); Chrome via the menu; use ReadEra for PDFs; Active Source stands. **The user rejected selecting the whole sentence** ("point, don't select"), so pointing on Android went to a new research ticket.
- [Android: point at a word without selecting](issues/14-android-point-at-a-word.md): one accessibility service, two taps (floating button, then the word); accessibility text first, on-device OCR as backup; Chrome high confidence, Kindle and ReadEra medium; screen-capture permission is the safer route if sold on Google Play.
- [English–Persian dictionary data: sources and licences](issues/16-dictionary-data.md): no good Persian dictionary is both licensable and proven; test Wiktionary (open, English) and Lexicala Password (Farsi per sense, paid-app use needs consent) as an A/B in the Meaning quality test; entries help top models little and wrong ones mislead.
- [Popup design](issues/05-popup-design.md): a side panel at the right edge that never covers the text; the Expression is highlighted in the page and in the sentence repeated at the top; Examples open in the same panel; Esc or a click outside closes it and clears the highlight; Persian font Vazirmatn. On Windows the highlight likely needs a click-through overlay.
- [Collect 20 more real sentences](issues/06-collect-more-sentences.md): 22 sentences from the user's reading added, so the test set now has 54 reviewed sentences; two new Persian rules: name the attitude (a pinch of salt means "with some doubt") and keep the word's built-in condition (oblivious).
- [Install the Windows test readers](issues/07-install-test-readers.md): all four readers are ready (Thorium 3.5.1 and the Kindle app installed); one public-domain book as PDF and EPUB in `test-books/`, plus a Kindle book; Win+V clipboard history is on; the new Kindle app is built on WebView2, so UIA is worth testing there too.
- [Check the phone: selection menu, Share and pointing](issues/09-check-phone-selection-menu.md): One UI 9 / Android 17; Chrome gives its text to accessibility, while Kindle and ReadEra hide it but allow screenshots, and OCR found their text, so OCR is the route for both; Kindle's Share lists only Chrome, Gemini and Bluetooth (a weak backup) but carries title, author and a book link; ReadEra's "Look up by" list can include our app; Active Source stands on the phone.
- [Meaning quality test](issues/10-meaning-quality-test.md): **Sonnet 5.5, effort low** wins (Persian, rated blind: 42/54 native, 2 wrong; Opus 44/54 at twice the cost; Haiku 29/54); first words in ~0.7 s; ~$5 a month; the draft prompt is in the prototype folder; **no dictionary data in part 1** (the user dropped the dictionary A/B).
- [Explanation contract](issues/11-explanation-contract.md): a minimal first view (British IPA, the Expression and its kind, the sentence, the meaning, 1–3 Persian equivalents without register notes, the sentence in Persian). One Example plus Details (difference, warning, second reading) only on click, from a second call. One language setting, Persian. "Not this meaning?" gives the next Sense and marks the first rejected. About $3 a month. Must be re-tested ([ADR 0001](../../docs/adr/0001-minimal-explanation.md)).
- [Quality bar: quality, speed and cost](issues/12-quality-bar.md): **no more rating sessions and no automatic checks.** Claude suggests a check and the user decides; Opus compares new answers with the user's approved ones, and the user sees only the flagged few. On web pages, first words in at most ~1.5 s and the first view in ~3 s. A notice at $10 a month, a stop at $20. A «جواب خوب نبود» Flag in the Notebook. Sonnet stays; Opus only if bad answers pass 1 in 30.
- [Notebook model](issues/13-notebook-model.md): an archive for reviewing hard Expressions, **not a way back to the text**; one web page or one book = one Reading Source; untitled Lookups go to **General**, which replaces the Active Source ([ADR 0002](../../docs/adr/0002-untitled-lookups-go-to-general.md)); the same sentence again is a free repeat; newest-first list, by source, A–Z, search, filters; one Known («بلدم») mark; Anki file plus full backup; delete one, many or a whole source; opens from the tray's main window; records are ready for sync and accounts.
- [Part 1 architecture: where the Meaning Engine and the Notebook run](issues/18-part-1-architecture.md): research recommends that **the tray app is the part 1 backend** (engine, key encrypted on the PC, Notebook in one SQLite file, cost counter, settings); the extension streams from it at a local address (`127.0.0.1`); the Notebook is the cache; sync later only adds columns; the key on the PC is personal use only (flagged). The user's go-ahead is in [Part 1 setup: the tray app as the backend](issues/19-part-1-setup-decisions.md).
- [How a lookup starts on the PC](issues/15-how-a-lookup-starts.md): **Ctrl+click** a word, always on; on a link it looks the word up and the link doesn't open. Two opt-in extras in the settings, off by default: double-click, and **Dictionary Mode** (switched with Ctrl twice; resting ~0.7 s on a word starts a paid Lookup). Plain click, point-and-key and the middle or side mouse button were tried and dropped.
- [Windows capture test](issues/08-windows-capture-test.md): Ctrl+click works in Acrobat, Foxit, the Kindle app and Thorium through **OCR alone**: right word, whole sentence, focus kept, highlight in place, ~0.3 s to the panel. UI Automation only for Kindle's book title; no Ctrl+C, so nothing in Win+V. Kindle is supported directly. Esc, a click outside or ✕ closes the panel; scrolling clears the highlight. The panel moves aside (or becomes a card by the sentence) so it never covers the paragraph, and **the user can drag it**: later panels open where it was left. Double-click grabs the page at the first click; Dictionary Mode's 0.7 s rest is right. No firewall prompt on `127.0.0.1`.
- [Re-test the minimal Explanation](issues/17-retest-minimal-explanation.md): **the minimal shape keeps the Persian quality** (0 wrong meanings; the "worse" flags match a re-run of the approved prompt) and becomes the baseline with a new prompt; literal traps right; speed met (first view ~2.8 s); about **$5.40 a month**, not ~$3. Later checks show the user only wrong meanings, and never reopen the model: Sonnet stays.
- [Part 1 setup: the tray app as the backend](issues/19-part-1-setup-decisions.md): **the tray app is the part 1 backend**, with the API key encrypted on the PC (personal use only, flagged; [ADR 0003](../../docs/adr/0003-tray-app-is-the-part-1-backend.md)); a separate Anthropic workspace with a $20 monthly limit and an email at $10 as a safety net; if the tray app isn't running, one line in the panel, and the extension doesn't start it; installing .NET moves to `STEP-BY-STEP.md` step D3.
- [Main window and settings](issues/20-main-window-and-settings.md): a **click** on the tray icon opens a small window by the clock (Notebook button, the month's cost, three switches); a **right-click** opens a menu (main window, Dictionary Mode, double-click, pause, exit); the **main window** opens from that menu or by starting the app, can be dragged, and closes only with its ✕. The Notebook is a section inside it. One language setting also sets the app's own language. $10: a Windows notification once plus a box in the windows, nothing in the panel; $20: a notification too. A site is turned off from the panel and back on from the main window.

- [Lookups on text that isn't an English word](issues/21-not-an-english-word.md): **only a real Explanation is saved.** Empty space, numbers, addresses, symbols and other scripts: nothing happens, free. A foreign word inside an English sentence is explained and saved like any Expression. A text that isn't English: one line in the panel, not saved. A plain name: a short panel (pronunciation, what it names, Persian spelling), **not saved**. A selection is ignored. Headings, captions and buttons work like sentences; boxes the reader types in don't. A very long sentence: the model reads it all, the panel shows and translates only about 40 words around the Expression.

## Not yet specified

- Nothing. Every ticket is closed and no fog is left: **the way to the part 1 spec is clear.** The next step is `/to-spec` (step D1 of `STEP-BY-STEP.md`).

## Out of scope

- Languages other than English. Only English words, explained in English or Persian.
- iPhone / iOS.
- Mac and Linux.
- Selling the app: user accounts, payments, app-store listings, other users. A later, separate effort; v1 only keeps the door open (see Notes).
- Built-in flashcards (export to Anki instead), pronunciation audio, sharing the Notebook with others.
- The phone's form of the side panel and how the Expression is highlighted there: a part 3 detail. "Notebook model" showed it changes nothing the Meaning Engine or the Notebook store (both keep the labelled lines and the HIGHLIGHT words, whatever the panel looks like).
- Detailed plans for part 2 (Windows) and part 3 (Android), including where the backend is hosted online. These are written later, at steps E1 and F3 of `STEP-BY-STEP.md`.
