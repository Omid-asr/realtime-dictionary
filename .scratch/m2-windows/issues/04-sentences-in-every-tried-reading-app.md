# 04: The right sentence in every tried reading app, and the speed

**What to build:** a Lookup reads the right word and the right sentence in Acrobat, Foxit, the Kindle app and Thorium, on the pages that were hard in the capture test, and the panel comes about as fast as on a web page. This ticket takes the capture test's rules to every case it found, and the cases it left untested. Spec: [Milestone 2](../spec.md), "Reading the screen" and "Speed and timing", and stories 16 and 26–30.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [ ] **The Kindle app:** a two-column page gives the clicked column's sentence; a word broken across lines ("con-siderably") is joined.
- [ ] **Thorium:** a long sentence over several lines (7 in the capture test) comes whole.
- [ ] **Acrobat's small default print** (about 11.5 px) is read at ×3 without losing full stops, and the area is cropped to the clicked column, so that the panel comes within about 1 s of the click there and about 0.3 s elsewhere (plus the model's own time).
- [ ] **Foxit:** the toolbar and tab labels are never glued into the sentence.
- [ ] **A sentence cut by the window or the page edge** is taken as far as it is visible.
- [ ] **Dark and sepia pages** (the Kindle app's and Thorium's themes): light text on a dark page is read correctly.
- [ ] **A black or empty picture** (a window `PrintWindow` can't draw) is replaced by a grab of that part of the screen.
- [ ] **A second monitor, and another display scaling:** the word under the pointer is the one read.
- [ ] **A scanned page** gets a Lookup like any other.
- [ ] **Timing:** each Lookup in a reading app records the time from the hook's click to the panel showing the first words and the whole first view. The Overview's average time to the first view includes them.
- [ ] **Seam 1:** fixture pictures of the test book (public domain only) from each of the four apps, one per case above that a picture can hold, with the word and the sentence expected; and the timing saved on a Windows Lookup.
- [ ] Measured on the real apps and written into this ticket: the time of the picture, OCR and the first words per app, before and after the column crop.

## Hand checklist

For the agent, on the real programs:

- [ ] Each case above in the real app, the dark and sepia themes included.
- [ ] A sentence across a page break: what is taken, written into this ticket.
- [ ] Whether the panel covers the Kindle app's own selection menu after a double-click, written into this ticket (the double-click trigger comes in ticket 07; a plain double-click shows the menu).
- [ ] A second monitor, if one is at hand; otherwise left for the reader at step E4.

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
