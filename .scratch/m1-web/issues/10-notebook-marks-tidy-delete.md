# 10: Notebook: Known, Flag, tidy and delete

**What to build:** the reader can act on saved Lookups: mark an Expression as Known («بلدم»), Flag a poor answer («جواب خوب نبود») with a short note, rename a Reading Source, move Lookups between sources, and delete what isn't wanted. Decisions: [Notebook model](../../v1/issues/13-notebook-model.md), [Quality bar](../../v1/issues/12-quality-bar.md).

**Blocked by:** 09 Notebook: see and find Lookups.

**Status:** ready-for-agent

**From 08:** Overview already counts Flagged Lookups and keeps a deleted Lookup's cost (`Notebook.FiguresOfMonth`; the cost reads only `model_call`). Add the tests here, once Flagging and deleting exist: a Flag shows in Overview's count and its "about 1 in N", and a deleted Lookup's cost stays in the month's total.

- [ ] One click marks an Expression as Known; its Lookups leave the main list and come back with the Known filter. The mark belongs to the Expression's dictionary form, not to one Lookup.
- [ ] A new Lookup of a Known Expression clears the mark.
- [ ] A saved Lookup can be Flagged, with an optional short note, and un-Flagged. Flagged Lookups show under the Flagged filter and count in Overview.
- [ ] A Reading Source can be renamed, and Lookups can be moved to another Reading Source.
- [ ] One Lookup, several selected Lookups, or a whole Reading Source can be deleted after one confirmation.
- [ ] Deleted Lookups disappear from every list and are never used as a repeat, but are kept with a deleted mark, and their cost stays in the month's total.
