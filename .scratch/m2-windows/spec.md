# Milestone 2: Lookups and Translations in the Windows reading apps

Status: ready-for-agent
Decisions: [Milestone 2: decisions before the spec](decisions.md) (settled with the user on 2026-12-07), the [Windows capture test](../v1/issues/08-windows-capture-test.md), and the Milestone 2 decisions in the Comments of [ticket 19](../m1-web/issues/19-translate-selected-text.md). This milestone builds on the [Milestone 1 spec](../m1-web/spec.md) and changes none of its decisions unless it says so.

## Problem Statement

The dictionary works only on web pages in Chrome and Edge. Most of the reader's long reading happens elsewhere: PDFs in Acrobat or Foxit, EPUB books in Thorium, Kindle books in the Kindle app, documents in Word, and papers opened in the browser's own PDF viewer, where the extension can't run. There the reader is back to leaving the text, typing the word into a dictionary or a chat, and getting a meaning that ignores the sentence. Nothing they look up there reaches the Notebook. A paragraph they want in Persian has to be copied into another program, and in a locked or scanned PDF, or a Kindle book whose copy limit is used up, it can't even be copied.

## Solution

The tray app from Milestone 1 now does the same in the Windows **reading apps**: Acrobat, Foxit, the Kindle app, Thorium and Word (tried and approved by hand), and a ready list of other well-known PDF and ebook readers (untried). The reader Ctrl+clicks a word, and **the same panel** opens beside the text with the meaning of the Expression in that sentence, while the reading app keeps its focus and its place. The app reads the word and its sentence off the screen (OCR), or, in Word, from Word's own text. Every Lookup is saved in the same Notebook, under the book's or document's title, or in **General** when the reading app gives no title.

A **Translation** works as on web pages: the reader selects text the usual way and Ctrl+clicks on the selection. Where the text can't be copied, the panel says so in one line, and the reader holds Ctrl and drags a box around the text, which the app reads off the screen and translates.

Every other program is left alone. The main window lists the Windows reading apps; the reader can turn any of them off, from the panel or in that list, and add another program they read in. The last ticket brings the same to PDFs opened inside Chrome and Edge.

The Meaning Engine, the Notebook, the cost limits, the settings and the panel are reused, not built again.

## User Stories

**Where the dictionary works** (decisions, section 1)

1. As a reader, I want to Ctrl+click a word in Acrobat, Foxit, the Kindle app, Thorium and Word and see its meaning in that sentence, so that I get meanings wherever I read on my PC, not only in the browser.
2. As a reader, I want the dictionary to work in other well-known PDF and ebook readers too, without my setting anything up, so that a PDF or ebook reader I happen to use gets Lookups if it can, even though nobody tried it.
3. As a reader, I want every program that isn't a reading app left alone, so that Ctrl+click, double-click and the rest keep their own meaning there (for example choosing several files in File Explorer).
4. As a reader, I want PowerPoint, Excel and Outlook left alone unless I add them, so that Ctrl+click keeps choosing several emails, cells or shapes.
5. As a reader, I want the browsers left to the extension, as today, so that nothing changes on web pages.
6. As a reader, I want a "Reading apps" section in the main window listing the Windows reading apps, the tried ones apart from the untried ones, each with a switch, so that I can see where the dictionary works and turn one off.
7. As a reader, I want to add another program I read in, chosen from the programs open at that moment, so that I am not limited to the ready list.
8. As a reader, I want to remove a program I added, so that the list holds only what I use.
9. As a reader, I want the panel's last line to be «در این برنامه خاموش شود» ("Turn off in this program") in a Windows reading app, so that I can turn the dictionary off there with one click, as I can on a site.
10. As a reader, I want nothing to start and nothing to be saved in a reading app I turned off, and its clicks and keys to reach it as usual, so that turning it off really gives the program back.
11. As a reader, I want the list of Windows reading apps to belong to this PC, so that another device's programs never mix in.
12. As a reader, I want Pause to stop the dictionary in the Windows reading apps too, so that one switch stops everything.

**Starting a Lookup in a reading app** (the [Windows capture test](../v1/issues/08-windows-capture-test.md))

13. As a reader, I want to point at a word and Ctrl+click, with nothing selected, so that a Lookup in a reading app is the same gesture as on a web page.
14. As a reader, I want the reading app never to see that Ctrl+click, so that no link opens, Word selects no sentence, and nothing in the app changes.
15. As a reader, I want the reading app to keep the keyboard focus, so that scrolling, page turning and typing keep working while the panel is open.
16. As a reader, I want the app to find the word and its whole sentence by itself, also across several lines, with a hyphen at a line end, and on a two-column page, so that the meaning fits what I am reading.
17. As a reader, I want Ctrl+click on a word in a link in Word to look the word up and not open the link, so that words in links work like any other word; I open a link with a right-click.
18. As a reader, I want the same for footnote links in Thorium and the Kindle app, so that every reading app behaves alike.
19. As a reader, I want Ctrl+click on empty space, a picture, a number or a symbol to do nothing and cost nothing, so that stray clicks are harmless.
20. As a reader, I want a word in the reading app's own toolbar or menu to be looked up like any other word, so that the app behaves as it does for words in buttons on a web page.
21. As a reader, I want double-click Lookups, when I have turned them on, to work in the reading apps too, with the app still selecting the word as usual, so that one hand is enough there as well.
22. As a reader, I want Dictionary Mode, when on, to start a Lookup after the pointer rests about 0.7 s on a word in a reading app, and nothing on empty space or over the panel, so that it works as on web pages.
23. As a reader, I want to press Ctrl twice to flip Dictionary Mode while a reading app is in front, with a short notice by the pointer, so that I can switch it without leaving the book.
24. As a reader, I want Ctrl used with another key or with the mouse wheel (zoom) to reach the reading app and never flip Dictionary Mode, so that my everyday shortcuts keep working.
25. As a reader, I want Word's words and sentences taken from Word's own text when Word gives them, so that they are exact, with no misread letters.
26. As a reader, I want the first words of the answer within about 1.5 s plus the time to read the screen (about 0.3 s, up to about 1 s for Acrobat's small print), so that a Lookup in a book is about as quick as on a web page.
27. As a reader, I want my mouse and keyboard to stay as quick as before in every program, so that the dictionary never makes the PC feel slow.
28. As a reader, I want Lookups to work in a book shown on a dark or sepia page, so that my reading theme doesn't matter.
29. As a reader, I want Lookups to work on a second monitor and at any display scaling, so that the panel and the highlight land where the text is.
30. As a reader, I want a Lookup on a scanned page to work too, since the app reads the screen, so that a scanned PDF is no different from any other.

**The panel in a reading app** (decisions, "The panel is the same panel")

31. As a reader, I want the same panel as on web pages (the same wording, right-to-left Persian, the Vazirmatn font, my text size, "Example and more", "Not this meaning?", "Saved to Notebook"), so that there is one panel to learn.
32. As a reader, I want the panel's own words in the Explanation Language, so that an English panel is English throughout in a reading app too.
33. As a reader, I want the panel never to take focus, never to show on the taskbar or in Alt+Tab, and its links to work without activating it, so that the reading app stays in front.
34. As a reader, I want the panel at the right edge when that misses the paragraph I clicked in, otherwise at the left edge, otherwise as a card just above or below the sentence, so that it never covers what I am reading (for example the right column of a wide Kindle page).
35. As a reader, I want to drag the panel anywhere, and have later panels in the reading apps open where I left it, so that it sits where it suits me.
36. As a reader, I want where I left the panel in the reading apps kept apart from where I left it in the browser, so that dragging it in one never moves it in the other.
37. As a reader, I want "Put the panel back" to put it back in both, so that one button undoes my dragging.
38. As a reader, I want a panel whose saved place is on a monitor that is no longer there to find its own place, so that it never opens out of sight.
39. As a reader, I want the Expression's words highlighted over the reading app while the panel is open, also when other words split it, so that I see exactly what is explained.
40. As a reader, I want the highlight cleared when I scroll or turn the page (the wheel, the arrows, Page Up and Page Down, Home, End, Space), and the panel kept open, so that no highlight floats over the wrong words.
41. As a reader, I want Esc, a click outside the panel or its ✕ to close it and clear the highlight, so that nothing stays on screen after a Lookup.
42. As a reader, I want Esc to close the panel without the reading app seeing it, and Esc to reach the app as usual when no panel is open, so that closing the panel never also closes my book's full screen or a dialog.
43. As a reader, I want a click outside the panel to reach the reading app as well as close the panel, so that I never have to click twice.
44. As a reader, I want the panel to follow Windows' light or dark look, so that it doesn't glare beside a dark reading app.
45. As a reader, I want the panel to close when I switch to another program, so that it never floats over something it doesn't belong to.
46. As a reader, I want a new Lookup or Translation to replace the open panel, so that there is only ever one.

**Saving: Reading Sources for books and documents** ([ADR 0002](../../docs/adr/0002-untitled-lookups-go-to-general.md))

47. As a reader, I want each Lookup saved under the title of the book or document I read it in, so that I can review one book's words together.
48. As a reader, I want the title taken from the window title in Acrobat, Foxit, Thorium and Word, and from the Kindle app itself, without the app's own name, so that the Reading Source is named by the book, not by the program.
49. As a reader, I want the same title read in two reading apps to be one Reading Source, so that one book is one book in my Notebook, whichever program I opened it in.
50. As a reader, I want a Lookup in a reading app that gives no title to go to General, with the app's name beside it, so that I am never asked to pick a book while reading.
51. As a reader, I want an untried reading app's window title used only when it plainly has the shape "<title> - <app>", so that a window title that isn't a book's name never becomes a Reading Source.
52. As a reader, I want the Notebook to show a book's Reading Source by its title alone (no website), and General's Lookups with the reading app's name beside each, so that I can tell where each came from.
53. As a reader, I want to move Lookups from General to a book I name, and have later Lookups in a book of that title join it, so that tidying once is enough.
54. As a reader, I want renaming a book's Reading Source to keep later Lookups in that book going to it, so that my name for it sticks.
55. As a reader, I want a book whose Reading Source I deleted to get it back, holding only the Lookups made from then on, so that deleting behaves as it does for a web page.
56. As a reader, I want a repeat (the same Expression in the same sentence) to be free in a reading app too, also when I first looked it up in another reading app or on a web page, so that looking twice never costs twice.
57. As a reader, I want every rule of Milestone 1 about saving (names not saved, `NO EXPLANATION` not saved, a Lookup saved when I close the panel early, Known cleared by a new Lookup) to hold in the reading apps, so that the Notebook works one way.

**Translation in a reading app** (decisions, section 2)

58. As a reader, I want to select text the usual way in a reading app, then Ctrl+click on the selection, and see its Persian Translation stream into the panel, so that Translation is the same gesture as on web pages.
59. As a reader, I want Ctrl+click on a word outside my selection to be a Lookup that leaves the selection alone, so that selecting never gets in the way of looking up.
60. As a reader, I want a selection of one word to be a Lookup of that word, so that a selected word behaves like a pointed one.
61. As a reader, I want my clipboard put back exactly as it was after the app copies my selection, and the putting back left out of the Win+V history, so that the app never loses what I had copied.
62. As a reader, I want the citation line the Kindle app adds to a copy left out of the Translation, so that only my selection is translated.
63. As a reader, I want my own coloured highlights in Kindle and Acrobat never taken for a selection, so that a Ctrl+click on a highlighted word stays a Lookup.
64. As a reader, I want Word's selection taken straight from Word, with no copy, so that my clipboard and Win+V history are never touched in Word.
65. As a reader, I want a Translation in a reading app to follow every rule of a Translation on a web page (the about 1,500-word limit, not saved, its cost counted, the $10 notice and the $20 stop, "Couldn't translate this, click to try again"), so that Translation works one way everywhere.
66. As a reader, I want a Translation selected in a reading app that isn't in front to work too, so that I don't have to click into the window first.

**Text that can't be copied** (decisions, section 4)

67. As a reader, I want the panel to tell me at once, in one line, when a Ctrl+click on my selection brings no text ("This text can't be copied. Hold Ctrl and drag a box around it."), so that I know what to do instead of wondering why nothing came.
68. As a reader, I want that line also when the copy brings only a picture (a scanned page, a picture in Word), so that every text that can't be copied gets the same help.
69. As a reader, I want to hold Ctrl and drag a box around text in a reading app, and see the box while I drag, so that I can show the app exactly which text I mean.
70. As a reader, I want the text in the box read off the screen and translated when I let go, its lines joined back into sentences and paragraphs as printed, so that a locked PDF, a scanned page or a Kindle book whose copy limit is used up can still be translated.
71. As a reader, I want one line in the panel when the box holds no text the app can read, so that I know to try again.
72. As a reader, I want the box to be only for Translation, so that a box never starts a Lookup.
73. As a reader, I want a box too small to be a drag treated as a Ctrl+click, so that a slightly shaky click still works.

**PDFs in Chrome and Edge** (decisions, section 5; the milestone's last ticket). Not built: on 2026-12-09 the reader said it isn't needed (ticket 11). A PDF is read in Foxit or Acrobat.

74. As a reader, I want Ctrl+click on a word in a PDF opened in Chrome's or Edge's own viewer to look it up, so that a paper I opened from a link is a reading place like any other.
75. As a reader, I want Translation, the "can't be copied" line and the box to work in such a PDF too, so that it gets everything a PDF reader gets.
76. As a reader, I want Lookups in such a PDF saved under the PDF's title with its website beside it, like a web page, so that I find them with the other pages of that site.
77. As a reader, I want a site turned off to cover its PDFs too, and the panel's last line there to be «در این سایت خاموش شود», so that the browser keeps one way to turn the dictionary off.
78. As a reader, I want everything else in the browser left to the extension, so that web pages behave exactly as before.

**Cost, limits and states**

79. As the owner, I want every Lookup and Translation from a reading app counted in the same month's total, with the same $10 notice and $20 stop, so that there is one budget.
80. As a reader, I want the panel's one-line states (the $20 stop, Anthropic's limit, no internet, a missing or rejected key, failed with "try again") in the reading apps too, so that I always know why no answer came.
81. As a reader, I want saved Lookups to keep showing their saved answer after the stop, in the reading apps too, so that I can still review.

**Setting up and the owner's view**

82. As a person installing the app from GitHub, I want the main window to tell me when Windows has no English text recognition installed, and how to add it, so that I am not left with a dictionary that silently does nothing in my reading apps.
83. As a person installing the app, I want nothing new to install and no administrator rights needed, so that the reading apps work on an ordinary PC.
84. As the owner, I want each Lookup from a reading app to record which reading app and which trigger it came from, so that I can see in the backup where Lookups come from.
85. As the owner, I want the time from the click to the first words and to the whole first view recorded for Lookups in reading apps too, so that slowness there shows up in the Overview's numbers.
86. As the owner, I want the Explain instructions unchanged in this milestone, so that the tested quality holds; sending a line or two of context, if OCR misreads turn out to hurt, comes only with a check I agree to.
87. As the owner, I want the panel's and the windows' new wording kept in the same per-language tables as the rest, never written as if Persian and English were the only two, so that more Explanation Languages can be added later.
88. As the owner, I want the repo to stay publishable, with test pictures showing only public-domain text, so that the project can go on GitHub.

## Implementation Decisions

### What is built where

- **Everything new for the Windows reading apps lives in the tray app.** It gains a **reading side**: the low-level hooks, the list of reading apps, reading the screen, Word's text, copies, the panel window, the highlight and the box. It calls the Meaning Engine and the Notebook **in-process**, through the same event streams the local API relays (Explain, Translate, More, Another meaning). The reading side opens no new local port.
- **The extension** changes in two ways only: its panel script becomes usable outside the extension (the reading side's panel window runs it), and, in the last ticket, it tells the tray app which browser windows show a PDF. Every existing extension test keeps passing.
- **One outer edge for Windows.** Every call the reading side makes into Windows goes through one interface, **the desktop**: the hooks' events in (with "let it through" or "swallow it" back), which window is under a point and which is in front (its program file, window title and place, and whether it is a browser), a picture of a window or of the screen, the clipboard and a copy into a window, Word's text through UI Automation, the Kindle app's book title through UI Automation, and the windows the reading side shows (the panel, the highlight, the box, the notice by the pointer). Text recognition (Windows' own OCR) sits behind a small interface of its own. This is the seam the tests use (see Testing Decisions).
- The tray app's target framework becomes a versioned Windows one, as Windows' OCR needs. No third-party library is expected; any one added must have a licence that allows a paid app (Milestone 1, story 120).

### Reading apps

- **A reading app is known by its program file** (the executable's name, compared without case), with a display name for the panel, the Notebook and the main window.
- **Three groups, one list:**
  - **Tried:** Acrobat (both the 64-bit and the older 32-bit program), Foxit PDF Reader, the Kindle app, Thorium, Word.
  - **Not tried (the ready list):** well-known PDF and ebook readers, starting with SumatraPDF, PDF-XChange Editor and Viewer, Nitro PDF Pro, Okular, Drawboard PDF, Xodo, PDFelement, calibre's E-book viewer, Adobe Digital Editions, Kobo Desktop and Readest. The ticket confirms each program file name. They are tried as they are: they may work well, partly, or not at all.
  - **Added by the reader:** any program chosen from the programs that have a window open at that moment, except the tray app itself and Chrome and Edge (the extension serves those). PowerPoint, Excel and Outlook are not on the ready list; the reader can add them like any program.
- **Each reading app is on unless the reader turns it off**, from the panel's last line or with its switch in the main window. A program the reader added can be removed.
- **The list belongs to this PC.** The switches and the added programs are settings of this device in the Notebook's existing settings record, unlike the sites turned off, which belong to the reader. No new table.
- **The hook's question, "is this a reading app that is on?", is answered at once** from a cache by process, filled off the hook's thread and refreshed when the list changes. A window the cache has not seen yet is let through until it has.
- **Browsers:** a click in Chrome or Edge is always let through (the extension handles it), except in a window that shows a PDF the extension reported (see "PDFs in Chrome and Edge").
- **A reading app running as administrator** can't be acted in by the tray app (Windows forbids it). The reading side lets everything through there.

### The hooks

- **A low-level mouse hook and a low-level keyboard hook,** installed by the tray app, run on a thread of their own with its own message loop. The hook procedures only decide and hand work to other threads; they never wait for OCR, UI Automation, the clipboard or the Meaning Engine.
- **What is swallowed, only over a reading app that is on, while not paused:**
  - **Ctrl with the left button:** the press and its release, always. The app decides on release what it was: a click (Lookup or Translation) or a drag (the box). This means a Ctrl+click on empty space in a reading app is swallowed too and does nothing, unlike on a web page, where such a click reaches the page (the swallowing has to be decided at the press, before the screen is read).
  - **Esc,** only while the panel is open, or while a box is dragged (it cancels the box; its repeats and its release go with it).
  - Nothing else. A double-click, a plain click, the wheel, Ctrl with any key and Ctrl with the wheel always reach the reading app.
- **Ctrl+drag versus Ctrl+click:** a press let go more than a few pixels from where it was pressed is a box; otherwise it is a click. The box's outline shows while the pointer is that far, so what the reader sees on release is what it is (ticket 10).
- **Ctrl twice** (two presses and releases of Ctrl alone within the system's double-click time, no other key, button or wheel in between) flips Dictionary Mode while a reading app that is on is in front, and shows a short notice by the pointer for a moment, in the Explanation Language, with the same wording as the page's notice.
- **Double-click** (when the reader turned it on): the app grabs the window at the **first** click and reads it only if a second click follows within the system's double-click time and distance. Grabbing first keeps the reading app's selection colour out of the picture (it made OCR misread 3 words of 8 in Foxit). The reading app still gets both clicks and selects the word.
- **Dictionary Mode** (when on): after the pointer moves and then rests about 0.7 s over a reading app that is on (in front or not), the app reads the screen there. A word under the pointer starts a Lookup; empty space does nothing. Not again on the same word, and never while the pointer is over the panel.
- **Scrolling and page turning** (the wheel; the arrows, Page Up, Page Down, Home, End and Space while a reading app is in front) clear the highlight and leave the panel open. They always reach the reading app.

### What a Ctrl+click means

At the release of a Ctrl+click in a reading app that is on:

1. **Word, through UI Automation:** if Word gives its text, the app asks Word for the selection. If the click falls inside a selection of more than one word, it is a **Translation** of the selection's text. Otherwise it is a **Lookup** of the word at the point, in its sentence, both from Word's text. If Word gives no text at the point (a picture, a text box Word doesn't expose), the app goes on as below.
2. **Elsewhere, by the picture:** the app reads the window grabbed at the press. If the clicked word sits on a **selection colour** (unlike the page's own background around it) **and** the hook saw the reader make a selection in that window since their last plain click (a drag, a double- or triple-click, Shift with a click, or Shift with the arrow keys), the app sends a **copy** (below):
   - the copy holds more than one word: a **Translation** of the copied text;
   - it holds one word: a **Lookup** of the word under the point;
   - it holds no text (refused, or only a picture): the panel opens with the one line **"This text can't be copied. Hold Ctrl and drag a box around it."** and nothing else.
   Without both signs (no selection colour, or a colour with no selection seen, as with the reader's own highlights in Kindle and Acrobat), it is a **Lookup** of the word under the point, and nothing is copied.
3. **No word under the point** (empty space, a picture, a number, a symbol, no Latin letter): nothing happens.

The selection-colour rule and the selection signs are settled per tried reading app in the hands-on test of the ticket that builds them; the ticket records what each app needed.

### Reading the screen (the capture test's rules)

- **The picture:** `PrintWindow` with full content (it works for windows drawn by Chromium and WebView2). If the picture comes back black or empty, the app grabs that part of the screen instead.
- **Text recognition:** Windows' own OCR, in English (en-GB, else en-US, else any English language installed). When none is installed, the reading side does nothing, and the main window's Reading apps section says how to add English text recognition in Windows' settings.
- **The area:** a band of ±320 pixels around the pointer, cropped to the clicked column when the layout shows one (and above and below where the text ends at a wide blank stretch; ticket 04). Enlarged ×3 below 15 pixels of text height, ×2 below 20, ×1 above: the height text recognition last read in that window, or on a window's first click, the height of the ink of the lines near the pointer (ticket 04).
- **The word:** the OCR word whose box holds the point. It follows the extension's rule: at least one Latin letter; apostrophes and hyphens inside belong to it; letters mixed with digits count; web and email addresses are skipped.
- **The sentence:** join line-end hyphens ("con-siderably"; a compound keeps its hyphen, "well-remembered"), join OCR lines that are pieces of one printed line, and stop at a paragraph or heading break (a line pitch more than 1.2 times the usual), a change of text size (a line's height and the width of its characters both differ by more than 30%: text recognition reads some lines of the same print shorter; a line of fewer than 4 characters only when it is the taller, so "me." alone on a last line stays; ticket 04), or a full stop (except after abbreviations and initials). A sentence cut by the window or the page edge is taken as far as it is visible.
- **Dark and sepia pages:** read as they are: Windows' OCR read light text on a dark page word for word as the light page, so no inversion is needed (ticket 04). Checked in the hands-on test.
- **Misreads:** a word Windows' own spell checker doesn't know is tried with the letters OCR is known to confuse ("Gennan" for "German", "trom" for "from"), and the first try it knows is taken (ticket 04, after the reader's try in Acrobat). Misreads it can't cure reach the model as they are.
- **What goes to the Meaning Engine is unchanged** (see "Requests and the Meaning Engine"): the marked sentence and the Explanation Language only.

### Word

- **UI Automation's text pattern first:** the range at the point, expanded to the word, and to the paragraph, which the app splits into sentences with the same rules as the extension; and the selection. Word's window title gives the document's name.
- **OCR when Word gives no text** at the point.
- In Word, Ctrl+click on a link looks the word up and the link does not open (decisions, section 3). Ctrl+click in Word also selects a sentence of its own accord; that is swallowed too.

### Copies and the clipboard

- **A copy** is a simulated Ctrl+C into the reading app, once the reader's own Ctrl is up (or the keys sent account for it), as ticket 19 decided. The reading app must be in front; when the reader Ctrl+clicked a reading app that isn't, the app brings it to the front first, as a plain click would.
- **Before the copy** the app saves everything on the clipboard; **after it** (whatever came), the app puts it back, marked so that Windows leaves the putting back out of the Win+V history and the cloud clipboard. The reading app's own copy still makes one Win+V entry when the history is on: a known cost, accepted by the user.
- **"Nothing came"** is judged by the clipboard's sequence number not changing within a short wait, or the new contents holding no text.
- **The Kindle app** counts copies against a book's copy limit and adds a citation line to a copy, which names its "Kindle Edition"; the app takes that line off before translating. A refused copy there gives the "can't be copied" line. Once a highlight colour has been chosen, the Kindle app turns every selection of more than one word into a highlight, so a Ctrl+click on it copies nothing: a passage there is translated through the box (ticket 15), which uses none of the copy limit.
- **Word** is never copied from: its selection comes through UI Automation.

### The box

- **Hold Ctrl and drag** in a reading app that is on: a thin outline follows the pointer in a click-through, topmost window that never takes focus. On release, the app reads the box's part of the window (the same picture and OCR, enlarged as the text height needs), joins its lines into sentences and paragraphs with the rules above, and starts a **Translation** of that text. A box with no text the app can read gets one line in the panel ("No text found in this box."). Esc while dragging cancels the box.
- The box is for **Translation only**, in Windows reading apps and in PDFs in the browser (Claude's choice: such a PDF is read like a reading app).

### Titles and Reading Sources

- **Where the title comes from:**
  - Acrobat, Foxit, Thorium and Word: the window title, without the app's own part (for example "Thorium - <title>", "<title> - Word", Acrobat's " - Adobe Acrobat …"). Foxit's window title follows the active tab.
  - The Kindle app: UI Automation (the book's Document element); its window title is only "Kindle".
  - An untried reading app, or one the reader added: the window title only where it plainly has the shape "<title> - <app>" (the part after the last " - " matches the program's name). Otherwise none.
  - No title: the Lookup goes to **General**, and the Lookup keeps the reading app's display name (ADR 0002).
- **A book's identity is its title, across reading apps** (the open question of the decisions, settled here): one book or document is one Reading Source, whichever app it was read in. Titles are compared trimmed, with runs of spaces made one, case ignored and one kind of quote, as the Notebook already compares Expressions for Known.
- **The Notebook's file changes** (a new file version; the tables stay a lasting format): the Reading Source record gets a new column, a book's **title key** (unique, empty for web pages and General). A web page keeps its identity by address, as now.
  - A Reading Source the reader makes by hand in the Notebook (moving Lookups out of General) gets the title key of its name, so the same book's title from a reading app later joins it. When a Reading Source already holds that key, the moved Lookups go to it instead of a second source of the same name.
  - Renaming a book's Reading Source keeps its title key.
  - A book whose Reading Source the reader deleted gets it back, holding only new Lookups, as a web page's does.
- **The Lookup's reading app** holds the display name of the Windows reading app (or "Chrome" or "Edge" for a PDF in the browser). Its trigger holds the same three values as on web pages.
- **The Notebook's rows carry the reading app**, and the Notebook shows it beside each Lookup in General. A book's Reading Source has no website and is shown by its title alone, under a heading of its own, as a Reading Source named by hand already is.
- **Repeats** follow Milestone 1's rule (the same sentence after trimming and making quotes uniform, the same Explanation Language, the pointed word among the HIGHLIGHT words), whatever the reading app or the browser.

### Requests and the Meaning Engine

- **"Where it was read" becomes one of two kinds:** a web page (address, title, website, browser), as now; or a Windows reading app (its display name, and the title it gave, if any). Explain and Translate take either. The extension's door still accepts only a web page, checked as strictly as now.
- **A Windows Lookup's request** carries the pointed word and where it sits in the sentence, the sentence, a little text before and after (kept, as on the web, though it doesn't reach the model), the title, the reading app and the trigger. It goes through the same Explain stream: repeats, names, `NO EXPLANATION`, the long-sentence rules, More, Another meaning, saving when the panel closes early, and the format guards are all unchanged.
- **A Windows Translation's request** carries the text and the title; the title goes to the model in place of the page's title. The 1,500-word and 15,000-character limit, the instructions, the cost and `saved: false` are unchanged.
- **The Explain instructions do not change.** What reaches the model stays the Explanation Language and the marked sentence. OCR misreads ("betyl" for "beryl") reach it as they are, but for those Windows' spell checker can cure (see "Reading the screen"). If the hands-on test shows them hurting answers, Claude suggests sending a line or two of context with a check of its cost and quality, and the user decides (the Quality bar).
- **Before every model call** the same checks run: Pause, the reading app turned off (or, for a PDF in the browser, the site turned off), the $20 stop, the key.

### The panel window

- **The same panel:** a topmost window that is never activated (`WS_EX_NOACTIVATE`, and `MA_NOACTIVATE` on a click), not on the taskbar or in Alt+Tab, hosting a web view (WebView2) with a page the tray app serves. The page runs the extension's own panel script and placement rule, so the wording, right-to-left Persian, the Vazirmatn font, the text size, the links and the placement are not built twice.
  - **Verify first** (the first ticket): a WebView2 window that a click never activates; WebView2 draws in another process. If it can't be kept from taking focus, the fallback is a native WinForms panel with the same lines and the same wording tables.
- **Between the reading side and the panel's page,** messages in both directions:
  - to the page: open (a Lookup, with its sentence as read; a Translation; or one line), the Explanation Language, the text size, the light or dark look, and, unless the reader has placed the panel, the size of the part of the reading app's window on its monitor and where the clicked column, sentence and word are in it, in its CSS pixels; then the same events the local API streams (start, labelled lines, end, notice); placed (the reader dragged the panel and left it where it is); close.
  - from the page: More, Another meaning, try again, turn off (in this program, or on this site for a PDF in the browser), ✕, a press on no button that may become a drag (the tray app's hooks then move the window with the pointer and keep where it is let go, in screen pixels), what of the sentence to light up (the places the page would light up in a web page, as [start, length]; none takes the highlight away), and how big the panel is and, unless the reader placed it, where in the reading app's window it goes.
- **Placement:** the browser's rule, in screen terms: a full-height panel at the right edge of the reading app's window if it misses the clicked paragraph's column; otherwise at the left edge; otherwise a card just above or below the sentence. A card stays where it opened when the reader scrolls (it can't follow the text).
- **Dragged place:** kept as a setting of this PC, in screen pixels, apart from the browser's place in page pixels. A saved place that no monitor shows any more is ignored. "Put the panel back" forgets both.
- **Closing:** Esc (swallowed), a plain click outside the panel (it reaches the window clicked), ✕, a new Lookup or Translation (replaces it), the reading app's window closing or being minimized, and another program coming to the front.
- **The look:** the panel follows Windows' light or dark setting for apps.
- **The last line:** «در این برنامه خاموش شود» / "Turn off in this program" in a Windows reading app; «در این سایت خاموش شود» / "Turn off on this site" in a PDF in the browser. After turning off, the panel closes.

### The highlight

- **A transparent, click-through, topmost window that never takes focus,** drawn over the OCR boxes of the HIGHLIGHT words (from Word's text ranges in Word), so a split Expression lights up in parts. Cleared by the wheel, the paging keys, closing the panel, a new Lookup, and the reading app's window moving or changing size.

### PDFs in Chrome and Edge (the last ticket)

Not built: on 2026-12-09 the reader said it isn't needed (ticket 11). What follows is kept as it was settled.

- **The extension tells the tray app**, through a new local API operation from the extension, for each of its browser windows whose active tab shows a PDF in the browser's own viewer: the window's place on the screen, the tab's title and the PDF's address. It sends again whenever that changes (a tab switched, a window moved, the PDF closed), and "none" when no window shows one.
- **The tray app treats a browser window as a reading app only while it matches such a report.** There it does what it does in any reading app (the picture, OCR, Ctrl+click, double-click, Dictionary Mode, Ctrl twice, copies, the box), with "where it was read" a **web page**: the PDF's address, the tab's title, its website and the browser. Its Lookups are saved under the PDF's title with its website beside it, identified by its address like a web page.
- **Sites turned off and Pause** decide, as for a web page. The Windows reading-app switches do not apply to the browsers.
- If `PrintWindow` gives a black picture of the browser, the app grabs the screen instead.

### Settings and the main window

- **New settings of this PC:** the reading apps' switches and the programs the reader added; where the panel was left in the reading apps.
- **A new section in the main window's side list, "Reading apps" («برنامه‌های خواندن»),** after "Sites turned off". It lists the tried reading apps, then the untried ones, then the programs the reader added, each with a switch, and "Add a program" («افزودن برنامه»), which lists the programs with a window open now. The section also holds the line about English text recognition when it is missing.
- **The Lookup section's line** that Ctrl+click is always on now says it works in the reading apps too.
- **The Overview's average time to the first view** includes Lookups in the reading apps. The small window and the tray menu don't change.

### Speed and timing

- **Target:** first words about 1.5 s after the click, plus the screen reading: about 0.3 s, up to about 1 s for Acrobat's small print at ×3 until the column crop is in.
- **Timing report:** the reading side measures from the hook's click to the panel showing the first words and the whole first view, and records them on the Lookup as the extension's timing report does.

### Wording

New lines, each in Persian and English, in the same per-language tables as the rest (so a later Explanation Language adds a column, not a rewrite):

- «در این برنامه خاموش شود» / "Turn off in this program" (decided with the user)
- «این متن کپی نمی‌شود. کلید Ctrl را نگه دارید و دور آن کادری بکشید.» / "This text can't be copied. Hold Ctrl and drag a box around it." (the English is the user's; the Persian is Claude's wording)
- «در این کادر متنی پیدا نشد.» / "No text found in this box." (Claude's wording)
- «برنامه‌های خواندن» / "Reading apps"; «افزودن برنامه» / "Add a program"; «امتحان‌شده» / "Tried"; «امتحان‌نشده» / "Not tried"; «افزوده‌ی شما» / "Added by you" (Claude's wording)
- The line about missing English text recognition, written in the ticket that builds it.

The text read stays English, so "the text is English" may stay in the capture code (the OCR language, the rule for what counts as a word).

### Installing

- Unchanged: one self-contained program in the user's programs folder, starting at sign-in through the per-user Run key. Nothing new to install, no administrator rights. Windows' OCR comes with Windows; English is checked as above.

## Testing Decisions

A good test checks what the reader would see, what reaches the reading app, or what ends up saved, through a public door of the program, never how the inside is arranged.

**Seam 1: the tray app under test, now with a fake desktop** (extends the existing seam). The tests already start the tray app's server in memory with a temporary Notebook file, a clock the test controls and a fake Claude. They now also start the reading side against a **fake desktop** in place of the desktop interface: the test plays the hooks' events (mouse and keys, with their times) and reads back which were swallowed; it says which window is under a point and in front (program file, window title, place, browser or not); it serves fixture pictures for a window or the screen; it plays the clipboard and what a copy puts there (text, a picture, nothing); it answers for Word's and the Kindle app's UI Automation; and it records what the panel's page is sent and where the reading side's windows are put, and plays the page's messages back (More, ✕, the panel dragged, turn off). Windows' own OCR stays real, run on the fixture pictures, since the word and sentence rules depend on it. Everything between is real. Through this door the tests cover:

- **Where it works:** a reading app that is on (swallowed, a Lookup), one turned off, an unlisted program, a browser window, a program the reader added, Pause, the panel's "Turn off in this program" (the switch saved for this PC, later clicks let through), a reading app running as administrator.
- **The hooks:** Ctrl+click swallowed at the press and the release; a plain click, double-click, the wheel and Ctrl+key let through; Esc swallowed only with a panel open; Ctrl twice flipping Dictionary Mode (and not after Ctrl+C or Ctrl+wheel); the double-click grab taken at the first click; Dictionary Mode's 0.7 s rest (not on empty space, not twice on one word, not over the panel); a Ctrl+drag making a box and a tiny drag counting as a click.
- **Lookup or Translation:** Word's selection (inside, outside, one word); elsewhere the selection colour with a selection seen, a coloured highlight with none seen, a copy of several words, of one word, of nothing, of a picture; the clipboard put back each time and its putting back marked to stay out of the history; the Kindle citation line taken off; a reading app not in front brought to the front before a copy.
- **Reading the screen:** the word and the sentence from fixture pictures of each tried reading app (a two-column Kindle page, a hyphen at a line end, a 7-line Thorium sentence, Acrobat's small print, Foxit's toolbar not glued on, a dark page, a sentence cut at the edge), and nothing for a click on empty space.
- **Titles and the Notebook's file:** each tried app's title; the "<title> - <app>" rule for an untried app; General with the app's name; one Reading Source for one title across two apps; the title key in the file; a Reading Source named by hand joined by a later Lookup; rename keeps the key; a deleted book's source coming back; a repeat across a reading app and a web page; an old Notebook file brought up to the new version with its data intact.
- **The panel's messages:** a Lookup's events in order, More and Another meaning from the page's links, try again, the one-line notices (the $20 stop, no internet, "can't be copied", "no text in this box", too long), the placement asked for (right, left, card) and a dragged place kept and used, a saved place off every monitor ignored, "Put the panel back", the panel closed by Esc, a click outside, another program in front.
- **The highlight's boxes** for a split Expression, and their clearing on the wheel and the paging keys.
- **Timing and the ledger:** the timing recorded on a Windows Lookup; a Translation's call in the ledger; the $20 stop and repeats still free.
- **PDFs in the browser:** a browser window matching a report is a reading app with a web page's "where it was read", saved by address under the PDF's title, the site turned off respected; without a report, a click in the browser is let through.

**Seam 2: the extension in a real browser** (the existing seam). The tests load the unpacked extension into a browser driven by the test tool, with the fake tray app. They now also cover:

- **The panel's page for the Windows panel:** the page the tray app serves, loaded in the same browser test tool with the reading side's messages played by the test (the web view's message channel stood in for). It shows a Lookup and a Translation as they stream, right to left in the panel's font, the new last line and the new one-line notices in both languages; its links, ✕ and dragging send the right messages; it asks for the placement the rule gives.
- **The PDF report** (last ticket): opening a PDF fixture in the browser's viewer sends its window place, title and address to the fake tray app; switching to a web page tab, moving the window and closing the PDF send the change.
- **Everything else:** every existing extension test still passes in Chromium and Edge, since the panel script changed to run in both places.

**Not automated, checked by Claude itself on the real programs** (driving them with sent input and screenshots where it can; the user only at step E4): the real hooks with each tried reading app; the panel window never taking focus (the first thing to verify); `PrintWindow` on the Kindle app, Thorium and a PDF in Chrome; real copies and the clipboard put back, with Win+V history on; Word's UI Automation on a real document with a link; the selection colour and the reader's own highlights in each app; the box; the highlight's place; a second monitor and a different scaling; dark and sepia themes; a sentence across a page break; whether the panel covers the Kindle app's own selection menu after a double-click; that the global keyboard hook isn't stopped by the PC's security software.

**The paid test** (the real Claude) stays as it is, skipped unless asked. No quality test of Translations (the user's decision). The Explain instructions don't change, so the Test Set isn't re-run.

**Prior art:** the tray tests' harness (the tray app under test, the fake Claude and the fake other companies, reading the Notebook's file), the extension's browser tests and their fake tray app, and the capture test's prototype, whose self-test checked word and sentence capture from screenshots without the mouse, and whose probe reported what each reading app exposes. Fixture pictures are made from the test book (public domain) in each tried reading app; no copyrighted book page is committed.

## Out of Scope

- **More Explanation Languages** (about ten, chosen on 2026-12-07 as a later development opportunity, step G1). This milestone only keeps the wording tables open to them.
- **Reading text in languages other than English.**
- **Changing the Explain instructions,** including sending context with the sentence, unless the hands-on test shows a need and the user agrees to a check.
- **PowerPoint, Excel and Outlook on the ready list,** and anything special for them; the reader can add them as plain programs.
- **Guards for programs that aren't reading apps** (a built-in off list, letting clicks on list items through, double-click only in some programs): discussed for "every program" and dropped.
- **A box for Lookups,** a right-click menu entry, a hotkey.
- **Kindle for Web.** It stays the fallback only if a future Kindle app blocks screen capture.
- **The highlight or a card following the text on scroll:** the highlight is cleared and the card stays.
- **Reading apps running as administrator.**
- **Browsers other than Chrome and Edge** as browsers; such a program can only be added as a plain program.
- **Other systems** (macOS, Linux), the phone, syncing, a hosted backend, user accounts, payments, app stores, an installer package, code signing and automatic updates: later milestones.

## Further Notes

**Choices made while writing this spec** (not settled with the user; each is easy to change):

- One book is one Reading Source across reading apps, by its title (the decisions left this to the spec). A Reading Source named by hand joins the same title later; renaming keeps the key.
- The reading side calls the Meaning Engine in-process, not over the local API.
- A Ctrl+click in a reading app is swallowed at the press, so a Ctrl+click on empty space there does nothing, where on a web page it reaches the page. In Word this also swallows Word's own Ctrl+click sentence selection.
- A selection colour counts only with a sign that the reader made a selection in that window; the hands-on test settles it per app.
- For a Translation in a reading app that isn't in front, the app brings it to the front before the copy.
- The box works in PDFs in the browser too.
- A PDF in the browser follows the sites turned off and gets "Turn off on this site".
- The panel follows Windows' light or dark setting, closes when another program comes to the front, and a card stays put on scroll.
- "Put the panel back" puts back both places.
- The Reading apps section lists tried, untried and added programs, and the ready list starts with the readers named above.
- The Persian of the new lines, and the line about missing English text recognition.

**To verify first** (the first tickets): a WebView2 window that a click never activates (else the native panel); that a .NET program with global hooks isn't stopped by the PC's security software; the program file names of the five tried apps on this PC (the Kindle app is a packaged WinUI 3 app); that the hook thread answers well inside Windows' time limit for low-level hooks.

**Re-test after big updates** of the Kindle app and Acrobat (the capture test's advice): both change often, and the Kindle app may one day block capture.

**Expected numbers:** the cost per Lookup and per Translation is as on web pages (about $0.0032 per first view); reading the screen adds no cost. The time to the first words is the web page's plus about 0.3 s.
