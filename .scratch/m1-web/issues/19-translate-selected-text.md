# 19: Translate selected text

**What to build:** the reader selects any stretch of text on a web page (part of a sentence, a sentence, a paragraph, several paragraphs), holds Ctrl and clicks on the selection, and the panel streams its Persian Translation. This is a second thing the app does beside the Lookup: a Lookup explains one Expression in its sentence; a Translation renders a whole stretch of text. Spec: [Milestone 1](../spec.md), "Translation" in the user stories, and the Translate operation in "The local API".

**Why it is here:** the user asked for it on 2026-12-05, reversing the earlier choice to leave selections alone. The user wants it everywhere the app works; this ticket is the web page part. Word, the PDF readers and the Kindle app get it in Milestone 2 (see Comments).

**Blocked by:** 03 The full panel, 05 Clicks on unusual places.

**Status:** resolved

**From 13:** the Explanation Language can be English now. A Translation is into Persian, but with English chosen the panel's own words are English: the Translation's lines in the panel need words in both languages, in `PANEL_WORDS` (`content/panel.js`). The reply's `start` says the language of the answer, and the panel speaks it.

**From 14:** "nothing happens on a site turned off, or while paused" is checked in two places. The page checks with `nothingStarts()` in `content/main.js`. The app checks again, for a page whose copy is old, with `ExtensionSettings.WhyNothingStarts(address)` in `TrayServer.cs`; Translate should call it with the page's address and answer with `NoticeReply`, as Explain does. The page closes its panel on the `paused` and `site-off` notices. A Lookup's panel ends with «در این سایت خاموش شود»; whether a Translation's panel has it too is this ticket's choice.

**From 15:** `ExtensionSettings` is now `ReaderSettings` (`ReaderSettings.cs`), with `WhyNothingStarts` on it. The panel finds its own place from where the reader clicked: `openPanel` takes `whereClicked`, a function that measures where that is now (a `ClickedPlace` in `content/panel-position.js`: the column, the sentence and the word, as boxes in the window). It is called again on scroll and resize, so a card follows its sentence until dragged. For a Translation, the selection's box measured again each time can stand for the sentence and the word, and the blocks it covers for the column, so the panel keeps clear of the text being translated.

**From 16:** the $20 stop is in `ModelAccess` (`ModelAccess.cs`). `LookupRunner.RelayAsync` asks `access.WhyNoCall()` before every model call and answers with the stop's notice (`month-limit`) without calling; after a call it tells `access.CallEnded(problem)`, which keeps Anthropic's own limit (`spend-limit`) and no internet (`offline`) and tells the windows and the tray icon. A Translation does the same, so the stop, the $10 notification and no internet apply to it too. The engine turns Anthropic's errors into those kinds (`Engine.IsSpendLimit`, `Engine.IsUnreachable`). The panel's lines for the three are in `PANEL_WORDS.notices`, in both languages; the one for `offline` can be clicked to try again.

**From 17:** the browser tests run in Edge too, with `RTD_TEST_BROWSER=msedge`; the extension tells the tray app which browser it is in (`BROWSER_NAME` in the tests). The reader uses the installed copy now, so a new build reaches them only when they run `install.cmd` again; a real build can be tried first as a trial copy (`tray/install.ps1 -TrialDataFolder <a temporary folder>`). A trial copy is out of the extension's reach (it listens on other ports), so a Translation in the browser is tried against the fake tray app or the reader's own copy, not a trial copy.

**From 18:** the model the reader chose is `choices.Model`, an `AnsweringModel`: one of Claude's (`ModelSetup`) or one added from another company (`OtherModel`), and `Engine.AskAsync` sends each to its own connection, so a Translation goes through the chosen model whichever it is. Both connections send the Explain's instructions today (`MeaningEngineSetup.Instructions`); a Translation's own instructions need a way into both. Every call is in the ledger with its company (`ModelCall.Company`), and `access.CallEnded(company, problem)` now takes the company, since Anthropic's spend limit holds only for Claude's models. In the tray tests another company's model is `tray.Others` (`Support/FakeOtherCompanies.cs`), beside the fake Claude.

- [x] With text selected, Ctrl+click on the selection opens the panel and streams the Translation of exactly the selected text; the selection stays selected.
- [x] Ctrl+click on a word outside the selection is a Lookup as before, and the selection is left alone.
- [x] A selection that is a single word is a Lookup of that word, not a Translation.
- [x] The panel shows the Translation as it arrives, right to left, in the panel's font and text size, with no pronunciation, kind or equivalents. It closes the same ways as for a Lookup. A new Lookup or Translation replaces it.
- [x] A Translation is not saved in the Notebook, and the panel does not say "Saved to Notebook". Its cost is added to the month's total like any other model call, and the $10 notice and the $20 stop apply to it.
- [x] A selection of more than about 1,500 words gets one line in the panel saying it is too long to translate at once, and no model call is made.
- [x] Nothing happens for a selection in a text field or an editable area, on a site turned off, or while paused.
- [x] The tray app has a Translate operation that streams: in, the selected text and the page's title, address and website; out, a start event, the Translation in pieces, and an end event or a notice. It uses the model the reader chose for Lookups, with its own short instructions: natural Persian, the whole text, nothing added and nothing left out, nothing but the Translation.
- [x] Both test seams cover it: the tray app's server with the fake Claude (the request sent, the streamed pieces, the size limit, the cost counted), and the extension in a real browser with the fake tray app (what is sent for a selection, what the panel shows, a click outside the selection, a one-word selection).

## Hand checklist

The agent looked at the panel in Chromium with the extension loaded, against the fake tray app (screenshots of each):

- [x] **A Translation in Persian:** «در حال ترجمه…» at the right until the first words, then the Persian, right to left in the panel's font, its two paragraphs apart; the selection stays as it was; the panel by the right edge of the window.
- [x] **English chosen:** "Translating…" and "Turn off on this site"; the Translation still Persian, right to left.
- [x] **Too long, and failed:** each one line in place of the Translation; only the failed one can be clicked.
- [x] **Across the whole window, at the large text size:** a card below all of the selected text, its text at the large size.

The reader checked this one, since it costs money (2026-12-07, in Chrome, with the installed copy):

- [x] **A real Translation through the real model:** a paragraph selected on a real page, Ctrl+click on it, and the Persian came as it should.

The first try was a Lookup: Chrome had kept running in the background with the old extension after its windows were closed. Reloading the extension on the browser's extensions page, then the page, brought the new code.

## Comments

**2026-12-05, decisions with the user.**

- The user wants Translation of selected text "in all cases": web pages, Word, PDFs, and the Kindle app where it can be done.
- **Cost is not a concern:** each user pays for their own use. No extra confirmation before a long Translation.
- **No quality test for Translation:** the user does not want a re-test like the one for Explanations. The instructions are written once and tried by hand.

**Choices made by Claude while writing this ticket** (each is easy to change):

- The trigger is Ctrl+click on the selection, so the reader has one gesture to remember. A right-click menu entry can be added later.
- The Translation is always into Persian, also when the Explanation Language is English.
- Translations are not saved: the Notebook is for Expressions to learn.
- The limit of about 1,500 words keeps one Translation to a few pages.

**For Milestone 2** (recorded in `STEP-BY-STEP.md`, step E1):

- **Word and the other Office programs** (PowerPoint, Excel, Outlook) join the list of supported Windows programs, for Lookups and for Translation. The capture method from the [Windows capture test](../../v1/issues/08-windows-capture-test.md) (read the window under the pointer by OCR; swallow the Ctrl+click) is not tied to one program, but none of the Office programs was in that test. They need the same hands-on test. Word may also give its text and its selection exactly, without OCR; try that first.
- **Translation uses the reader's own selection in every program** (the user's decision, 2026-12-05, replacing Claude's first proposal of a box drawn with Ctrl held): the reader selects text the usual way, in Word, in a PDF reader, in the Kindle app, and sends it. "If I can copy the text, I can send it to the app." Where a program does not hand over its selection directly, the app takes it the way a copy does (a simulated Ctrl+C, then the clipboard is put back as it was). This reverses "no Ctrl+C anywhere" from the [Windows capture test](../../v1/issues/08-windows-capture-test.md) for Translation only; Lookups stay on OCR. Known costs, accepted: each Translation leaves an entry in the Win+V history when that is on; the Kindle app counts copies against a book's copy limit and may add a citation line, which the app removes.
- **A box drawn over the text, read by OCR, is only the fallback** for text that cannot be copied: a copy-protected or scanned PDF, a picture, a Kindle book whose copy limit is used up.
- Still open for step E1: how the app tells "translate my selection" from "look up the word under the pointer" in these programs, where it cannot see the selection before asking for it.

**2026-12-07, built.**

- **Tests:**
  - **Tray app:** 533 passed (the paid test skipped). New: `TranslationTests.cs` (20, one a theory of 7) and `TranslationReaderTests.cs` (3). One test failed once in a full run made while the browser tests ran beside it on this PC; the next full run, alone, passed them all.
  - **Browser:** 228 passed in Chromium, and 228 in Edge. New: `translate-selection.spec.js` (26). `npm run typecheck` passes.
- **The Notebook file's tables did not change.** A Translation is never saved; its call goes in the `model_call` table as before, as operation `translate`.

### How it works

**In the page** (`content/main.js`, `content/find-word.js`): a Ctrl+click the dictionary answers (the reader's own, Ctrl with the left button alone, not on the panel or where the reader types, not paused, the site not off) on a selected character starts a Translation when the selection is more than one word. `selectionAt` finds the character under the point (the caret there, then whether the selection holds it), not the selection's box, which also holds the empty space beside short lines. The text sent is `getSelection().toString()`, as the browser gives it: blocks on lines of their own. The press that starts the click keeps the selection: the mousedown handler stops the browser's own action for it, as it already did for a press on a word.

**What is sent** (`tray-client.js`, `background.js`): through a `translate` port to the background script, then `POST /translate` with the text, the page's title, address and website, and the browser. The background script passes only those fields on.

**The panel** (`content/panel.js`): `openPanel({ translation: true, … })` draws the same panel in a Translation mode: «در حال ترجمه…» until the first words, then one field, right to left in the panel's Persian font at the reader's text size, its paragraphs kept. No pronunciation, kind, equivalents, More, «این معنی نیست؟» or saved line; «در این سایت خاموش شود» once it has ended. With English chosen, the panel's own words are English; the Translation stays Persian, right to left. A failed Translation has its own line, which asks again for the same text when clicked; the other notices are the Lookup's lines, with `too-long` new among them. It closes, and is replaced, as a Lookup's panel is.

**Where it opens** (`content/panel-position.js`, `selectedPlace`): as for a Lookup, with all of the selection standing for the sentence, the clicked character for the word, and the blocks the selection begins and ends in, with all of it, for the column. So a card keeps clear of all of the text being translated, also on scroll and resize.

**In the tray app:**

- `POST /translate` (`TrayServer.cs`): 400 for a request that isn't valid; paused, or the site off, gets its notice (`ReaderSettings.WhyNothingStarts`), as Explain does.
- `TranslateRequest.cs`: valid with text that isn't blank, Chrome or Edge, and a web address. More than 1,500 words, or more than 15,000 characters for a text with few spaces, is too long: one `too-long` notice, and no call.
- `LookupRunner.TranslateAsync` relays the call as a Lookup's, so the $20 stop, the $10 reminder, Anthropic's spend limit and no internet apply. The end is `saved: false`, with no Lookup id; the call is in the ledger as `translate`.
- `Engine.TranslateAsync` asks the model the reader chose, Claude's or another company's, with `Asked.Translation`: its own instructions (`Prompts/translate-prompt-v1.txt`), no Explanation Language, no cache mark, at most 16,000 tokens from Claude, a 5-minute limit. The reader's turn is the page's title in `<page_title>` and the text in `<text>`.
- `TranslationReader.cs`: the model writes the Persian alone; each piece goes out as the next piece of one line labelled `IN PERSIAN`, its line ends kept.

### Decisions made while building

- **A Translation the reader closes runs to its end.** The tray side's first build stopped the call when the panel closed, since nothing would be kept. But a call stopped half way is still billed for what it wrote, and the ledger then had only part of it: the month's total came out too low, and the $20 stop could be passed. Now a Translation runs to its end as a Lookup does, and its whole cost is in the ledger. The page stops waiting for it at once.
- **An answer cut off by the most the model may write is too long.** Claude's `max_tokens`, or another company's `length`, ends the Translation with the `too-long` line in place of what had come, so the panel never shows part of a text as all of it. Its cost is counted.
- **A selection that reaches where the reader types is never translated.** Chrome and Edge show and copy only the part of such a selection on one side of the edge of the text box or editable area, though the selection itself runs on. A Ctrl+click on a word past that edge is on nothing the reader sees selected: it is a Lookup, and the selection stays. A click inside the area is the browser's, as always.
- **A selection of one word is a Lookup** of that word in its sentence. A test from ticket 05, "stays selected when a word inside it is looked up", now reads "of one word stays selected when that word is looked up": a Ctrl+click inside a selection of more words is a Translation now.
- **«در این سایت خاموش شود» stays** at the end of a Translation's panel: the same panel, the same way out.
- **The notices are the Lookup's lines,** except the failed one, which says "translate".
- **The waiting line stands at the right** in a Persian Translation's panel, above the Persian.
- **English inside the Persian stops at a line end** (`LATIN_RUN` in `content/panel.js`): English words in two paragraphs are never joined into one left-to-right run.

### Review

Two reviews ran: one against the project's standards, one against this ticket.

- **Fixed after the reviews:**
  - A Translation cut off by the most the model may write was shown as if it were whole (both reviews). It ends with the line for a text too long now.
  - A Translation closed half way left only part of its cost in the ledger. It runs to its end now.
  - A selection that began or ended in an editable area had no rule of its own, and a Ctrl+click past it fell through to a Lookup by chance (the spec review). It is never translated now, and a Ctrl+click on a word past the area's edge is a Lookup that keeps the selection, as the reader sees it (see above). The first fix let the browser have the click, but the browser then drops the selection and the click still became a Lookup; the new test showed it.
  - Names that said "Lookup" for what serves a Translation too: `isForLookup` is `isDictionaryClick`, `endLookup` is `closePanel`, the class `.looking-up` is `.waiting-line`; `openPanel`'s parameter and `SelectedText`'s fields say what they hold.
  - The page's language after an answer was set in two places alike; it is one function now (`speakAsAnswered`).
  - The specs' copies of `select`, `selectedIn` and `boxOf` are in `tests/support/browser.js` now.
  - Tests added: a Translation that stops with the line for a text too long after some of it came; a selection that begins in an editable area.
- **Left as they are:**
  - `askToTranslate` and `askToExplain` have the same shape, but each handles its own events; one function for both would need to ask which it is at every step.
  - The fake tray app's `/translate` route follows `/explain`'s.
  - `ExplainEvent` carries the Translation's events too: a new name would touch every operation, and change nothing they do.
  - `ExplainRequest` and `TranslateRequest` share the page's fields, but each is checked in its own way.
  - `TranslateRequest.Site` is kept, though the app could read the site from the address: the spec lists the website as an input.
  - The engine's `Asked` (how a call is asked of the model) sits beside the runner's `AskedByLink` (which reply a Lookup's link waits for).
  - A few tray test helpers are shared between test files as `internal` (`Eventually`, `Mini`, `AddMiniAsync`), and two constants are copied between browser specs.
  - The $20 stop's line says Lookups are stopped; in a Translation's panel it is still plain what happened.
  - With Dictionary Mode on, a rest on a word starts a Lookup that replaces an open Translation, as it replaces a Lookup; the Translation's cost is counted all the same.

### Left on purpose

- **A real Translation through the real model** costs money, so it is in the hand checklist for the reader.
- **Translation in Word, the PDF readers and the Kindle app** is Milestone 2 (see the decisions above).
- **No right-click menu entry:** Ctrl+click is the one gesture.
- **No quality test of Translations,** as the user decided.

### New wording

In the panel, each in Persian and English (`PANEL_WORDS` in `content/panel.js`):

- «در حال ترجمه…» / "Translating…"
- «نشد این را ترجمه کنم. برای امتحان دوباره کلیک کنید.» / "Couldn't translate this, click to try again."
- «این متن برای یک‌بار ترجمه بلند است. بخش کوتاه‌تری را انتخاب کنید.» / "This text is too long to translate at once. Select a shorter part."

**2026-12-07, Milestone 2 decisions** (step E1, in [`.scratch/m2-windows/decisions.md`](../../m2-windows/decisions.md)):

- The open question above is settled: in the Windows reading apps, Translation is Ctrl+click on the selection, as on web pages. How the app tells it from a Lookup is technical (Word's own selection through UI Automation; elsewhere a selection colour under the click, then a copy).
- The box is drawn with Ctrl held and the mouse dragged. When a copy brings no text, the panel says so in one line and tells the reader to draw the box.
- **This replaces "the Office programs join":** the dictionary works only in reading apps. Word is one of the five tried by hand. PowerPoint, Excel and Outlook are not on the ready list, and the reader can add them by hand.
