# 10: Notebook: Known, Flag, tidy and delete

**What to build:** the reader can act on saved Lookups: mark an Expression as Known («بلدم»), Flag a poor answer («جواب خوب نبود») with a short note, rename a Reading Source, move Lookups between sources, and delete what isn't wanted. Decisions: [Notebook model](../../v1/issues/13-notebook-model.md), [Quality bar](../../v1/issues/12-quality-bar.md).

**Blocked by:** 09 Notebook: see and find Lookups.

**Status:** ready-for-agent

**From 08:** Overview already counts Flagged Lookups and keeps a deleted Lookup's cost (`Notebook.FiguresOfMonth`; the cost reads only `model_call`). Add the tests here, once Flagging and deleting exist: a Flag shows in Overview's count and its "about 1 in N", and a deleted Lookup's cost stays in the month's total.

**From 09:** the filters already read the stored marks (`Notebook.List`), so this ticket only sets them:
- **Known:** the table `known` (Notebook version 5) has one row per Expression. Its `dictionary_form` is the form as the Notebook compares it: `FormKey` in `Notebook.cs` (trimmed, lower case, one kind of quote). Take a mark off by setting `deleted = 1`, never by removing the row. Known leaves only the main list; the Flagged, rejected and General filters show Known Lookups too.
- **Flag:** `lookup.flagged` and `lookup.flag_note`.
- **General:** a Lookup is in it when its `reading_source_id` is `Notebook.GeneralId`.
- `NotebookTests.cs` sets these marks by writing the file (`NotebookFile.Change`, `MarkKnown`). Move those tests onto this ticket's doors.

- [ ] One click marks an Expression as Known; its Lookups leave the main list and come back with the Known filter. The mark belongs to the Expression's dictionary form, not to one Lookup.
- [ ] A new Lookup of a Known Expression clears the mark.
- [ ] A saved Lookup can be Flagged, with an optional short note, and un-Flagged. Flagged Lookups show under the Flagged filter and count in Overview.
- [ ] A Reading Source can be renamed, and Lookups can be moved to another Reading Source.
- [ ] One Lookup, several selected Lookups, or a whole Reading Source can be deleted after one confirmation.
- [ ] Deleted Lookups disappear from every list and are never used as a repeat, but are kept with a deleted mark, and their cost stays in the month's total.
