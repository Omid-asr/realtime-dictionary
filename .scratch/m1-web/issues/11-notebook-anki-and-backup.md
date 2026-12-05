# 11: Notebook: Anki file and full backup

**What to build:** the reader can take their Lookups out of the app: a file that Anki imports directly, and a full backup that opens in Excel. Decisions: [Notebook model](../../v1/issues/13-notebook-model.md); spec: [Milestone 1](../spec.md), "The Notebook's data".

**Blocked by:** 09 Notebook: see and find Lookups.

**Status:** ready-for-agent

- [ ] "Export for Anki" makes one file Anki imports directly, with one card per Lookup. Front: the sentence with the Expression in bold. Back: the pronunciation, the Expression, the meaning, the Persian equivalents, the sentence in Persian and the Reading Source.
- [ ] Each export holds only Lookups not sent to Anki before, and marks them as sent; each card has a stable id, so importing a file twice makes no duplicates.
- [ ] Names, deleted Lookups and rejected answers are not exported.
- [ ] "Full backup" makes one Excel workbook with a sheet each for Lookups, Answers, Reading Sources and Known Expressions; Persian text is readable when it opens in Excel.
- [ ] The API key is never in either file.
- [ ] The library used to write the workbook has a licence that allows a paid app.
- [ ] Hand check written into this ticket: the Anki file imports into Anki, and the backup opens in Excel.
