# 10: Notebook: Known, Flag, tidy and delete

**What to build:** the reader can act on saved Lookups: mark an Expression as Known («بلدم»), Flag a poor answer («جواب خوب نبود») with a short note, rename a Reading Source, move Lookups between sources, and delete what isn't wanted. Decisions: [Notebook model](../../v1/issues/13-notebook-model.md), [Quality bar](../../v1/issues/12-quality-bar.md).

**Blocked by:** 09 Notebook: see and find Lookups.

**Status:** resolved

**From 08:** Overview already counts Flagged Lookups and keeps a deleted Lookup's cost (`Notebook.FiguresOfMonth`; the cost reads only `model_call`). Add the tests here, once Flagging and deleting exist: a Flag shows in Overview's count and its "about 1 in N", and a deleted Lookup's cost stays in the month's total.

**From 09:** the filters already read the stored marks (`Notebook.List`), so this ticket only sets them:
- **Known:** the table `known` (Notebook version 5) has one row per Expression. Its `dictionary_form` is the form as the Notebook compares it: `FormKey` in `Notebook.cs` (trimmed, lower case, one kind of quote). Take a mark off by setting `deleted = 1`, never by removing the row. Known leaves only the main list; the Flagged, rejected and General filters show Known Lookups too.
- **Flag:** `lookup.flagged` and `lookup.flag_note`.
- **General:** a Lookup is in it when its `reading_source_id` is `Notebook.GeneralId`.
- `NotebookTests.cs` sets these marks by writing the file (`NotebookFile.Change`, `MarkKnown`). Move those tests onto this ticket's doors.

- [x] One click marks an Expression as Known; its Lookups leave the main list and come back with the Known filter. The mark belongs to the Expression's dictionary form, not to one Lookup.
- [x] A new Lookup of a Known Expression clears the mark.
- [x] A saved Lookup can be Flagged, with an optional short note, and un-Flagged. Flagged Lookups show under the Flagged filter and count in Overview.
- [x] A Reading Source can be renamed, and Lookups can be moved to another Reading Source.
- [x] One Lookup, several selected Lookups, or a whole Reading Source can be deleted after one confirmation.
- [x] Deleted Lookups disappear from every list and are never used as a repeat, but are kept with a deleted mark, and their cost stays in the month's total.

## Hand checklist

What the tests can't reach: the page itself. Every item was checked by the agent in a hidden browser (the same engine as the window), on a copy of the reader's own Notebook and on 120 made-up Lookups, under the app's own page policy. Nothing is left for the reader.

- [x] «بلدم» on a row takes it (and every row of the same Expression) off the list at once; the «بلدم» filter shows it with «✓ بلدم».
- [x] «جواب خوب نبود» opens a small window with a note box; after «ثبت» the row shows «جواب خوب نبود: …» with the note, the «جواب خوب نبود» filter has it, and «نمای کلی» counts it.
- [x] In «بر اساس منبع», a page's heading offers «تغییر نام» and «پاک کردن همه»; a new name shows at once.
- [x] An opened row offers «انتقال به منبع دیگر…» (the sources there are, or a new one the reader names) and «پاک کردن».
- [x] «انتخاب چند کلمه» puts a box on each row and a bar at the bottom: «انتخاب همه» (the rows further down too), «انتقال به منبع دیگر…», «پاک کردن», «تمام»; Esc ends it.
- [x] Every delete asks once, opening on «انصراف»; a double-click on a button opens its window without closing it; Tab stays inside the window; after a delete the focus goes to the next row.

## Comments

**2026-12-06, built.** Tests: 284 in the tray app (seam 1; the paid one skipped). New: `NotebookChangesTests.cs` (45 cases). The filter tests in `NotebookTests.cs` now set their marks through this ticket's doors, not by writing the file. The extension did not change, so its browser tests were not run. Everything was tested with the fake Claude. The Notebook file's tables did not change.

### How it works

- **The doors** (for the app's windows only, under `/app/api/notebook/`): `known`, `flag`, `delete` (Lookups by id, or a whole Reading Source), `rename-source`, `move` (to a Reading Source by id, or to a new one by name), and `GET sources` (the Reading Sources to move to, with how many Lookups each holds). Each answers 404 when what it names isn't there (for several Lookups: when none is), and 400 when the request doesn't say what to do. A row of the list now also carries its Reading Source's id, the Expression as the Known mark knows it, and the Known and Flag marks.
- **Known** (`Notebook.SetKnown`): set from a Lookup, stored for its Expression by its dictionary form (`FormKey`), one row per Expression. Taking it off, or looking the Expression up again, sets the deleted mark; marking it again brings the same row back.
- **The Flag** (`SetFlag`): the Flag and a note of up to 500 characters, trimmed; a blank note is none, and taking the Flag off takes the note with it.
- **Delete** (`Delete`, `DeleteSource`): sets the deleted mark on the Lookups (and on the Reading Source). Their answers, repeats and model calls are not touched, so the cost stays where it was counted. A deleted Lookup is no longer found by the list, by its card, by repeats, by More or by Another meaning.
- **Rename and move** (`RenameSource`, `Move`, `MoveToNewSource`): a new Reading Source made by moving has a name, no address and no website.
- **The page** (`Pages/notebook.js`): each row has «بلدم» and «جواب خوب نبود» under it, as in the prototype; an opened row has «انتقال به منبع دیگر…» and «پاک کردن»; a page's heading in «بر اساس منبع» has «تغییر نام» and «پاک کردن همه». «انتخاب چند کلمه» starts choosing rows, with a bar for the chosen ones. The questions open in a small window over the Notebook. «نمای کلی» asks for its figures again each time it comes on show.

### Decisions made while building

- **Looking an Expression up again clears Known, whichever way:** a new Lookup, a repeat of a saved one (free, but the reader still didn't know it), the after-call duplicate, and "Not this meaning?" that brings it. This follows the glossary ("Looking it up again clears the mark"); the spec names only a new Lookup.
- **One `known` row per Expression for good:** a mark taken off and set again brings back the same row, so a sync later sees one record change, not new ones.
- **Deleting keeps the cost where it was counted.** The confirmation says so plainly: «هزینه‌ی این جست‌وجوها در حساب هزینه‌ها می‌ماند.»
- **General can't be renamed** (the app gives its name), and «پاک کردن همه» on General deletes its Lookups and leaves it, empty.
- **A page whose Reading Source was deleted** gets it back with the page's title (not the reader's old name) when a Lookup is next made on it; only the new Lookups are in it.
- **Lookups can be moved to a new Reading Source the reader names**, such as a book read in an app that gives no title.
- **Where each action is:** rename and delete-whole-source only on the headings of «بر اساس منبع»; move and delete of one Lookup in its opened card; several at once through «انتخاب چند کلمه», which sits at the end of the filter row but is a mode, not a filter. «انتخاب همه» chooses the whole list as filtered and searched, loading the rows further down; one change takes up to 10,000 Lookups.
- **The Reading Sources offered, and their counts,** are those of the Lookups the Notebook lists: a Lookup whose answer on show is a name doesn't count.
- **The small windows** close only with Esc, «انصراف» or their own buttons; nothing behind them can be reached while they are open. The delete question opens on «انصراف».
- **The Flag's note** is "short" as a few sentences: up to 500 characters.
- **New wording** (the prototype shows only «بلدم» and «جواب خوب نبود» on the rows): «✓ بلدم», «انتخاب چند کلمه», «انتخاب همه», «تمام», «انتقال به منبع دیگر…», «منبع تازه، مثلاً نام یک کتاب», «همین‌جاست», «پاک کردن», «پاک کردن همه», «پاک شود», «تغییر نام», «ثبت», «برداشتن علامت», «ذخیره», and the short notes after each action («پاک شد.», «منتقل شد.», «نام منبع عوض شد.», «علامت «جواب خوب نبود» خورد.», «به «بلدم» رفت. با «بلدم» در بالای دفترچه پیدا می‌شود.»).

### Review

Two reviewers read the work (standards; the spec). Fixed:

- **"Not this meaning?" that brought a Known Expression** left the mark on, so the Lookup vanished from the list right after the reader looked it up.
- **Marking an Expression Known again** made a second row for it.
- **The Reading Sources offered** counted Lookups the list never shows (those whose answer on show is a name).
- **Moving Lookups that aren't there** to a Reading Source that is answered 200 with nothing moved; now 404, like the other doors.
- **The small windows:** the second click of a double-click closed a window as it opened, and a stray click beside one threw away a typed note; Tab could leave a window for the page behind it; after a delete or a move the focus fell to nowhere; the delete question opened on «پاک شود».
- **A Flag set while the list came again** (the window came back meanwhile) was saved but drawn on a row no longer on show.
- **«انتخاب همه»** chose only the rows loaded so far.
- **Tests added** for the cost after each kind of delete, the General and Known filters after a delete, the length and count limits, a stranger's move making no Reading Source, and a rename's reply.
- **Smaller:** the confirmation said the cost stays in "this month's" total (an older Lookup's cost is in its own month); two constants got their own descriptions and their place in the file.

### Left on purpose

- **The page's flows have no automated test;** the tray app's tests cover every door, and the page was checked by hand in a hidden browser (above). A browser test for the main window's page would be a third seam.
- **The questions are the page's own small windows,** not Windows' message boxes, so they look like the rest of the window and work with the keyboard.
- **A Known Expression's rows stay on the Flagged, rejected and General filters** with «✓ بلدم» (ticket 09's decision).
