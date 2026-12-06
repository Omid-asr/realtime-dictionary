# 11: Notebook: Anki file and full backup

**What to build:** the reader can take their Lookups out of the app: a file that Anki imports directly, and a full backup that opens in Excel. Decisions: [Notebook model](../../v1/issues/13-notebook-model.md); spec: [Milestone 1](../spec.md), "The Notebook's data".

**Blocked by:** 09 Notebook: see and find Lookups.

**Status:** resolved

- [x] "Export for Anki" makes one file Anki imports directly, with one card per Lookup. Front: the sentence with the Expression in bold. Back: the pronunciation, the Expression, the meaning, the Persian equivalents and the Reading Source.
- [x] Each export holds only Lookups not sent to Anki before, and marks them as sent; each card has a stable id, so importing a file twice makes no duplicates.
- [x] Names, deleted Lookups and rejected answers are not exported.
- [x] "Full backup" makes one Excel workbook with a sheet each for Lookups, Answers, Reading Sources and Known Expressions; Persian text is readable when it opens in Excel.
- [x] The API key is never in either file.
- [x] The library used to write the workbook has a licence that allows a paid app.
- [x] Hand check written into this ticket: the Anki file imports into Anki, and the backup opens in Excel.

## Hand checklist

The agent checked every item, on files made from a copy of the reader's own Notebook (19 Lookups). The reader has nothing left to check: their first import into their own Anki confirms it along the way.

- [x] **The Anki file imports into Anki.** Checked with Anki's own import code (the `anki` library 26.09.5, the code Anki's desktop app runs), into a fresh collection:
  - the first import made 17 new notes in the deck «دیکشنری», of the basic note type; the second import of the same file made none (17 unchanged);
  - two Lookups of the same sentence (two words), in two files one after the other, make two notes, not one;
  - a note sent again with the same id and a new answer is updated in place;
  - in a collection whose basic note type has another name (as in a Persian Anki), the notes go in Anki's usual note type.
- [x] **The backup opens in Excel** (Excel 16, through Windows' own Excel, hidden):
  - it opens without a repair;
  - it has four sheets, each right to left, with readable Persian headings in bold and the heading row frozen;
  - times are real dates in this PC's time;
  - each Lookup's cost is in dollars.
- [x] **The Notebook's two buttons**, «خروجی برای Anki» and «پشتیبان کامل», on the count line, checked in a hidden browser:
  - each saves its file and says so: «۱۷ کارت در فایل ذخیره شد. در Anki با Import واردش کنید.», then «کلمه‌ی تازه‌ای برای Anki نیست.», and «پشتیبان ذخیره شد.»;
  - a cancelled Save window says nothing;
  - a file that can't be written says «فایل ذخیره نشد. دوباره یا در جای دیگری امتحان کنید.»;
  - both buttons wait while one works;
  - in a narrow window the count line wraps without overlapping.

## Comments

**2026-12-06, built.**

- **Tests:** 294 in the tray app, through seam 1 (the paid test skipped). New: `NotebookExportTests.cs` (10). `WorkbookFile.cs` reads a workbook the way a reader sees it in Excel, and checks it against the Open XML rules.
- **Not run:** the extension's browser tests, because the extension did not change.
- **The Notebook file's tables did not change.**

### How it works

**The doors** (for the app's windows only): `POST /app/api/notebook/anki` and `POST /app/api/notebook/backup`.

- Each opens Windows' own Save window over the main window, with a suggested name and folder.
- Each answers whether the file was saved or the reader cancelled, and 500 when the file couldn't be written there.
- The tests answer the Save window themselves (`TrayServerOptions.ChooseFileToSave`).
- A file is written next to its place first and moved there once it is whole and on the disk. A file it replaces is never left half overwritten.

**The Anki file** (`Export/AnkiFile.cs`, `Notebook.ForAnki`) is tab-separated text, in UTF-8 with no mark at its start. It uses Anki's header lines (Anki 2.1.54 and later, as Anki's manual says): basic note type, HTML fields, the note's id in column 1, the deck in column 2.

- **One note per Lookup.** The note's id is the Lookup's id, so a file imported again updates the same note.
- **Front:** the sentence, left to right, with the HIGHLIGHT words in bold.
- **Back:** the pronunciation, the Expression in bold, the meaning, the equivalents, and in small grey letters the Reading Source ("name · website", or «عمومی»). Each line has its direction set.
- **Which Lookups go:** only those the Notebook lists, not sent before, whose answer on show isn't rejected and whose Expression isn't Known, oldest first.
- **Marking them sent** happens only after the file is written.
- **With nothing new to send,** no Save window opens.

**The full backup** (`Export/BackupWorkbook.cs`, `Notebook.Backup`) is one `.xlsx` read at one moment, with these sheets:

- «کلمه‌ها»: one row per Lookup. It has the answer on show split into columns, the marks, the times seen, the sent mark, the cost of its model calls in dollars, the exact text sent, what started it, the timings and the ids.
- «جواب‌ها»: every answer each Lookup got, in order, with the rejected and on-show marks, its lines split out and as written, its More, the model, effort and prompt version.
- «منبع‌ها»: each Reading Source with its website, address and how many Lookups it holds.
- «بلدم»: each Expression marked Known, with when it was marked.

Nothing deleted is in it.

**The page** (`Pages/notebook.js`): the two buttons stand on the Notebook's count line. While one works, both wait.

**The library:** `DocumentFormat.OpenXml` 3.5.1 (with `DocumentFormat.OpenXml.Framework`), Microsoft's Open XML SDK, MIT licence. It allows a paid app; its notice ships with the app and goes into ticket 17's licence list.

### Decisions made while building

**Where the file goes**

- **Windows' own Save window**, so the reader picks the folder.
- **File names:** `dictionary-anki-YYYY-MM-DD.txt` and `dictionary-backup-YYYY-MM-DD.xlsx`, with the date in this PC's time.

**What "sent" means**

- **"Sent" means a file was saved.** It does not mean the reader imported it into Anki. A file the reader loses can't be made again from the app.
- **A Lookup that gets another meaning after it was sent goes in the next file again,** with the new answer. Its note in Anki has the same id, so Anki updates the card in place.
  - Moving a Lookup or renaming its Reading Source does not send it again: the card keeps the old source line.

**Which Lookups wait or stay out of Anki**

- **A Known Expression's Lookups wait** until the mark comes off. Those sent before it was marked stay in Anki.
- **Flagged Lookups do go,** with the answer they have.
- **A Lookup whose answer on show was rejected stays out.** That covers "Not this meaning?" that ended in "no other reading", and one whose request failed: the click is the reader's judgement (the spec's note).
- **Names stay out of the Anki file,** as in the Notebook's list.

**What a card shows**

- **A long sentence's card** shows the Notebook's shortened part (about 40 words), not the whole sentence.
- **The deck** is «دیکشنری», made by Anki on the first import.
- **The note type** is Anki's basic one; when the reader's Anki calls it something else, Anki uses its usual type.
- **No `#columns` line,** so the fields go in by position.
- **The card has no KIND and no More.** The ticket doesn't ask for them, and ADR 0004 dropped the sentence in Persian.

**What the backup holds**

- **Every answer:** the backup keeps rejected answers and Lookups whose answer on show is a name. "Names and rejected answers are not exported" applies to the Anki file only.
- **Each web page's address,** as plain text. It is the only way to tell apart two pages with the same title, and "everything" needs it.
- **Each Lookup's cost** (the Notebook model lists it among what a Lookup holds). The cost ledger itself, each repeat's time, the device, and the changed times are not in it.
- **How it looks:** Persian headings and Persian values («بله»/«نه», «فارسی», «عمومی», «Ctrl+کلیک»…). Times are dates in this PC's time zone; the file itself keeps UTC.
- **Order:** General first in «منبع‌ها». The counts there include Lookups whose answer is a name.
- **Cell text:** cut at Excel's 32,767 characters. The few characters Excel's file can't carry are dropped, and text like `_x0041_` stays as written.

**Where the buttons are**

- **On the count line at the top,** not at the end of the list as in the prototype: the list loads a page at a time, so its end moves.

**New wording**

- **The buttons and their messages:** «خروجی برای Anki», «پشتیبان کامل», «کارت در فایل ذخیره شد. در Anki با Import واردش کنید.», «کلمه‌ی تازه‌ای برای Anki نیست.», «پشتیبان ذخیره شد.», «فایل ذخیره نشد. دوباره یا در جای دیگری امتحان کنید.».
- **The Save window titles:** «ذخیره‌ی فایل برای Anki» and «ذخیره‌ی پشتیبان کامل».
- **The sheet names and the column headings.**

### Review

Two reviewers read the work, one for the code's standards and one for the spec. Fixed:

- **A Lookup given another meaning after it was sent** never went to Anki again, so its card kept the rejected answer.
  - The same happened when the meaning changed while the Save window was open. Now the cards are read again after the reader chooses where to save.
- **Saving over a file** wrote straight onto it, so a full disk could leave the old file half overwritten.
- **General was "General"** in the «کلمه‌ها» sheet for Lookups moved there.
- **Both buttons** could be pressed at once, opening a second Save window over the first.
- **Wording:**
  - «با» → «شروع با», with Persian values;
  - «مرورگر» → «برنامه‌ی خواندن», which fits the Windows readers of Milestone 2 too;
  - «تلاش» → «سطح تلاش مدل»;
  - «کارپوشه‌ی اکسل» → «فایل Excel»;
  - the Anki message now says how to import.
- **The backup** gained each Lookup's cost.
- **Workbook times** follow the app's clock, so the tests pin a time zone (Tehran's): a test on a PC set to UTC could not tell UTC from local time.
- **Cell text:** a cut no longer splits a character in two, and `_x0041_` stays as written.
- **Tests added:**
  - a renamed Reading Source with a tab in it;
  - a page title with a character Excel's file can't carry;
  - the changed time after marking sent;
  - a file that can't be replaced staying whole.
- **Smaller:**
  - unused code removed;
  - each sheet name got its own description;
  - two invisible characters in the source are now written as codes;
  - a name clash with Open XML's `Column` resolved.

### Left on purpose

- **Sending everything again,** after a file was lost, is not offered. Once a file is saved, its Lookups count as sent.
- **The backup can't be read back into the app.** The spec leaves restoring out; the backup is for safekeeping and for reading in Excel.
- **The page's flow has no automated test.** The tray app's tests cover both doors, and the page was checked in a hidden browser (above).
- **The rare hang at exit:** if the reader exits the app at the very moment the Save window is being asked for, that one request may never be answered. The page is closing then anyway.
