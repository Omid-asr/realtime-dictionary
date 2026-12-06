# 19: Translate selected text

**What to build:** the reader selects any stretch of text on a web page (part of a sentence, a sentence, a paragraph, several paragraphs), holds Ctrl and clicks on the selection, and the panel streams its Persian Translation. This is a second thing the app does beside the Lookup: a Lookup explains one Expression in its sentence; a Translation renders a whole stretch of text. Spec: [Milestone 1](../spec.md), "Translation" in the user stories, and the Translate operation in "The local API".

**Why it is here:** the user asked for it on 2026-12-05, reversing the earlier choice to leave selections alone. The user wants it everywhere the app works; this ticket is the web page part. Word, the PDF readers and the Kindle app get it in Milestone 2 (see Comments).

**Blocked by:** 03 The full panel, 05 Clicks on unusual places.

**Status:** ready-for-agent

**From 13:** the Explanation Language can be English now. A Translation is into Persian, but with English chosen the panel's own words are English: the Translation's lines in the panel need words in both languages, in `PANEL_WORDS` (`content/panel.js`). The reply's `start` says the language of the answer, and the panel speaks it.

**From 14:** "nothing happens on a site turned off, or while paused" is checked in two places. The page checks with `nothingStarts()` in `content/main.js`. The app checks again, for a page whose copy is old, with `ExtensionSettings.WhyNothingStarts(address)` in `TrayServer.cs`; Translate should call it with the page's address and answer with `NoticeReply`, as Explain does. The page closes its panel on the `paused` and `site-off` notices. A Lookup's panel ends with «در این سایت خاموش شود»; whether a Translation's panel has it too is this ticket's choice.

**From 15:** `ExtensionSettings` is now `ReaderSettings` (`ReaderSettings.cs`), with `WhyNothingStarts` on it. The panel finds its own place from where the reader clicked: `openPanel` takes `whereClicked`, a function that measures where that is now (a `ClickedPlace` in `content/panel-position.js`: the column, the sentence and the word, as boxes in the window). It is called again on scroll and resize, so a card follows its sentence until dragged. For a Translation, the selection's box measured again each time can stand for the sentence and the word, and the blocks it covers for the column, so the panel keeps clear of the text being translated.

**From 16:** the $20 stop is in `ModelAccess` (`ModelAccess.cs`). `LookupRunner.RelayAsync` asks `access.WhyNoCall()` before every model call and answers with the stop's notice (`month-limit`) without calling; after a call it tells `access.CallEnded(problem)`, which keeps Anthropic's own limit (`spend-limit`) and no internet (`offline`) and tells the windows and the tray icon. A Translation does the same, so the stop, the $10 notification and no internet apply to it too. The engine turns Anthropic's errors into those kinds (`Engine.IsSpendLimit`, `Engine.IsUnreachable`). The panel's lines for the three are in `PANEL_WORDS.notices`, in both languages; the one for `offline` can be clicked to try again.

**From 17:** the browser tests run in Edge too, with `RTD_TEST_BROWSER=msedge`; the extension tells the tray app which browser it is in (`BROWSER_NAME` in the tests). The reader uses the installed copy now, so a new build reaches them only when they run `install.cmd` again; a real build can be tried first as a trial copy (`tray/install.ps1 -TrialDataFolder <a temporary folder>`). A trial copy is out of the extension's reach (it listens on other ports), so a Translation in the browser is tried against the fake tray app or the reader's own copy, not a trial copy.

**From 18:** the model the reader chose is `choices.Model`, an `AnsweringModel`: one of Claude's (`ModelSetup`) or one added from another company (`OtherModel`), and `Engine.AskAsync` sends each to its own connection, so a Translation goes through the chosen model whichever it is. Both connections send the Explain's instructions today (`MeaningEngineSetup.Instructions`); a Translation's own instructions need a way into both. Every call is in the ledger with its company (`ModelCall.Company`), and `access.CallEnded(company, problem)` now takes the company, since Anthropic's spend limit holds only for Claude's models. In the tray tests another company's model is `tray.Others` (`Support/FakeOtherCompanies.cs`), beside the fake Claude.

- [ ] With text selected, Ctrl+click on the selection opens the panel and streams the Translation of exactly the selected text; the selection stays selected.
- [ ] Ctrl+click on a word outside the selection is a Lookup as before, and the selection is left alone.
- [ ] A selection that is a single word is a Lookup of that word, not a Translation.
- [ ] The panel shows the Translation as it arrives, right to left, in the panel's font and text size, with no pronunciation, kind or equivalents. It closes the same ways as for a Lookup. A new Lookup or Translation replaces it.
- [ ] A Translation is not saved in the Notebook, and the panel does not say "Saved to Notebook". Its cost is added to the month's total like any other model call, and the $10 notice and the $20 stop apply to it.
- [ ] A selection of more than about 1,500 words gets one line in the panel saying it is too long to translate at once, and no model call is made.
- [ ] Nothing happens for a selection in a text field or an editable area, on a site turned off, or while paused.
- [ ] The tray app has a Translate operation that streams: in, the selected text and the page's title, address and website; out, a start event, the Translation in pieces, and an end event or a notice. It uses the model the reader chose for Lookups, with its own short instructions: natural Persian, the whole text, nothing added and nothing left out, nothing but the Translation.
- [ ] Both test seams cover it: the tray app's server with the fake Claude (the request sent, the streamed pieces, the size limit, the cost counted), and the extension in a real browser with the fake tray app (what is sent for a selection, what the panel shows, a click outside the selection, a one-word selection).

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
