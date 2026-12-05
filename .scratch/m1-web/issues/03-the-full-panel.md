# 03: The full panel

**What to build:** the panel looks and behaves as approved in the popup design: the Expression lights up in the page and in the sentence repeated at the top of the panel, Persian reads right-to-left in Vazirmatn while English stays left-to-right, the panel follows the page's light or dark look, never takes focus, and closes cleanly. It also shows one line when no answer came or the tray app isn't running. Spec: [Milestone 1](../spec.md), section "The extension on the page"; design: `.scratch/v1/prototypes/popup-design.prototype.html`.

**Blocked by:** 01 First Lookup, end to end.

**Status:** resolved

- [x] While the panel is open, every HIGHLIGHT word is highlighted in the page, including the parts of a split Expression ("turned … down"), without changing the page's structure; the highlight stays while the page scrolls.
- [x] The reader's sentence is repeated at the top of the panel with the Expression highlighted.
- [x] The first view shows, in order: the pronunciation, the Expression and its kind, the sentence, the meaning, the Persian equivalents, the sentence in Persian. The kind is shown in Persian from the fixed table. (Changed the same day: the sentence and the sentence in Persian were taken out; see the last comment.)
- [x] Persian text is right-to-left and right-aligned in Vazirmatn (carried inside the extension); English text (the Expression, the sentence) is left-to-right and left-aligned, also inside a Persian panel. The panel's own labels are Persian.
- [x] The panel follows the page's light or dark look, and the page's styles can't change it.
- [x] The panel never takes the keyboard focus: scrolling and typing in the page keep working while it is open.
- [x] Esc, a click outside the panel, or the panel's ✕ closes it and clears the highlight.
- [x] When no answer arrives, the panel shows "Couldn't explain this, click to try again" (in the Explanation Language), and a click retries.
- [x] When the tray app can't be reached, the panel shows "The dictionary app isn't running. Open it from the Start menu." The extension doesn't start the app.

## Comments

**2026-12-05, built.** Tests: 97 in the tray app (seam 1; 10 new), 52 in a real browser (seam 2; 31 new). The look was also checked by eye on screenshots of a light page, a dark page and a page with heavy-handed styles.

### How it works

- **The tray app says where the Expression is and what its kind is called.** Two lines of the Explain reply carry one more field each: the HIGHLIGHT line has `spans`, the places of its words in the sentence as it was sent (`[[33,6],[43,4]]`), and the KIND line has `shown`, the kind in the Explanation Language. Both are worked out in the tray app, so the words lit up are the same places the Notebook stores, and one table of kind names (`KindLabels.cs`) will serve the panel and the Notebook window. What is saved is unchanged: the lines as the model wrote them.
- **The highlight in the page** is the browser's custom highlight: stretches of text painted over, with no element added or changed. The word finder remembers where each character of the sentence is in the page, so a place in the sentence can be found again across markup and the page source's line ends.
- **The panel** follows design D of the popup design: its name and the ✕, the pronunciation, the Expression and its kind, the sentence with the Expression lit up, the meaning, the equivalents, the sentence in Persian, and the saved line. Until the first line arrives it shows the pointed word, «در حال یافتن معنی…» and the sentence.
- **Vazirmatn** is in `extension/src/fonts/` with its licence (SIL Open Font License 1.1, version 33.0.3, the variable-weight file). The browser doesn't load a font named inside the panel's isolated styles, so the font is read from the extension's files as bytes and added to the page's fonts under a name of its own. A page that allows no fonts from outside still gets it. Until it is loaded, Persian shows in Tahoma.

### Decisions made while building

- **Light or dark is read from the text the reader clicked:** dark when that text is lighter than what is painted behind it. It goes by what is drawn, not by the PC's setting. A dark block on a light page (a footer, a code sample) therefore gives a dark panel.
- **The Esc that closes the panel is not passed on to the page,** so it doesn't also close something of the page's own.
- **A mouse press in the panel changes nothing in the page:** the focus and the page's selection stay. The cost: text in the panel can't be selected with the mouse.
- **A click inside an embedded frame closes the panel** like any click outside it. The extension can't see that click; it sees the window lose the focus to a frame the pointer is over.
- **Dragging the window's own scrollbar doesn't close the panel.** Not covered by a test: the test browser draws its scrollbar over the page.
- **The mouse wheel scrolls the page also when the pointer rests on the panel.**
- **Only "couldn't explain this" can be clicked to try again.** The lines about the tray app and the key can't: the reader has something to do first.
- **Persian wording:** «نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.» The kind names are in `KindLabels.cs`; they are Claude's wording, not yet seen by the user: فعل عبارتی، اصطلاح، ضرب‌المثل، عبارت ثابت، کلمه‌ی مرکب، عامیانه، طعنه، کم‌گویی، کلمه، معنای واقعی، نام، مخفف؛ محاوره‌ای، رسمی، بریتانیایی، آمریکایی; and nineteen language names. A label the table doesn't know is shown as the model wrote it.
- **The sentence in the panel is set in Georgia.** The design used Source Serif 4 with Georgia after it; only Vazirmatn is carried in the extension.
- **The "Realtime Dictionary" name at the top stays in English,** as in the approved design.

### Review (two reviewers, standards and spec)

No documented standard broken; all nine boxes met. Fixed: a click inside an embedded frame didn't close the panel; no test showed the highlight is really painted; a dash between English and Persian was drawn on the wrong side of the English; a page that changed its text after the click could stop the highlight with an error; a kind that came without its Persian read right-to-left; a few names.

Left as they are, on purpose:

- **When the HIGHLIGHT line can't be matched to the sentence** (the model writes "turn | down" for "turned … down"), only the pointed word is lit up. The same rule decides repeats (ticket 02).
- **A language the table doesn't know** gives a mixed kind such as «کلمه، Swedish».
- **For ticket 13:** when the Explanation Language can be English, the panel's own lines and their direction have to follow it; today they are Persian.
- **For ticket 04:** the places lit up for a repeat are the ones stored with the Lookup; an answer that replaces a rejected one may name other words.

### Changed after the user's try in Chrome (2026-12-05)

The user saw the panel and the yellow highlight in Chrome with the real Claude, and rejected two parts of the first view: the reader's sentence repeated in the panel, and that sentence in Persian. On their pages the sentence was often most of a paragraph. Decision: [ADR 0004](../../docs/adr/0004-a-lookup-explains-the-expression-only.md).

- **The panel** now shows the pronunciation, the Expression and its kind, the meaning, the equivalents and the saved line. While waiting it shows the pointed word and «در حال یافتن معنی…». The Expression is lit up in the page only.
- **The model is no longer asked for the sentence in Persian.** The instructions are version 3 (`system-prompt-v3.txt`): version 2 without the `IN THIS SENTENCE` line, its rule and its copies in the worked examples. Saved answers record `v3`. A model that writes the line anyway is not shown or saved; a Lookup saved before keeps the line in the Notebook, and the panel ignores it.
- **Not checked:** version 3 was not run on the Test Set, and no call to the real Claude was made with it before the user's next try.
- Tests after the change: 98 in the tray app, 52 in a real browser.
- **The user also asked why the panel can't be moved.** That is [15 Where the panel sits, and dragging it](15-panel-placement-and-dragging.md), not built yet.
