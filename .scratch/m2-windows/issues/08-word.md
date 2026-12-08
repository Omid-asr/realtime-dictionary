# 08: Word

**What to build:** Lookups in Word take the word and the sentence from Word's own text, so they are exact, with no misread letters. A Ctrl+click on a word in a link looks the word up and the link does not open; the reader opens links with a right-click. Where Word gives no text at the point, the app reads the screen as in any other reading app. Word was not in the capture test, so this ticket also finds out what Word gives. Spec: [Milestone 2](../spec.md), "Word", and stories 17, 25 and 64; the decisions, section 3.

**Blocked by:** 01 First Lookup in a PDF reader; 03 The highlight over the reading app.

**Status:** ready-for-agent

- [x] **Word's text through UI Automation's text pattern:** the range at the point, expanded to the word, and to the paragraph, split into sentences with the extension's rules. The Lookup's sentence is Word's text, not OCR's.
- [x] **Links:** Ctrl+click on a word in a link looks the word up and the link does not open. Word's own Ctrl+click (selecting a sentence) is swallowed too.
- [x] **OCR where Word gives no text** at the point (a picture, a text box Word doesn't expose), as in any reading app.
- [x] **The highlight** in Word is drawn over the boxes of Word's text ranges for the HIGHLIGHT words.
- [ ] Asking Word for its text never takes the focus, shows no dialog and doesn't slow Word down; written into this ticket from the real Word.
- [ ] **Word's selection** can be read through UI Automation (its text, and whether a point is inside it), ready for ticket 09.
- [x] **Seam 1:** tests with the fake desktop's UI Automation for Word: the word and the sentence from Word's text, a link, a point with no text falling back to OCR, the highlight's boxes from text ranges. (The selection read moved to ticket 09's tests, its first user; see the Comments.)

## Hand checklist

For the agent, on the real Word with a document that has links, a picture and a footnote:

- [ ] Lookups in an ordinary paragraph, in a heading, in a table cell and in a link (which doesn't open).
- [ ] A right-click on the link still offers to open it.
- [ ] A Lookup on a word in a picture falls back to OCR.
- [ ] Word's selection read on the real Word (`DocumentTexts.SelectionAt`): its text, and a point inside it and outside it.
- [ ] Asking for the text never takes the focus or shows a dialog, and the times, from the reading log.
- [ ] What Word's UI Automation gave, and anything surprising, written into this ticket.

## Comments

**2026-12-08, first session, stopped part-way (the reader shut the PC down). Not committed; the work in progress is in the working tree.**

What Word's UI Automation gives, probed on the real Word (Microsoft 365) with a test document built from the test book ("The Adventure of the Noble Bachelor": a heading, a paragraph with a footnote, one with a link, a picture with text in it, a 2×2 table, quotes). The scripts are in `hand-check/word/`: `make-word-test.js` builds the document in a hidden Word of its own (`cscript //nologo make-word-test.js <out.docx> <picture.png>`; the picture is any PNG with a line of text, made with System.Drawing). PowerShell's own COM for Word fails here (TYPE_E_CANTLOADLIBRARY), so the builder is JScript. Open the document with `WINWORD.EXE /n /q <file>` (a Word of its own, apart from the reader's), and close it with `CloseMainWindow`. `probe-word*.ps1 -Handle <Word's window>` only read.
- The text pattern is on the `_WwG` child window's element (ControlType Document). Its document range is the main story only: paragraphs end with `\r`, a table cell's text with `\a` (and `\a\a` ends a row). Header, footer and the footnote area are elements of their own, with their own text patterns.
- A link's text is plain text in the paragraph ("Baker Street"), no field code.
- A footnote reference and an inline picture each take one character position for `Move`/`MoveEndpointByUnit`, but `GetText` gives nothing for them. So text offsets and character moves differ after them: a range for a stretch of text must be grown until its text is long enough.
- `RangeFromPoint` gives a degenerate range (a caret between two characters, the nearer edge). On the picture: the picture's own character, text "", box = the picture. Beside a line's end or in a margin: the nearest character, whose box doesn't hold the point. So: the character under the point is the one after or before the caret whose box holds the point and whose text isn't empty; none means no text there, and OCR.
- Word's word unit is not the extension's ("St" and ". " apart, trailing spaces in): the app uses its own word and sentence rules on the paragraph's text.
- Boxes are the screen's own pixels, one per line, line-tall (44 px for 11 pt at 150%); text out of view has none. They work with Word behind other windows.
- Time: about 5 ms for the range at a point, the character, the word and the paragraph (19 ms the first time).
- The probes never brought Word to the front (the reader's window stayed in front).

The plan being built (seam 1 first, then the real Word):
- `IDesktop.DocumentTextAt(window, point)` → `TextAtPoint(Paragraph, At, IParagraphPlaces)`, and `IDesktop.DocumentSelectionAt(window, point)` → `DocumentSelection(Text, HoldsPoint)` (done in `Desktop.cs`).
- Real: `ReadingSide/UiAutomation.cs` (the COM interfaces, shared with `DocumentNames`, done) and a `DocumentTexts` to write: the deepest child window at the point (`ChildWindowFromPointEx`), its element only if ControlType Document, `RangeFromPoint`, the character after or before the caret as above, the paragraph, `At` = the length of the paragraph's text before it; places by growing ranges until their text is long enough; the selection by `GetSelection` and `CompareEndpoints` with the character under the point. `WindowsDesktop` must still implement the two methods (the build fails until then).
- Fake: `Support/FakeDocument.cs` (done): paragraphs laid out in fixed-width characters, a picture, links that open and a sentence selected when Word gets a Ctrl+click, the selection. `FakeWindow.Document` and the two methods are in `FakeDesktop` (done).
- Reading side, to do: a pure `WordText.Find(paragraph, at)` (tokens between spaces and control characters, `PrintedText`'s word and sentence-end rules, made `internal` to share; the sentence's words joined by single spaces, with a map back to the paragraph); `Spot` gets the text, asked at the press beside the picture, for Word only (`WINWORD.EXE`), waited for about 1 s; text with a word: the Lookup from it (column, sentence and word boxes from Word's places); text with no word (a space, a full stop): nothing; no text: the picture and OCR as now. The highlight: `SentenceAsRead` takes an `ISentencePlaces` (OCR's boxes with their margin, or Word's places with none), asked outside the highlight's lock, and "light-up" handed to the worker (the highlight tests then await `WorkDoneAsync`). A public helper for ticket 09: the selection's text when the point is in a selection of more than one word.
- Tests (seam 1, `ReadingAppWordTests`): the word and sentence from Word's text (with "St." inside); a link's word (swallowed, no link opened, no sentence selected); a picture in Word falling back to OCR (a Word window whose picture is `foxit-page-6.png`); the highlight's boxes from the places; the title from "… - Word"; the selection read.
- Then the hand checklist on the real Word, while the reader is at the PC.

**2026-12-08, second session: built, all but the hand checks.** The reader was in a call, so the real Word wasn't touched.

What changed:
- **The desktop** gives `DocumentTextAt` (the paragraph under a point, where in it the point is, and its places on the screen) and `DocumentSelectionAt`. The real ones are `ReadingSide/DocumentTexts.cs`, on the COM declarations in `ReadingSide/UiAutomation.cs`, which `DocumentNames` now shares.
- **The real one** (`DocumentTexts`) works as the comments above found:
  - it takes the deepest child window at the point (`ChildWindowFromPointEx`, which sends no message), and uses its element only if it is a Document;
  - the character under the point is the one after or before the caret whose box holds the point (within 1 px) and whose text isn't empty; a paragraph's or a cell's end mark counts as text, on no word;
  - the paragraph's offset is the length of the text before that character, checked against the paragraph's text;
  - a stretch's places come from a range moved on, and grown, until its text is long enough;
  - the selection is the first range `GetSelection` gives, and holds the point when it holds the character under it (`CompareEndpoints`).
- **The word and sentence** (`ReadingSide/ParagraphText.cs`, pure): words between spaces and Word's marks; the extension's word rule (`PrintedText`'s, now shared). The sentence follows the extension's rule, since Word's text is exact: a full stop ends it unless the next letter is lower case ("etc. at", "p.m. on"), as the browser's segmenter does (Unicode's SB8), or it follows a title or an initial (`ABBREVIATION_AT_END`). The screen-read rule stays as the capture test set it. More than 300 words: 150 on each side, as `partToSend`.
- **The Lookup** (`ReadingAppLookups`): in Word only (`WINWORD.EXE`), the text is asked at the press, beside the picture, for every trigger. The Lookup waits up to 1 s for it.
  - Text with a word: the Lookup is of Word's text. Its word, sentence and column boxes come from Word's places, the column widened to the page's column as read off the picture.
  - Text with no word (a space, a full stop, a number, the end mark): nothing starts, and the screen isn't read.
  - No text, or none in time: the picture is read, as before.
- **The highlight** takes an `ISentencePlaces`: the picture's boxes with their margin, or Word's ranges as they are (already line-tall). Word's are asked outside the highlight's lock, and a Word Lookup's "light-up" goes to the worker, since UI Automation is never asked on the panel's thread. The picture's light-ups stay at once.
- The swallowed Ctrl+click already kept links shut and Word's own sentence selection away; the tests show it for Word.

The tests (`ReadingAppWordTests`, 15): a word in a paragraph, its sentence across "St."; a word in a link (no link opened, no sentence selected); the reader's selection left as it was; four sentence ends the extension's way; a picture read off the screen; a busy Word (3 s) read off the screen; a space, a full stop, the end mark and a number starting nothing, though the picture shows a word there; the highlight over Word's places; Foxit never asked for text. `FakeDocument` plays Word's document; `FakeDesktop` passes it on.

**The selection, for ticket 09.** It can be read (`IDesktop.DocumentSelectionAt`, real and fake), but nothing in this ticket uses it, so no seam-1 test can see it yet: ticket 09's tests of Word's selection (inside, outside, one word) are its first. Its real code is in the hand checklist above, as it has never run on the real Word.

**A limit: footnotes, headers and footers.** They are elements of their own, with text patterns of their own, and `DocumentTexts` only asks the main story's. A Ctrl+click there finds no text, and the screen is read, as in any reading app. In the hand checks, try whether UI Automation's `ElementFromPoint` gives the footnote's element with its text pattern; if so, it may be worth taking.

Checks: `dotnet test tray`: 793 passed and 1 skipped by design; the Notebook speed test (a page of 3,000 Lookups under 1 s) failed, at 1.3 to 1.7 s, whenever it ran after reading-side tests. It failed the same way on a clean copy of d5b220a, after `ReadingAppLookupTests`, so it is this PC's load (a video call was on), not this change; it passed alone. Run the suite again when the PC is quiet. The build has no warnings. The extension wasn't changed.

Review: the spec reviewer found Word's sentences split by the screen-read rule, not the extension's (now the extension's, with a test); the 1 s wait untested (now tested); the selection read with no test (moved to 09, as above); and footnotes going to the screen (written above). The standards reviewer found unclear names (`PictureSentencePlaces`, `DocumentSentencePlaces`, `RangePlaces` now); one UI Automation object made by two threads at once (now under a lock); doc comments (the desktop's summary, the threads' wording, wrapping); and an unused fake helper (gone). Left as they are: the Lookup's fields travel together in several records, as `ExplainRequest` needs them; "which apps give their text" sits beside the Kindle app's title rule, each in one place.

**Left: the hand checklist**, on the real Word, while the reader is at the PC and not in a call: a trial copy (`tray/install.ps1 -TrialDataFolder`) on a copy of the reader's Notebook, with `RTD_READING_LOG=1`, driven with `hand-check/drive.ps1`, on the test document (`hand-check/word/make-word-test.js`). First, `hand-check/word/probe` asks `DocumentTexts` directly, with no mouse: `dotnet run --project probe -- <Word's window> termination "Baker Street@2" "St.@1" <x,y> …` prints, at the middle of each text found (or its n-th character, or a point), what `TextAt` gives, the word and sentence, their places, the times and the selection. It reads only. Use a Word of its own (`WINWORD.EXE /n /q <file>`), not the reader's.

