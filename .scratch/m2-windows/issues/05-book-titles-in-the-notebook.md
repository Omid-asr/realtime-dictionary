# 05: Book titles in the Notebook

**What to build:** each Lookup in a reading app is saved under the title of the book or document it was read in, and the same title read in two reading apps is one Reading Source. A Lookup whose reading app gives no title goes to General, and the Notebook shows the reading app's name beside it. The Notebook's file gets a new version for a book's identity. Spec: [Milestone 2](../spec.md), "Titles and Reading Sources", stories 47–57, and [ADR 0002](../../../docs/adr/0002-untitled-lookups-go-to-general.md).

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [ ] **Titles:** Acrobat, Foxit (its active tab), Thorium and Word from the window title, without the app's own part; the Kindle app through UI Automation (the book's Document element). Each is the book's name, not the program's.
- [ ] **Untried reading apps** (and programs the reader adds later): the window title only where it plainly has the shape "<title> - <app>" (the part after the last " - " matches the program's name). Otherwise the Lookup goes to General.
- [ ] **One book, one Reading Source:** titles are compared trimmed, with runs of spaces made one, case ignored and one kind of quote. The same title from two reading apps is one Reading Source; each Lookup still keeps its own reading app.
- [ ] **The Notebook's file:** a new version adds a book's title key to the Reading Source record (unique; empty for web pages and General). An older file is brought up to it with every Lookup, answer, repeat and cost intact. A web page keeps its identity by address.
- [ ] A Reading Source the reader makes by hand (moving Lookups out of General) gets the title key of its name, so a later Lookup in a book of that title joins it. When a Reading Source already holds that key, the moved Lookups go to it instead of a second source of the same name.
- [ ] Renaming a book's Reading Source keeps its title key. A book whose Reading Source was deleted gets it back, holding only new Lookups.
- [ ] **The Notebook window:** a book's Reading Source shows by its title alone, under a heading of its own. General's Lookups show the reading app's name beside each. The Notebook's rows carry the reading app.
- [ ] A repeat is free across reading apps and web pages (the same sentence, the same Explanation Language, a HIGHLIGHT word).
- [ ] The Anki file and the backup carry a book's Reading Source by its title, and the backup carries each Lookup's reading app.
- [ ] **Seam 1:** tests of each app's title from fixture window titles (and the Kindle app's from the fake desktop's UI Automation); the "<title> - <app>" rule; General with the app's name; one Reading Source for one title across two apps; the title key in the file; a source named by hand joined later; rename; delete and come back; an old file brought up; a repeat across a reading app and a web page.

## Hand checklist

For the agent, on the real programs and in the main window (a hidden browser, on a copy of the reader's Notebook):

- [ ] The test book opened in Acrobat and Foxit: Lookups in both under one Reading Source named by its title.
- [ ] A Kindle book and a Thorium book under their titles; a Word document under its name.
- [ ] General's rows show the reading app's name.
