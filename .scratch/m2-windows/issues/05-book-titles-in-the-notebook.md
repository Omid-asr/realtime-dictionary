# 05: Book titles in the Notebook

**What to build:** each Lookup in a reading app is saved under the title of the book or document it was read in, and the same title read in two reading apps is one Reading Source. A Lookup whose reading app gives no title goes to General, and the Notebook shows the reading app's name beside it. The Notebook's file gets a new version for a book's identity. Spec: [Milestone 2](../spec.md), "Titles and Reading Sources", stories 47–57, and [ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md).

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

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

- [ ] The test book opened in Acrobat and Foxit: Lookups in both under one Reading Source named by its title.
- [ ] A Kindle book and a Thorium book under their titles; a Word document under its name.
- [ ] General's rows show the reading app's name.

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
