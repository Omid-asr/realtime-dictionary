# 04: The right sentence in every tried reading app, and the speed

**What to build:** a Lookup reads the right word and the right sentence in Acrobat, Foxit, the Kindle app and Thorium, on the pages that were hard in the capture test, and the panel comes about as fast as on a web page. This ticket takes the capture test's rules to every case it found, and the cases it left untested. Spec: [Milestone 2](../spec.md), "Reading the screen" and "Speed and timing", and stories 16 and 26–30.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** resolved

- [x] **The Kindle app:** a two-column page gives the clicked column's sentence; a word broken across lines ("con-siderably") is joined.
- [x] **Thorium:** a long sentence over several lines (7 in the capture test) comes whole.
- [x] **Acrobat's small default print** (about 11.5 px) is read at ×3 without losing full stops, and the area is cropped to the clicked column, so that the panel comes within about 1 s of the click there and about 0.3 s elsewhere (plus the model's own time). *Measured in the real apps with the fixes: the second session's comment.*
- [x] **Foxit:** the toolbar and tab labels are never glued into the sentence.
- [x] **A sentence cut by the window or the page edge** is taken as far as it is visible.
- [x] **Dark and sepia pages** (the Kindle app's and Thorium's themes): light text on a dark page is read correctly.
- [x] **A black or empty picture** (a window `PrintWindow` can't draw) is replaced by a grab of that part of the screen. *Built in ticket 01; none of the four apps needs it, in any theme, so it is still untried on a window that does.*
- [x] **A second monitor, and another display scaling:** the word under the pointer is the one read. *Another scaling checked in the real apps (175%, and 125% before); a second monitor only in a fixture (negative coordinates), the real one left for the reader at step E4.*
- [x] **A scanned page** gets a Lookup like any other.
- [x] **Timing:** each Lookup in a reading app records the time from the hook's click to the panel showing the first words and the whole first view. The Overview's average time to the first view includes them.
- [x] **Seam 1:** fixture pictures of the test book (public domain only) from each of the four apps, one per case above that a picture can hold, with the word and the sentence expected; and the timing saved on a Windows Lookup. *No Kindle fixture, as the reader agreed (first session's handoff, item 3): the Kindle app's cases were checked by hand.*
- [x] Measured on the real apps and written into this ticket: the time of the picture, OCR and the first words per app, before and after the column crop.

## Hand checklist

For the agent, on the real programs:

- [x] Each case above in the real app, the dark and sepia themes included.
- [x] A sentence across a page break: what is taken, written into this ticket.
- [x] Whether the panel covers the Kindle app's own selection menu after a double-click, written into this ticket (the double-click trigger comes in ticket 07; a plain double-click shows the menu).
- [x] A second monitor, if one is at hand; otherwise left for the reader at step E4.

## Comments

**2026-12-07, from ticket 01's build.** Already there; check it rather than build it again:
- **A black or empty picture** is replaced by a grab of the screen (`WindowsDesktop.PictureOf`: `PrintWindow`, then `CopyFromScreen` when the picture is all black). Not yet tried on a window that needs it.
- **Timing:** the panel's page sends the time to the first words and to the whole first view, counted from the release of the click, and it is saved with the Lookup (seam 1 and seam 2 test it). Whether the Overview's average counts Windows Lookups is not checked yet.

**2026-12-07, found trying ticket 01 (the reader, in Acrobat).** At a larger zoom than Acrobat's default (text about 16 px high, maximized window), Windows read "German" as "Gennan" and "uncourteous" as "uncoulteous"; the model got the misread word and answered NO EXPLANATION ("not English, perhaps uncourteous"). The cause is Windows' text recognition on Acrobat's tightly set Times (an "r" touching the next letter), not the code: the same misreads at ×1, ×2, ×3 and ×4, with the British or the American reader, in colour or in grey; a hard black-and-white cut fixed one word and broke another. Foxit's text reads clean. What read right, of the sizes tried (the band of the whole width):

| Picture | Read right at | Misread at |
|---|---|---|
| `acrobat-page-6-larger.png` (about 16 px) | ×0.75 ("German", "uncourteous", "written") | ×1 to ×3 ("Gennan"; "uncourteous" also right at ×1.25) |
| `acrobat-page-6.png` (Acrobat's default, about 10 px) | ×1 and ×1.75 ("Heavy") | ×1.25, ×1.5, ×2 to ×3 ("Heaty"; ×3 is what the rule picks) |

No one size reads both, so the size-by-height rule alone can't fix it. A way that keeps the Explain instructions as they are: when the sentence read has words Windows' own spell checker doesn't know, read its lines again at one or two other sizes and keep the reading with the fewest unknown words (extra time only then). The test `Acrobats_larger_text_is_read_without_misreads` (seam 1, with the picture) is the loop: it is skipped until this is fixed; take the skip off and it goes red.

**2026-12-07, building it (first session).** In, with all 569 tray tests passing:

- **The column crop** (`ReadingSide/Columns.cs`), from the pixels' brightness alone, before anything is read. The page's rows around the point are found first: up to 8 lines each way, ending at a frame's line, a tab strip or a bar (a long stretch of one other shade in a row), at a blank stretch over 3 lines high (the Kindle app's "Page 7 of 363" under two columns), or past more than 4 rows that aren't the page's (a bold heading). The grey around a PDF page and a side panel are left out of that judgement. Over those rows, pixel columns of one shade (±24) are even; the area is cut at the first even run of 1.5 line heights or more on each side of the point, and above and below where the text ends at a blank stretch (not at a frame's line: the band of a reader's own highlight is one too, and cutting there lost the highlighted lines). No such run (a scanned page's grain and specks): the whole band, as before. `What_is_read_is_cut_to_the_clicked_column` pins the crop on the fixtures (it fails with the crop off).
- **Misread mending** (`Misreads.cs`, `Spelling.cs`): Windows' own spell checker (`ISpellChecker`, British then American, about 14 µs a word). A word it doesn't know is tried with the letters text recognition is known to confuse, one or two at a time, and the first try it knows is taken. This takes the place of the idea in the comment above (reading again at other sizes): the misreads came at every size alike. A hyphen at a line's end is dropped when the joined word is known ("con-siderably"), kept when it isn't ("well-remembered"). `Acrobats_larger_text_is_read_without_misreads` is unskipped and passes. Not mended: a misread that is itself a word ("Heaty" for "Heavy", "name" for "flame" on the scanned page) or that splits a word ("Heat.y", "I leavy", "ofa"); such words go to the model as they are. What it does, measured: on the whole test book's true text (9,202 different words, 102 unknown to the spell checker), it changes 12 correct words, almost all rare names ("Hatty" to "Harty", "Ormstein" to "Ornstein", also "marm", "caseful"); the spell checker can't tell a name from "German", so names can't be left out. On the readings of the fixture pictures it cures about 40 misreads (Acrobat's: "trom", "Gennan", "gumeas", "obstmacy", "palt", "wealing", "conununicate"…; the scan's "thc", "askcd") and turns a few into other wrong words ("camed" to "caned", "canied" to "caried", where "carried" was printed). The spec's lines on dark pages and misreads now say what was built.
- **Dark pages need no inversion** (the spec says "inverted before OCR"): Windows read Thorium's night theme and Acrobat in its dark look word for word as the light pages, inverted or not. So there is no inversion step.
- **Fixtures (seam 1, the test book only):** Thorium's page in its light, sepia and night themes (the 8-line sentence comes whole); Thorium maximized, two pages side by side (the clicked column's sentence; a sentence cut at the end of a column); Foxit's first line under its tabs and its last line above the status bar; a scanned page 6 in Acrobat (made here: a picture-only PDF, tilted 0.7°, grey grainy paper, saved as JPEG); a window on a screen left of the main one (negative coordinates). The timing test now also checks that the Overview's average counts the Windows Lookup.
- **A sentence across a page break** (hand check, Thorium's two pages): "Grit in a sensitive" ends the left page and goes on as "instrument, or a crack …" at the top of the right one. A click on the left page takes "Grit in a sensitive", a click on the right one "instrument, or a crack … such as his."; the two halves are not joined.
- **A black or empty picture:** `PrintWindow` drew all four apps (Thorium gave a white picture only while a book was opening), so the screen grab wasn't needed. While the screen saver is on, the screen grab fails (`CopyFromScreen`: "The handle is invalid"); no Lookup can be asked then.
- **A second monitor:** only one screen here (1920×1080 at 125%). The app is per-monitor DPI aware, so the hook's points, the windows' places and the pictures are all in the same screen pixels; the real check is left for the reader at step E4.

Measured before the crop (a trial copy of the last commit, `RTD_READING_LOG=1`; "first words" is the panel's own time from the click's release, so it holds the model's time too):

| App (text height) | Picture | Reading the text | First words |
|---|---|---|---|
| Thorium (about 15 px) | 32–41 ms | ×3: 1223, 643 ms | 4027, 1806 ms |
| Acrobat (default, about 12 px) | 67–86 ms | ×3: 634, 500, 473 ms | 2032, 1670, 1658 ms |
| Foxit (100%) | 82–85 ms | ×3: 470 ms, then ×2: 235, 133 ms | 1653, 1559, 873 ms |
| The Kindle app | 28–36 ms | ×3: 722 ms, then ×2: 321, 297 ms | 2271, 1073, 1683 ms |

The reading alone after the crop, on the same kind of pages in pictures (×3): Thorium 213–224 ms, Thorium's two pages 125–155 ms, the Kindle app 130–216 ms, Acrobat's small print 244–494 ms, Foxit's page 142–441 ms. So Acrobat's small print may still miss the spec's "about 0.3 s" once the crop is in: Acrobat's page at its default zoom is narrow, and the ±320 px band holds about 19 of its lines each way. If the real times say so, a band of fewer lines when the lines are small is the next step.

**Handoff, for the next session:**
1. The "after" times in the real apps, with a trial copy of this build, the apps as they were for "before": Thorium's window 1303×983 at 358,68; Acrobat at its default zoom; Foxit at 100%; the Kindle app at 100,20, 1700×1000. The screen saver came on before this could be done.
2. The hand checks in the real apps: each case above, the dark and sepia themes included; whether the panel covers the Kindle app's selection menu after a double-click.
3. No committed Kindle fixture: the free Kindle edition of the test book isn't sold in the reader's country, and the reader doesn't want time spent getting one. The Kindle app's cases (a two-column page, a hyphen at a line's end, the dark and sepia themes) are checked by hand on the reader's own book in the real app, with pictures kept on this PC only, never committed. The committed fixtures cover the same layouts in Thorium (two columns, three themes) and the hyphen in `PrintedTextTests`.
4. Put the apps back: Thorium's theme to Neutral and its window to 1303×983 at 358,68; in Acrobat, close the scanned page's tab (`sherlock-page-6-scanned.pdf`, in the session's scratch folder); in Foxit, close only the test book's tab.

**2026-12-07, second session: the real apps, and four fixes.** The screen here is now 2560×1600 at 175% (it was 1920×1080 at 125%), so the real apps were tried at another display scaling too, maximized: Thorium, Acrobat at its default zoom, Foxit at 150%, and the Kindle app on the reader's own book (pictures kept on this PC only). The word under the pointer was the one read in every app. All 591 tray tests pass (the one that calls the real Claude skipped).

- **Right in the real apps:** Thorium's long sentence and its two pages; its Neutral, Sepia and Night themes; the Kindle app's Black and Sepia themes; the Kindle app's two columns (the clicked column's sentence) and a word broken by a hyphen at a line's end, joined; Acrobat's small print with its full stops; Foxit's first line under the tabs and its last line. The Kindle app's Black page and Thorium's Night page are #121212, not black, so the blank-picture rule never takes them for a window that can't be drawn.
- **A black or empty picture:** built in ticket 01 (`WindowsDesktop.PictureOf`). None of the four apps needed it, in any theme; it is still untried on a window that does.

Measured with a trial copy of this ticket's first session (the column crop in, before the fixes below), `RTD_READING_LOG=1`. The picture is taken at the press, so after the release the reading waits for it only 5 to 10 ms. "First words" is the panel's own time from the release, so it holds the model's time too.

| App (at 175%) | Picture | Reading the text | First words |
|---|---|---|---|
| Thorium | 61–157 ms | first click ×3: 1817 ms; then ×2 or ×1: 125–662 ms | 1186–2458 ms (the first 4570) |
| Acrobat (default zoom) | 139–259 ms | ×3: 467–2764 ms (the crop failing, see below) | 1705–5181 ms |
| Foxit (150%) | 160–270 ms | first click ×3: 3249 ms; then ×1: 16–224 ms | 1146–4670 ms |
| The Kindle app | 42–85 ms | first click ×3: 1496 ms; then ×1: 64–187 ms | 901–2623 ms |

Fixed, each with a test that failed first:

1. **A window's first click read at ×3** whatever its text size, as no text had been read there yet: 1.5 to 3.2 s for large print. Now the scale on a window's first click comes from the ink of the lines near the point (ink is about 1.3 times the height text recognition reads). `A_windows_first_click_enlarges_its_text_as_its_height_needs`.
2. **Acrobat's small print set close** (at 175%): the middle rows of its lines are more ink than page, so the page's rows ended after 4 rows of "not the page" and the crop gave up (the whole band, up to 2.8 s). The page now goes on past as many such rows as its lines' ink is high (still 4 where no lines are measured). Fixture `acrobat-page-6-at-175.png`.
3. **Foxit's first line under its tabs** (at 150%): the tab strip's thin lines made the line height 4 pixels, so a gap between words counted as a gutter and the area was one word wide ("of wheels"). Runs of ink under 5 rows are no longer lines. Fixture `foxit-page-12-at-175.png`; `The_first_line_under_Foxits_tabs_is_read_across_its_whole_column`, `The_first_line_under_Foxits_tabs_gives_its_whole_sentence_at_a_larger_zoom`.
4. **A line read with shorter boxes cut the sentence** as "another text size": a line of the reader's book in the Kindle app (21 pixels high among lines of 28) and Foxit's "street." alone on the last line (26 among 38, no tall letter). A line is now another size only when the width of its characters differs too, where both lines have 4 characters or more. Where one has fewer ("me." alone on a last line), it is another size only if it is the taller: a chapter's number in larger print still is. `A_line_whose_boxes_were_read_shorter_stays_in_its_sentence`, `A_last_line_of_a_word_too_short_to_measure_across_stays_in_its_sentence`, `A_last_line_of_one_short_word_ends_its_sentence`; a heading, a number and a caption are still left out (`A_line_of_another_text_size_is_left_out_of_the_sentence`).

After the fixes, reading the real apps' own pictures with this build, at the scale it picks on a window's first click (three readings each; the engine already loaded):

| Picture (at 175%) | Scale | Cropped | The whole band |
|---|---|---|---|
| Acrobat's small print (`acrobat-page-6-at-175.png`) | ×3 | 267–294 ms | 512–575 ms |
| Thorium | ×2 | 131–153 ms | 335–351 ms |
| Foxit at 150% (`foxit-page-12-at-175.png`) | ×1 | 60–104 ms | 69–92 ms |
| The Kindle app, mid-column | ×1 or ×2 | 30–108 ms | 59–213 ms |

Then in the real apps, with a trial copy of this build (same screen, same apps; Thorium at 1824×1376, not maximized). "After the release" is what the reader waits for before the model is asked: the wait for the picture plus the reading.

| App (at 175%) | Picture, at the press | After the release | Reading the text | First words |
|---|---|---|---|---|
| Acrobat (default zoom) | 113–146 ms | 0.40–0.80 s | ×3, cropped (24–28 lines): 340, 409, 694 ms (the first in a new app) | 1998–2476 ms |
| Foxit (150%) | 97–104 ms | 0.15–0.18 s | ×1 from the first click: 94–121 ms | 1086–1430 ms |
| Thorium | 34–38 ms | 0.07–0.15 s | ×2 on the first click, then ×1 or ×2: 65–154 ms | 1747–1759 ms |
| The Kindle app (two columns) | 35–36 ms | 0.04–0.14 s | ×1 from the first click, the clicked column only: 43–136 ms | 912–1335 ms |

So the screen reading meets the spec: within about 1 s in Acrobat's small print (0.4 to 0.8 s), and within about 0.3 s elsewhere (0.04 to 0.18 s). Every word and sentence came right, a word broken by a hyphen in the Kindle app's left column included. Three clicks were on words already looked up that morning ("chin", "scissors-grinder", "alternating"): they were Repeats, answered from the Notebook without the model, so they have no first-words time.

Left as they are:

- **The Kindle app's two columns under the book's running title:** near the top of a column, the title runs across both columns, so the rows the gutters are judged on have no gutter between them, and both columns are read. The sentence still comes right; it only costs time, at ×1 a few hundredths of a second (32–53 ms against 30–40 ms cropped). A second look on the 3 lines nearest the point found the gutter on a drawn page but not in the Kindle app's picture, so it was not kept.
- **The first reading after the app starts** is slower (the text recognition engine loading): Thorium's first Lookup took 4.6 s to the first words. Reading a small picture once at start would hide it, if the reader notices.
- **Thorium's text** is about 20 pixels high, so its scale goes between ×1 and ×2 from one click to the next. Both read it right.
- **The height last read in a window** decides its scale, before its ink: after the reader changes the zoom, one click may be read at the old size's scale; the next one uses the new height. It was so before this ticket.

**Double-click in the Kindle app (for ticket 07):** a plain double-click on a word selects it and shows the Kindle app's own menu just above the word (Highlight, Note, Copy, Share) and its Dictionary card below it. The panel, at its saved place (the window's top right here), did not cover the menu. With no saved place, a card placed by the sentence could land on the Kindle app's Dictionary card: ticket 07 should check that. A Ctrl+click over the selected word read "oundation" for "foundation", and the Dictionary card's own text was read too (31 lines): the selection's band and handles spoil the reading. This bears out ticket 07's plan to take the picture at the first click.

The apps were put back as they were before this session: Thorium in its Neutral theme at its old place (1824×1376 at 501,95 at this scaling), then Thorium, Acrobat and Foxit closed, as they had been; the Kindle app back on the book's cover and minimized.
