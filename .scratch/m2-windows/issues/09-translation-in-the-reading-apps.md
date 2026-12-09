# 09: Translation in the reading apps

**What to build:** the reader selects text the usual way in a reading app, then Ctrl+clicks on the selection, and the panel streams its Persian Translation, as on web pages. Ctrl+click on a word outside the selection is a Lookup and leaves the selection alone; a selection of one word is a Lookup of that word. Word's selection comes from Word itself. Elsewhere the app looks for a selection colour under the click and a sign that the reader made a selection, then takes the text as a copy would, and puts the clipboard back as it was. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means" and "Copies and the clipboard", stories 58–66; the decisions, section 2; [ticket 19 of Milestone 1](../../m1-web/issues/19-translate-selected-text.md) and its Comments.

**Blocked by:** 08 Word.

**Status:** resolved

- [x] **Word:** a Ctrl+click inside a selection of more than one word is a Translation of the selection's text from UI Automation, with no copy. Inside a one-word selection, or outside the selection, it is a Lookup, and the selection stays.
- [x] **Elsewhere:** the click is on a selection colour (unlike the page's own background around it) **and** the hook saw the reader make a selection in that window since their last plain click (a drag, a double- or triple-click, Shift with a click, Shift with the arrow keys). Then the app copies: more than one word is a Translation of the copied text; one word is a Lookup of the word under the point. Without both signs it is a Lookup, and nothing is copied.
- [x] **The reader's own highlights** in the Kindle app and Acrobat are not taken for a selection: a Ctrl+click on a highlighted word is a Lookup. What each tried app needed is written into this ticket. (A highlight the Kindle app makes of a selection just dragged is taken for a selection, and its copy brings nothing: [ticket 15](15-translation-in-the-kindle-app.md).)
- [x] **The copy:** a simulated Ctrl+C into the reading app once the reader's Ctrl is accounted for. A reading app that isn't in front is brought to the front first.
- [x] **The clipboard:** everything on it is saved before the copy and put back after it, whatever came, marked so that the putting back stays out of the Win+V history and the cloud clipboard. Nothing came is judged by the clipboard's sequence number within a short wait, or by no text in what came.
- [x] **The Kindle app's citation line** is taken off the copied text before translating. (Built and tested, but not seen at work: the Kindle app on this PC adds no citation. See the Comments and [ticket 15](15-translation-in-the-kindle-app.md).)
- [x] **A copy with no text** starts nothing for now; ticket 10 gives it its line in the panel.
- [x] **The Translation** follows every rule of a Translation on a web page: the panel's Translation mode, the 1,500-word and 15,000-character limit with its line, not saved, its cost in the ledger, the $10 notice and the $20 stop, "Couldn't translate this, click to try again". The title goes to the model in place of the page's title.
- [x] **Seam 1:** tests of Word's selection (inside, outside, one word); the colour with and without a selection seen; a copy of several words, of one word, of nothing, of a picture; the clipboard put back each time, marked; the Kindle citation line taken off; a reading app not in front brought forward; a Translation's call in the ledger and nothing saved; too long.

## Hand checklist

For the agent, on the real programs, with Win+V history on:

- [x] A paragraph selected and translated in Acrobat, Foxit, Thorium and Word.
- [ ] The same in the Kindle app (one copy only in the Kindle app, to spare the book's copy limit). Not done: the Kindle app turns a selection into a highlight. Moved to [ticket 15](15-translation-in-the-kindle-app.md).
- [x] Something copied before: still on the clipboard after each Translation, and only the reading app's copy in the Win+V history. (None of the check's copies showed there, not even the reading apps' own, so this can't show that the marks are what keep the putting back out. The marks were seen on the clipboard.)
- [x] A Ctrl+click on one of the reader's own highlights in the Kindle app and in Acrobat is a Lookup.
- [x] A Ctrl+click on a word outside the selection is a Lookup and the selection stays.

## Comments

**2026-12-08, built, all but the hand checks.** It was past midnight when the code was done, so the real apps weren't touched. Left unticked above until then: the copy (a reading app brought to the front from another program), the clipboard's marks (only the reading app's copy in Win+V), the Kindle app's citation (its real format not yet seen), and the reader's own highlights.

What changed:
- **The desktop** gives `ClipboardSequence`, `ReadClipboard`, `PutBackClipboard`, `BringToFront` and `SendCopy`, and `DocumentSelection` gains its places on the screen.
  - The real clipboard (`ReadingSide/WindowsClipboard.cs`) reads every format held in global memory, and enhanced metafiles. It skips the formats that are GDI handles (bitmap, metafile picture, palette, the private and GDI-object ranges): Windows makes the bitmap again from the DIB. The putting back adds three formats: `ExcludeClipboardContentFromMonitorProcessing`, plus `CanIncludeInClipboardHistory` and `CanUploadToCloudClipboard` set to 0. Opening the clipboard is retried for 500 ms.
  - `BringToFront` calls `SetForegroundWindow`. If that fails, it attaches to the front window's input thread and tries again.
  - `SendCopy` sends Ctrl down, C down, C up and Ctrl up with `SendInput`.
- **Selection signs** (`ReadingSide/SelectionSigns.cs`) live on the hooks' thread and answer at once. Each top-level window keeps its own sign.
  - A sign is a drag (a press, then a move of more than 4 px), a press that makes a double-click with the last press in the same window (so a triple-click too), a press with Shift, or Shift with any key from Page Up to the Down arrow.
  - Shift with Home, End, Page Up or Page Down selects too, so it counts. This goes a small step past the ticket's "arrow keys".
  - Any other plain press in the window clears its sign. A press on the panel isn't counted. At most 64 windows are kept.
- **Selection colour** (`ReadingSide/SelectionColours.cs`) compares two colours:
  - **Under the click:** the commonest colour (16 levels a channel) in the clicked word's box, widened by half its height on each side.
  - **The page's ground:** the commonest colour in 4 px strips just outside the column's left and right edges, 3 line heights up and down. When those strips fall outside the picture, the column's own commonest colour within 12 lines is used instead.
  - **Different** means some channel differs by more than 24.
  - The tests multiply a selection blue (153, 201, 255) or a highlight yellow (255, 235, 110) into `foxit-page-6.png`. `Support/SelectedPictures.cs` makes these pictures at run time, in `%TEMP%`; they are not committed.
- **The flow** (`ReadingAppLookups`):
  - **Word:** the selection is asked at the press, beside the text. A Ctrl+click inside a selection of more than one word is its Translation.
    - Word's text is cleaned first: paragraph, cell and line marks become line ends, the optional hyphen goes, and the non-breaking hyphen becomes "-".
    - The panel keeps clear of the selection's places. Nothing is copied.
  - **Elsewhere, for a Ctrl+click only:** the word is read off the picture, as for a Lookup.
    - The app copies (`ReadingSide/ReadingAppCopies.cs`) only when a sign was seen in that window since the last plain press, and the colour under the word is not the page's.
    - The copy:
      1. waits up to 2 s for Shift, Ctrl, Alt and the Windows keys to be let go (still held: no copy, nothing starts);
      2. saves the clipboard;
      3. brings the window to the front if it isn't there;
      4. sends Ctrl+C;
      5. waits up to 1 s for the clipboard's sequence number to change;
      6. reads the text;
      7. always puts the clipboard back.
    - Then:
      - no text: nothing starts (ticket 10 adds its line);
      - the Kindle app's citation is taken off;
      - more than one word that holds the word clicked: a Translation;
      - otherwise: a Lookup of the word clicked.
  - **"Holds the word clicked"** came from the review. A reader who selected text, turned the page and Ctrl+clicked their own highlight would otherwise get the old page's selection translated. The check compares letters and digits only (NFKC), case aside, so hyphens, line ends and ligatures don't count.
  - **The Kindle citation** is the last paragraph after a blank line, when it says "Kindle Edition", "(p. 6)", "(Loc. 123)" or "Location 123". The real format is still to be seen, with one copy.
  - **The Translation:**
    - `TranslateRequest` gains `ReadingApp`. It is not part of the JSON the extension may send. With it, the request is valid with any text and a reading app's name.
    - The book's or document's title goes to the model as the page's title.
    - `LookupRunner.TranslateAsync` handles it as for a web page: too long, the ledger (`translate`), the stops, not saved.
    - "Try again" translates the same text again, with no second copy.
- **The panel:**
  - `ReadingPanel.OpenTranslation`; the open message carries `translation: true` and no word or sentence.
  - `Pages/windows-panel.js` opens the extension's panel in its Translation mode and reads the reply as the content script does: the IN PERSIAN lines added as they come, a notice in its place, and the end offering "Turn off in this program".
  - Nothing is lit up and no timing is sent.

The tests:
- **`ReadingAppTranslationTests`** (22):
  - **Word:** inside a selection, outside it, on a one-word selection.
  - **Foxit:**
    - a drag, a double-click, a triple-click, Shift with a click, and Shift with an arrow;
    - a highlight with no sign, and a highlight after a plain click;
    - a word outside the selection;
    - a copy of one word, a copy of nothing, a copy of only a picture;
    - a copy that doesn't hold the word clicked;
    - Foxit behind another program;
    - Ctrl let go late, and held too long.
  - **The Kindle app's citation.**
  - **The Translation's rules:** the ledger and nothing saved, too long, try again.
- **`extension/tests/windows-panel.spec.js`** (5 new): the Translation streamed in, right to left; nothing lit up and no timing; "Couldn't translate this" and its retry; too long; a Lookup after a Translation.

Known weaknesses:
- **A drag that selects nothing still leaves a sign.** Examples: the scroll bar, the title bar, Acrobat's hand tool. A Ctrl+click on the reader's own highlight then copies. The copy brings nothing, so nothing starts where a Lookup was due; from ticket 10 on, the "can't be copied" line would show. This should be rare; watch for it in the hand checks.
- **Three tests wait in real time** for the copy, 1 to 2 s each.
- **`NotebookSpeedTests` failed in most full runs tonight** (1.6 to 1.9 s, against its 1 s limit), with or without these tests. Run alone, it passes. The PC was busy, and the test times only the Notebook, which this change doesn't touch.

Next session (about 45 minutes, with the reader at the PC and not in a call):
1. Run `npm test` in `extension/` with the tray app exited. Tonight only `windows-panel.spec.js` ran (all 43 pass). It ran with a config that skips the check for the real tray app, since that file uses none of the tray app's ports.
2. Do the hand checklist on a trial copy (`tray/install.ps1 -TrialDataFolder`), with `RTD_READING_LOG=1` and Win+V history on.
3. On the real apps, check:
   - a reading app brought to the front from another program;
   - the real selection and highlight colours in Acrobat, Foxit, Thorium and the Kindle app;
   - the Kindle app's citation, with one copy only;
   - the marks: only the reading app's copy shows in Win+V.
4. Write here what each app needed, tick the rest, and resolve.

**2026-12-09, the hand checks, resolved.**

The checks ran on a trial copy (`tray/install.ps1 -TrialDataFolder`), with `RTD_READING_LOG=1` and Win+V history on. The reader was at the PC, and the agent drove the apps with sent input and screenshots. The reader's own copy of the app was exited meanwhile, and started again at the end.

What each tried app needed:
- **Foxit:** its Hand tool pans on a drag and selects nothing, so the text was selected with its Select tool, as a reader who selects in Foxit does.
  - A paragraph of 1,136 characters was translated, and the panel streamed the Persian right to left.
  - The clipboard was put back, with its three marks.
  - A Ctrl+click on «accent», outside the selection, was a Lookup with no copy, and the selection stayed.
- **Acrobat:** it writes a copy in steps.
  - It empties the clipboard, puts its text there about 47 ms later, and more formats about 15 ms after that.
  - The app read the clipboard at its first change: "copied in 201 ms: no text". Nothing started. Acrobat's later steps also wrote over the clipboard just put back, so the reader's clipboard was lost.
  - **Fixed:** once the copy has come, `ReadingAppCopies` waits until the clipboard has stayed as it is for 150 ms (for at most another 1 s) before it reads it and puts it back. This adds 150 ms to every copy, in every app.
  - A new test, `A_copy_written_in_steps_is_translated_and_the_clipboard_put_back_after_its_last_step`, plays such a copy on the fake desktop (`copiesInSteps`). It failed before the fix.
  - After the fix: "copied in 381 ms: 268 characters", the Translation started, and the clipboard put back stayed.
  - Acrobat was behind a window that stays on top, and was brought to the front first.
  - A Ctrl+click on «richness», in a yellow highlight added to a copy of the PDF, was a Lookup with no copy.
  - A drag that starts on Acrobat's own selection drops it, so the reader clicks elsewhere first, as in most programs.
- **Thorium:** it needed nothing special. 394 characters were translated, the clipboard was put back, and the panel opened above the selection.
- **Word:**
  - The selection (59 characters) was translated from Word's own text, with no copy: the clipboard's sequence number didn't change.
  - «piquant», outside the selection, was a Lookup, and the selection stayed.
  - The one-word selection «gossips» was a Lookup of «gossip».
- **The Kindle app:**
  - A Ctrl+click on «foremost» in a yellow highlight, after a plain click, was a Lookup with no copy, saved under the book's title.
  - The Translation couldn't be done. Once a highlight colour has been chosen, the Kindle app turns every selection of more than one word into a highlight and drops the selection, so a Ctrl+click on it copies nothing.
  - Its menu's «Copy» gives the plain text, with no citation line.
  - All of this is in [ticket 15](15-translation-in-the-kindle-app.md).

The clipboard and Win+V:
- After each Translation, what was copied before was back on the clipboard, with its three marks.
- This went better than the spec's accepted cost. Neither the reading apps' copies (Foxit, Acrobat, Thorium) nor the putting back showed in the Win+V history.
- Acrobat's own Ctrl+C, pressed by hand, didn't show there either. Why isn't known.

The Notebook (the trial copy's):
- The four Translations are in `model_call` as `translate`, with no Lookup saved.
- The Lookups are saved under their books' titles.

The Translations' first words came after 1.1–2.1 s.

The known weakness of 2026-12-08 (a drag that selects nothing still leaves a sign) was met once:
- The Kindle app's drag turns the selection into a highlight. A Ctrl+click on that highlight copies and gets nothing, so nothing starts. Ticket 15 has it.
- Foxit's Hand tool, which pans on a drag, wasn't tried with a Ctrl+click on a highlight afterwards.

Still a weakness: nothing looks at the clipboard after the putting back. A program whose last step comes more than 150 ms after the one before would still write over the reader's clipboard, unnoticed.

Also changed:
- **The reading log** says whether a selection was seen, and whether the word clicked is on a selection's colour. For the Kindle app, it also says whether a citation was taken off, and gives the citation. As for every copy, it never gives the book's text.
- **`hand-check/clipboard/`** is a small program for these checks. It shows the Win+V history, the clipboard now, and its changes as they come. It also puts the reader's item back afterwards, and deletes the check's own samples from the history.

The tests:
- `dotnet test tray`: 819 passed, 1 skipped (the real Claude). `NotebookSpeedTests` passed this time.
- `ReadingAppTranslationTests` now has 23 tests.

Left on the reader's PC:
- Foxit's Hand tool is back.
- One copy of the Kindle book's copy limit was used (41 characters).
- The Kindle app now turns every selection into a yellow highlight, since a colour was chosen for the check. No way to turn this off was found.
