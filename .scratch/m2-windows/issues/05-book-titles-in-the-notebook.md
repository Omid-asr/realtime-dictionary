# 05: Book titles in the Notebook

**What to build:** each Lookup in a reading app is saved under the title of the book or document it was read in, and the same title read in two reading apps is one Reading Source. A Lookup whose reading app gives no title goes to General, and the Notebook shows the reading app's name beside it. The Notebook's file gets a new version for a book's identity. Spec: [Milestone 2](../spec.md), "Titles and Reading Sources", stories 47–57, and [ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md).

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** resolved

- [x] **Titles:** Acrobat, Foxit (its active tab), Thorium and Word from the window title, without the app's own part; the Kindle app through UI Automation (the book's Document element). Each is the book's name, not the program's.
- [x] **Untried reading apps** (and programs the reader adds later): the window title only where it plainly has the shape "<title> - <app>" (the part after the last " - " matches the program's name). Otherwise the Lookup goes to General.
- [x] **One book, one Reading Source:** titles are compared trimmed, with runs of spaces made one, case ignored and one kind of quote. The same title from two reading apps is one Reading Source; each Lookup still keeps its own reading app.
- [x] **The Notebook's file:** a new version adds a book's title key to the Reading Source record (unique; empty for web pages and General). An older file is brought up to it with every Lookup, answer, repeat and cost intact. A web page keeps its identity by address.
- [x] A Reading Source the reader makes by hand (moving Lookups out of General) gets the title key of its name, so a later Lookup in a book of that title joins it. When a Reading Source already holds that key, the moved Lookups go to it instead of a second source of the same name.
- [x] Renaming a book's Reading Source keeps its title key. A book whose Reading Source was deleted gets it back, holding only new Lookups.
- [x] **The Notebook window:** a book's Reading Source shows by its title alone, under a heading of its own. General's Lookups show the reading app's name beside each. The Notebook's rows carry the reading app.
- [x] A repeat is free across reading apps and web pages (the same sentence, the same Explanation Language, a HIGHLIGHT word).
- [x] The Anki file and the backup carry a book's Reading Source by its title, and the backup carries each Lookup's reading app.
- [x] **Seam 1:** tests of each app's title from fixture window titles (and the Kindle app's from the fake desktop's UI Automation); the "<title> - <app>" rule; General with the app's name; one Reading Source for one title across two apps; the title key in the file; a source named by hand joined later; rename; delete and come back; an old file brought up; a repeat across a reading app and a web page.

## Hand checklist

For the agent, on the real programs and in the main window (a hidden browser, on a copy of the reader's Notebook):

- [x] The test book opened in Acrobat and Foxit: Lookups in both under one Reading Source named by its title.
- [x] A Kindle book and a Thorium book under their titles; a Word document under its name.
- [x] General's rows show the reading app's name.

*Checked on the real programs, and in the trial copy's own main window (the same engine as a hidden browser) on a copy of the reader's Notebook. See the second session's comment.*

## Comments

**2026-12-08, first session: built, all but the hand checks (committed).**

How it works:
- **Where the title comes from** (`ReadingSide/BookTitles.cs`):
  - The title is asked at the press, beside the picture: `BookTitles.Of(desktop, window, app)`. The Lookup takes it once its word is read; it is nearly always there by then.
  - A reading app that doesn't answer within 2 seconds gives no title, and the Lookup goes to General. This only matters for the Kindle app, which is asked through UI Automation. Measure it in the hand check.
  - The window title comes from `IDesktop.WindowTitleOf`, which uses `InternalGetWindowText` and so never asks the window's program. The Kindle app's book comes from `IDesktop.DocumentNameOf`: the name of the first Document element, through UI Automation (`ReadingSide/DocumentNames.cs`, a few COM calls declared by hand, no new library). On a live Chromium window it took 144 ms the first time and 15 ms after.
- **The title rules:**
  - Acrobat: "<title> - Adobe Acrobat …" (both programs).
  - Foxit: "<title> - Foxit PDF Reader" (the tab on show).
  - Thorium: "Thorium - <title>".
  - Word: "<document> - Word", without "[Compatibility Mode]", "Read-Only", "Protected View", "AutoRecovered" or "Repaired". Word's real window titles weren't seen yet: check them in the hand check.
  - Any other program: "<title> - <app>", where the part after the last " - " is the program file's name without ".exe", **or the name the reader sees** (so "PDF-XChange Editor" matches PDFXEdit.exe). Ticket 06 gives the untried and added programs their `ReadingApp(name, programFile)`; this rule needs nothing more.
  - A file name stays as the window shows it ("sherlock.pdf").
- **The Notebook's file, version 8:**
  - `reading_source.title_key` was added, with a unique index. The key is the title trimmed, each run of spaces made one, lower case, and one kind of quote (`Notebook.TitleKey`, the same quotes rule as Known's `FormKey`).
  - A book's Reading Source has no website and no address.
  - `BookSourceFor` makes a book's Reading Source, or brings a deleted one back under the title. A renamed one keeps its name and its key.
  - `MoveToNewSource` gives the new Reading Source the key of its name. When a Reading Source already holds that key, the Lookups go there instead, like a move to any existing Reading Source (one that was deleted comes back).
  - An older file gets the keys for the Reading Sources the reader named by hand. Where two have the same name, the first one still there gets the key, and the other keeps its Lookups with no key.
- **The Notebook's rows carry `readingApp`.** `notebook.js` shows it after «عمومی» on each General row, and first on each row under General's heading.
- **Nothing changed in the Anki file and the backup.** They already name a Reading Source by its name and website. A book has no website, so it shows by its title alone. The backup already had each Lookup's reading app. Tests confirm both.

Code review:
- Fixed:
  - Any error from UI Automation means no name, and UI Automation is set up again if it failed the first time.
  - Clearer names: `WindowTitleOf`, `BookTitles.Of`, `Press.BookTitle`.
  - The title code sits with its rules.
  - One check for "is any of these Lookups saved".
  - Two comments.
- Left as they are, as judgement calls:
  - The tried apps are named by program file in `ReadingApps.Tried` and in the title rules. Ticket 06 builds the list and can join them.
  - `BookSourceFor` and `PageSourceFor` have the same shape but different columns.
  - `NewLookup` names its Reading Source by `PageAddress`, `PageTitle`, `Website` and `BookTitle`. A type for page, book or General is a refactoring for later.
  - The 2-second wait, above.
  - A book renamed "A" to "B", then Lookups moved to a new Reading Source "B", gives two Reading Sources named "B". The key is still "a", and the spec compares by key.
  - Like `address`, the unique `title_key` will need a rule when two devices' Notebooks are merged (syncing, later).

Checks: `dotnet test tray` passed: 693, plus 1 skipped by design. New: `BookTitlesTests.cs` (33). `OtherCompaniesTests` now expects version 8. `npm run typecheck` is clean. The extension wasn't changed, so `npm test` wasn't run (the reader's own copy was running).

**Left: the hand checklist**, on the real programs, while the reader is at the PC.
- Do it as tickets 02 and 03 did: a trial copy (`tray/install.ps1 -TrialDataFolder`) on a copy of the reader's Notebook, with `RTD_READING_LOG=1`, driven with `.scratch/m2-windows/hand-check/drive.ps1`.
- The log now has a line `<app>: title <title>` for each Lookup.
- See:
  - the test book (`test-books/`) in Acrobat and in Foxit: one Reading Source;
  - a Kindle book (the reader's own) and the EPUB in Thorium, under their titles;
  - a Word document under its name, and Word's real window titles;
  - the time the Kindle app's UI Automation takes, cold and warm.
- Then the Notebook window, in a hidden browser on that copy: «بر اساس منبع» shows each book under its own heading, and General's rows show «Kindle», «Foxit».

**2026-12-08, second session: the hand checks, all passed.** A trial copy of commit cb22b9a on a copy of the reader's Notebook, with `RTD_READING_LOG=1`. The copy was at version 7 and held 26 Lookups, all from Chrome. The screen is one monitor of 3440×1440 at 150%. What each Lookup saved was read back from the trial Notebook.

The real window titles, and what each Lookup was saved under:
- **Acrobat:** "The Adventures of Sherlock Holmes | Project Gutenberg - Adobe Acrobat Reader (64-bit)". That is the PDF's own title, not its file name.
- **Foxit:** the same title, then " - Foxit PDF Reader". Six of the reader's own PDFs were open in other tabs, and the title was the active tab's. The Acrobat and Foxit Lookups are in one Reading Source, "The Adventures of Sherlock Holmes | Project Gutenberg". Each keeps its own reading app.
- **Thorium:** "Thorium - The Adventures of Sherlock Holmes". The EPUB's title has no "| Project Gutenberg", so it is a Reading Source of its own. That is the spec's rule: titles are compared as they are written. A reader who reads one book as a PDF and as an EPUB can move the Lookups by hand.
- **The Kindle app:** the reader's own book, by its full title through UI Automation. The title is long and holds a dash (–). Both Kindle Lookups were saved in that one Reading Source. Asking took 104 ms the first time and 14 ms the second, far under the 2-second wait.
- **Word:** a document made from the test book's first story (kept on this PC only, now deleted). Its window title was "A Scandal in Bohemia  -  Compatibility Mode - Word", with two spaces each side of Word's mark, and it was saved as "A Scandal in Bohemia". A document of the reader's, already open, had " - " in its own name ("<name> - <more> - Word"); its window title gives the whole name. No Lookup was made in it. Both shapes are now rows of `BookTitlesTests`. Word's other marks (Read-Only, Protected View, AutoRecovered, Repaired) were not seen in the real Word; their rows stay as written.
- **General:** Thorium's library window is titled "Thorium" only. A Ctrl+click on "Resume" there went to General, with Thorium as its reading app. This was the one window of a tried app that gives no title; Foxit and the Kindle app named their books every time. The page shows any app's name the same way.
- Asking the title took 0–7 ms in the four apps that give it in their window title.

The Notebook's file: the trial copy brought it from version 7 to 8. All 26 earlier Lookups are still there (33 after the check). The four books' Reading Sources have title keys, no website and no address. The web pages and General have no key.

The Notebook window, the trial copy's own main window, maximized:
- «تازه‌ترین»: each row shows its Reading Source. The General row shows «عمومی · Thorium · امروز».
- «بر اساس منبع»: each book is under a heading with its title alone. The Kindle book's long title wraps onto two lines. The PDF's heading holds both the Foxit and the Acrobat Lookups. Under «عمومی», the row starts with «Thorium · امروز». The web pages follow under their websites, as before.

The log now also says how long the title took: `<app>: title asked at the press in N ms` (`ReadingAppLookups.AskTitle`).

Found, not this ticket's:
- **Foxit read the wrong word: new ticket 12.** Foxit had been started at 100%, so Windows stretches it ×1.5 on this 150% screen. Its picture comes out at two thirds of the window's size. A Ctrl+click on "astrakhan" explained "From", three lines lower. The title was right.
- **Acrobat at its default zoom misread two words** of the sentence: "curb" as "cub", "sharp" as "shall)". The pointed word, "hoofs", was right. This is reading small text (ticket 04's ground). Worth watching at E4.

The apps were put back:
- Acrobat, Thorium and the Kindle app were not running before, and are closed again. The Kindle app is back on the book's cover.
- In Foxit, only the test book's tab was closed, and Foxit is minimized again. The reader's own tabs were not touched.
- In Word, only the test document was closed.

The reader's copy runs again. The trial copy, its folder, the test document and the screen grabs are gone.

The review of this session found no breach of a standard. The spec reviewer asked for plainer evidence, which is now above: Foxit's other tabs, the Kindle Lookups saved, Word's marks not seen, and General shown with Thorium only. Two things were left as judgement calls:
- `AskTitle` times its work the way `TakePicture` does: two uses, with different bodies.
- The log line itself stays. It times the app's own path, not a separate script's, which is what E4 needs.

Checks: `dotnet test tray` passed: 695, plus 1 skipped by design (2 new rows in `BookTitlesTests`). The extension did not change.
