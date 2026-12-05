# Notebook model

Type: grilling
Status: resolved
Blocked by: 01, 02
Map: [Realtime Dictionary v1](../map.md)

## Question

How does the Notebook save and group lookups?

- What a Reading Source is (book, PDF, web page, article, whole website?), and how its name is found on each platform: exact page title in the browser, the cleaned-up window title on Windows (Acrobat, Foxit, Thorium), and an Active Source the user picks when no title arrives (the Kindle app on Windows, and Android).
- What each saved Lookup holds: the Expression, the sentence, the Explanation, the Explanation Language, any Examples opened, the time, and where in the source.
- Duplicates: the same Expression looked up twice, in the same or a different source.
- Reviewing: where on the PC the Notebook is opened, and how it is grouped, sorted and searched.
- Export: CSV and/or Anki.
- What it needs now so it can sync between PC and phone in part 3 without converting old lookups.

Hard to change once data exists: likely an ADR.

Phone facts that bear on the Reading Source: [Check the phone: selection menu, Share and pointing](09-check-phone-selection-menu.md). On the phone, Kindle and ReadEra are read by OCR, which brings no title. Kindle's Share text carries the full title, the author and a short Amazon link to the exact book.

## Comments

**2026-12-04, from [Quality bar](12-quality-bar.md):** each saved Lookup also needs:
- a **Flag** («جواب خوب نبود») the user can set while reviewing, with an optional short note;
- the **rejected** mark from «معنی دیگری؟» (already in the Explanation contract);
- its **cost** and its **time to answer**, so the app's window can show the month's totals.

Flagged and rejected Lookups are later copied into the Test Set, so they must be easy to find and export.

**2026-12-04, grilling session (running notes; the Answer comes at the end):**
- Q1, Reading Source on the web: **one web page = one Reading Source**, named by the page title, with the website shown beside it so all pages of one site can be seen together. A book or document is one Reading Source however many chapters it has. (Glossary: added **Reading Source**.)
- Q2, duplicates: the same Expression in **another sentence** makes a new Lookup, grouped under that Expression in the Notebook. The **exact same Expression in the same sentence** again makes no new Lookup and no model call: the saved answer shows at once, free, and the Lookup's repeat count and time go up ("seen 3 times"), so the Expressions the user keeps returning to stand out.
- Q3, no title (the Kindle app on Windows, Kindle and ReadEra on the phone): the user's idea. Every untitled Lookup goes straight to one shared Reading Source, **General**, with no question and no "Saved in" line in the panel. Each Lookup keeps the app's name (Kindle, ReadEra) beside it. In the Notebook the user may later move Lookups from General to a named book; it is optional. This **replaces the Active Source** (nothing is picked while reading). The Notebook can rename a Reading Source and move Lookups between sources.
- Q4, review: the main view lists all Lookups, newest first; each row shows the Expression, its sentence with the Expression in bold, and the short Persian meaning; a click opens the full Explanation as shown in the panel, plus the More part if it was opened. Two other orders: by Reading Source, and by Expression A–Z. One search box over the English Expression, the sentence and the Persian. Filters: Flagged, rejected, General. More can be added after a few weeks of use.
- Q5, marks: one mark only, **Known** («بلدم»), set on an Expression with one click. It takes the Expression off the main list without deleting it; a filter shows Known ones again. No learning stages, no tags (Reading Sources and search do their job). Claude's assumption, told to the user: a new Lookup of a Known Expression clears the mark, since looking it up again means it isn't learned. (Glossary: added **Known**.)
- Q6, export: two kinds. **For Anki:** a file Anki imports directly, one card per Lookup. Front: the sentence with the Expression in bold. Back: pronunciation, the Expression, the meaning, the Persian equivalents, the sentence in Persian, and the Reading Source. Each export takes only Lookups not yet sent to Anki, so no card is made twice. **Full backup:** everything in one file that also opens in Excel, so the data is never locked in the app.
- Q7, delete and pause: delete one Lookup, several selected, or a whole Reading Source at once, after one confirmation. Deleted Lookups' cost stays in the month's total (the money was spent). No separate "pause saving" switch: the existing "off on this site" setting covers private reading, and anything unwanted can be deleted.
- Q8, back to the text: **no.** The user's rule: the Notebook exists only to keep new Expressions so the user can learn them; going back to re-read the text is not its job, and the app is not for reviewing documents read. So no link back to the page and no page numbers. (Claude keeps a web page's address behind the scenes only as the page's identity, so two articles with the same title don't merge.)
- Q9, where the Notebook opens on the PC: the user's design. The app has one **main window** that hides in the system tray; clicking or double-clicking the tray icon opens it. The main window has an option that opens the Notebook. The Notebook is not the main window's first page. (What else the main window holds belongs to the Settings fog.) The user also defined the Notebook's purpose: **an archive for reviewing the Expressions the user had trouble with.** (Glossary: Notebook reworded.)
**2026-12-05, refined by [Main window and settings](20-main-window-and-settings.md):** the Notebook is a **section inside the main window** (second in its side list, labelled «دفترچه‌ی کلمه‌ها»), not a separate window. The small window by the clock has a button that opens the main window on that section. Everything else below stands.

## Answer

Settled with the user in a grilling session (2026-12-04). The user's rule: **the Notebook is an archive for reviewing the Expressions the user had trouble with.** It keeps new words so they can be learned; it is not a way back into the texts read, and the app is not for reviewing documents.

**Reading Source**
- **A web page is one Reading Source** (one article), named by the page title, with its website shown beside it so all pages of one site can be seen together. A book or document (PDF, EPUB, Kindle book) is one Reading Source however many chapters it has.
- Where the title comes from: the page title in Chrome and Edge; the reader's cleaned-up window title in Acrobat, Foxit and Thorium.
- **No title** (the Kindle app on Windows, Kindle and ReadEra on the phone, all read by OCR): the Lookup goes straight to **General**, one shared Reading Source, with the app's name beside it. Nothing is asked and nothing extra appears in the panel. This **replaces the Active Source** ([ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md)).
- In the Notebook the user can rename a Reading Source and move Lookups between sources (for example from General to a named book). Optional.
- **No way back to the text:** no link to the page and no page numbers. A web page's address is kept only behind the scenes, as the page's identity, so two articles with the same title stay apart.

**Duplicates**
- The same Expression in **another sentence** is a new Lookup, grouped under that Expression in the Notebook.
- The **same Expression in the same sentence** again is a repeat: no model call, no new Lookup. The saved answer shows at once, free, and the Lookup's repeat count goes up ("seen 3 times").

**Reviewing**
- **Where:** the app has one main window that hides in the system tray; clicking or double-clicking the tray icon opens it, and an option inside it opens the Notebook. The Notebook is not the main window's first page.
- **Main list:** all Lookups, newest first. Each row: the Expression, its sentence with the Expression in bold, and the short Persian meaning. A click opens the full Explanation as the panel showed it, plus More if it was opened.
- **Other orders:** by Reading Source, and by Expression A–Z.
- **Search:** one box, over the English Expression, the sentence and the Persian.
- **Filters:** Flagged, rejected, General, Known.
- **Known** («بلدم»): one click on an Expression takes it off the main list without deleting it. A new Lookup of that Expression clears the mark. No learning stages, no tags.
- The **Flag** («جواب خوب نبود») with its optional note is set here (from "Quality bar").
- More can be added after a few weeks of use.

**Export**
- **For Anki:** a file Anki imports directly, one card per Lookup. Front: the sentence with the Expression in bold. Back: pronunciation, the Expression, the meaning, the Persian equivalents, the sentence in Persian, and the Reading Source. Each export takes only Lookups not yet sent to Anki, so no card is made twice.
- **Full backup:** everything, in one file that also opens in Excel.

**Deleting**
- One Lookup, several selected, or a whole Reading Source, after one confirmation. The cost of deleted Lookups stays in the month's total.
- No "pause saving" switch: the "off on this site" setting covers private reading.

**What each saved Lookup holds** (technical, decided by Claude)
- The word pointed at; the Expression as in the sentence and in its dictionary form; the HIGHLIGHT words.
- The sentence, and the exact text sent to the Meaning Engine, so a Flagged or rejected Lookup can join the Test Set unchanged.
- Its Reading Source and the reading app (Chrome, Edge, Acrobat, Foxit, Kindle, Thorium, ReadEra).
- The Explanation Language.
- Every answer it got, in order: the labelled lines as received, the Explanation contract version, the model and effort, and the **rejected** mark on any answer replaced by «معنی دیگری؟». The last answer is the one shown.
- More, if opened, stored the same way.
- The **Flag** and its note; the repeat count and times; the sent-to-Anki mark.
- **Cost** (each call's, including More) and **time to answer** (to the first words and to the whole first view), for the main window's month totals.
- When it was made and last changed, and on which device.
- Failed Lookups are not saved (from "Explanation contract").
- **Known** belongs to the Expression (its dictionary form), not to one Lookup.

**Ready for sync (part 3) and for sale later, without converting old Lookups**
- Every Lookup, Reading Source and Known mark gets a unique id made on the device, not a running number, so the PC and the phone never clash.
- Every record keeps its created and changed times and its device. Deletions are kept as a "deleted" mark until synced.
- An owner field stays empty in v1, so Lookups can later belong to a user account.
- The Notebook holds no dictionary data, so no licence limits what it stores or exports.

**Personal-first flag:** none.

**Carry forward:**
- **Part 1 architecture** (new research ticket): where the Notebook and the Meaning Engine live on the PC in part 1, how the Chrome and Edge extension reaches them, and how the repeat rule above uses the saved answer.
- **Settings (fog):** the main window in the tray, with an option that opens the Notebook.
- **Windows capture test:** a reader whose title isn't found sends its Lookups to General.
- **Part 1 spec:** the Notebook as above.

Recorded as [ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md). Glossary: added **Reading Source** (with General) and **Known**; reworded **Notebook** and **Lookup**.
