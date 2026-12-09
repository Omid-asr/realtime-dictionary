# 10: Text that can't be copied, and the box

**What to build:** when a Ctrl+click on a selection brings no text (a locked PDF, a Kindle book whose copy limit is used up, a scanned page, a picture in Word), the panel tells the reader at once, in one line, what to do: "This text can't be copied. Hold Ctrl and drag a box around it." The reader then holds Ctrl and drags a box around the text, sees the box while dragging, and on release the text in the box is read off the screen and translated. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means" and "The box", stories 67–73; the decisions, section 4.

**Blocked by:** 09 Translation in the reading apps.

**Status:** resolved

- [x] **The line:** a copy that is refused or brings only a picture opens the panel with the one line «این متن کپی نمی‌شود. کلید Ctrl را نگه دارید و دور آن کادری بکشید.» / "This text can't be copied. Hold Ctrl and drag a box around it.", in the Explanation Language, and nothing else. No model call.
- [x] **The box:** Ctrl held, a press that moves more than a few pixels before its release is a box, not a click. A thin outline follows the pointer in a click-through, topmost window that never takes focus. Esc while dragging cancels it. A drag too small to be a box counts as a Ctrl+click.
- [x] **On release,** the box's part of the window is read (the same picture and OCR, enlarged as the text height needs), its lines joined into sentences and paragraphs as printed (line-end hyphens joined), and a Translation of that text starts, with every rule of a Translation.
- [x] **A box with no text** the app can read gets one line: «در این کادر متنی پیدا نشد.» / "No text found in this box."
- [x] The box is only for Translation; it never starts a Lookup.
- [x] Both new lines are in the panel's per-language tables.
- [x] **Seam 1:** tests of the line for a refused copy and for a picture-only copy; the box's drag (swallowed, the outline's place, cancelled by Esc, too small counts as a click); the text read from a fixture picture of a box over two paragraphs; an empty box.
- [x] **Seam 2:** the panel's page shows both lines in Persian and English.

## Hand checklist

For the agent, on the real programs:

- [x] A PDF that forbids copying, in Acrobat and Foxit: the line, then a box around a paragraph, then its Translation.
- [x] A scanned page: the line, then the box.
- [x] A picture with text in Word: the line, then the box.
- [x] A box over empty margin: the "no text" line.

## Comments

**2026-12-09, built, all but the hand checks.** The screen was locked while the work was done, so the real apps weren't touched except Word, which was driven without the mouse (below). The hand checklist is still to do.

What changed:
- **The line.** `ReadingAppCopies.CopyAsync` now tells "no copy could be made" (a key still held, the clipboard busy, the window not brought to the front: nothing starts, as before) apart from "a copy came with no text" (`Copied(null)`: nothing came, or only a picture). The second opens the panel in its Translation mode with one notice, `cant-be-copied`. No model call; the clipboard is put back as always.
- **A picture in Word.** Word is never copied from, so its own selection says it. Tried on the real Word (Word 365, an inline picture, selected through Word's own objects, and the app's `DocumentTexts` asked through the probe in `.scratch/m2-windows/hand-check/word/probe`):
  - while the picture is selected, UI Automation gives it as one character, U+FFFC, both as the text under a point on it and as the selection, drawn where the picture is, and holding the point;
  - not selected, it gives no text there (the screen is read, a Lookup, as in ticket 08).
  
  So a Ctrl+click inside a Word selection that is pictures and no letters or digits gets the same line. `FakeDocument.SelectPicture` plays this.
- **The box** (`ReadingSide/BoxDrags.cs`, on the hooks' thread):
  - a Ctrl+click's press is swallowed as before; while it is held, a pointer more than 4 px from the press (across or down, the same distance as a drag that selects, `SelectionSigns.DragDistance`) makes it a box, and the outline follows the pointer;
  - back within 4 px, the outline goes and it is a click again: what the reader sees at the release is what it is. The spec's "moves more than a few pixels before its release" is written now as "let go more than a few pixels from the press";
  - Esc while a box is dragged cancels it; that Esc, its repeats and its release are swallowed (Ctrl+Esc would open the Start menu), and the release starts nothing. The spec's list of what is swallowed now says so.
- **The outline** (`Ui/BoxWindow.cs`): a 2 px blue line (0, 120, 215), drawn inside the box's place, in a window over every other one, see-through inside, that never takes the focus, isn't in Alt+Tab and lets every click through. It and the highlight now share `Ui/OverlayWindow.cs` (from the review). The desktop gains `ShowBox` and `HideBox`; the place is coalesced to the latest, as the highlight's.
- **Reading the box** (`TryStartBoxAsync`):
  - the box's part of the picture taken at the press, enlarged by `TextRecognition.ScaleIn`: as the ink of the lines in the box says, else as the text height last read in that window, else ×3, never past what Windows' text recognition takes. (The click's order is the other way round, the last height first: a box says where its text is, so its own ink is the better guide, and a box over a heading or a footnote isn't read at the body's size.)
  - with 40 px of the part's commonest edge colour put round it: text recognition read nothing in a box drawn tight round one word.
  - its lines joined by `PrintedText.Paragraphs`: column by column (segments that overlap across are one column), each column's lines in order; a paragraph ends where a line is set apart (a blank more than 2.2 lines high, or a pitch more than 1.2 times the usual), a line of another text size comes, or a line after a sentence's end is indented by more than 0.8 of a word's height. Line-end hyphens are joined as in a Lookup's sentence (a compound the spell checker doesn't know as one word keeps its hyphen); a closing quote read as a word of its own goes back onto the word before; misreads are mended. Paragraphs are joined by an empty line.
  - no Latin letter read: the line `no-text-in-box`. Otherwise its Translation, through the same `TranslateAsync` as a selection: too long, the ledger, the stops, not saved. The panel keeps clear of the box.
  - a box never starts a Lookup, even round one word.
- **The panel**: both lines in `PANEL_WORDS`, Persian and English, as the ticket words them.

The tests:
- **`ReadingAppTranslationTests`**: a copy of nothing and a copy of only a picture get the line, no call, the clipboard put back once; a picture selected in Word gets the line, nothing copied.
- **`ReadingAppBoxTests`** (6): the drag swallowed and its outline's place as the pointer moves; Esc cancels and the release starts nothing; a box over two paragraphs of `foxit-page-6.png` read and joined as printed, then translated; a box over empty margin gets its line, no call; a box round one word is its Translation; a drag of 3 px is a Ctrl+click.
- **`PrintedTextTests`**: a box's paragraph joins a word broken at a line end, and a compound keeps its hyphen.
- **`windows-panel.spec.js`**: both lines in Persian and English, in their direction, with no "try again".

Known weaknesses:
- OCR reads curly quotes as straight ones; the two-paragraph test expects what it reads.
- A heading that runs across two columns joins them into one column for `Paragraphs`.
- A floating picture or a text box in Word: not tried. If Word gives nothing for it, a Ctrl+click there is a Lookup read off the screen, not the line; the box works on it all the same.
- A Kindle copy that brings only its citation would be a Lookup, not the line (the citation is taken off after the check for no text). Not seen; ticket 15 is about the Kindle app's copies.
- In Word, a selection of text with a picture inside it is translated with the picture's U+FFFC in its text.

The review (standards and spec, side by side) asked for, and got: the box's drag in a class of its own, as `CtrlTaps` and `SelectionSigns` are; the drag distance shared with `SelectionSigns`; the two overlay windows on one base; the text-height and line-pitch rules each in one place; U+FFFC named. It noted, and the comments above now say: Esc swallowed while dragging, the indented-line paragraph rule, the box's enlargement order, and the box judged where it is let go. The tray tests: 827 passed, 1 skipped (the real Claude); the Notebook's speed test was over its limit once in the full run while the PC was busy with the others, and passed alone.

For the hand checks: `locked-sherlock.pdf` (AES-128, copying forbidden) and `scanned-page.pdf` (page 6 as a picture only) are in the session's scratchpad; make them again with pypdf and Pillow if it was cleared. `word-test.docx` is made by `hand-check/word/make-word-test.js`, and `word-select-picture.js` in the scratchpad opens it in a Word of its own with the picture selected.

**2026-12-09, the hand checks, resolved.**

The checks ran on a trial copy (`tray/install.ps1 -TrialDataFolder`), with `RTD_READING_LOG=1`. The reader was at the PC, and the agent drove the apps with sent input and screenshots. The reader's own copy of the app was exited meanwhile, and installed again with this build at the end. The material was the scratchpad's `locked-sherlock.pdf` (page 6), `scanned-page.pdf` and `word-test.docx`.

What each check gave:
- **The locked PDF in Acrobat** (Acrobat Reader, 64-bit):
  - A paragraph was selected, and a Ctrl+click on «peculiar» in it gave "copied in 1027 ms: nothing came", then the line.
  - A box round the paragraph (1278×154) read 5 lines, 479 characters, and its Translation came.
- **The locked PDF in Foxit** (page 6 at 150%, with its Select tool):
  - The line came, as in Acrobat.
  - A box round the selected paragraph gave a Translation that was wrong in its first and last lines. Foxit draws its selection's blue behind only part of the first line (selected from its middle) and of the last, with the page's white round it. Windows' text recognition read the first line as "ompany. It IS ot at a . Wit e sima t stan s…", and ran the last line's words together ("Hiseyessparkled,andhesentupa…"). The same paragraph, not selected, is read without a fault.
  - **Fixed:** `ReadingSide/EvenGround.cs` makes the ground behind the text white before it is read: a closing on lightness gives the ground under each pixel, and each pixel becomes its lightness over its ground's. A box is now read twice, as it is and on an even ground, and the reading with more words the spell checker knows is taken. An even ground alone would lose light text on a dark part of a box, such as a picture's.
  - A new test, `A_box_over_a_selection_is_read_as_printed`, reads a box over the real Foxit picture (`foxit-page-6-selected-at-150.png`, the page alone, cut from Foxit's window picture). It failed before the fix.
  - After the fix: "read a box of 1654×239 ×1 on an even ground … 6 lines, 647 characters", and the Translation was right throughout.
  - Acrobat's box had been over a selection too, and had lost a letter or two at some line ends ("th entence", "hav tten"). The Translation got past them. On the same picture, the even ground has those letters, and drops one em dash.
- **The scanned page:**
  - In Acrobat, a drag over the page selects a rectangle of the picture. A Ctrl+click on «which» in it gave "copied in 1132 ms: no text", then the line.
  - A box round a paragraph there (2542×126) read 2 lines, 137 characters, and its Translation came.
  - In Foxit, a drag over the picture with the Select tool selects nothing. A Ctrl+click after it was a Lookup of «which», read off the screen, not the line ("a selection seen; "which" isn't on a selection's colour").
  - A click in Foxit selects the whole picture in blue, but a click is no sign of a selection, so a Ctrl+click after it was the same Lookup. Both are as the spec says, and the reader gets the word's meaning.
- **A picture in Word** (`word-test.docx`, in a Word of its own, its picture of a page selected through Word's own objects):
  - A Ctrl+click on the picture gave the line at once, with no copy.
  - A box over two paragraphs in the picture was read ×2: 4 lines, 300 characters. Its Translation came in two paragraphs.
  - After the Ctrl+click, Word's Layout Options flyout was open beside the picture. Why wasn't looked into.
- **A box over empty margin** (116×370, the scanned page's left margin in Acrobat): 0 lines read, and the line «در این کادر متنی پیدا نشد.».

The panel:
- The two lines came with nothing else but the panel's footer.
- After a box, the panel kept clear of it: at the window's top left in Acrobat, and its top right in Word.
- In Foxit, the line's panel opened over the selected paragraph. The box dragged over the panel still read the page, since the window's picture doesn't have the panel in it.

Times:
- Reading a box, with both readings: 18–95 ms. The first box after the trial copy started took 537 ms, with the first text recognition since the start.
- A copy that brings nothing took about 1 s before the line came (the wait for a copy).

Known weaknesses:
- Every box is now read twice: one more pass of text recognition, 18–95 ms on these boxes.
- The Ctrl+click's own reading on Foxit's selection ran words together too («small't'standsfor'Gesellscha»). Here it only had to tell that the word is on the selection, which it did. A Lookup on a word in a coloured highlight in Foxit could be misread the same way; not seen (ticket 09's highlights were in Acrobat and the Kindle app). The even ground is only for a box.
- In Foxit, a scanned page never gets the line (above).

The tests:
- `dotnet test tray`: 828 passed, 1 skipped (the real Claude).
- `ReadingAppBoxTests` now has 7 tests.

Left on the reader's PC:
- Acrobat and Foxit are closed; the reader had closed Foxit meanwhile. Foxit's Hand tool is back.
- The test Word closed itself. The reader's own Word document wasn't touched.
- The reader's own copy of the app is installed again with this build, and running.
