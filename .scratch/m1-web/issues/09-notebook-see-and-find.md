# 09: Notebook: see and find Lookups

**What to build:** the Notebook section of the main window («دفترچه‌ی کلمه‌ها») lists every saved Lookup so the reader can review them: newest first, by Reading Source or A–Z, with one search box and filters, and the full Explanation one click away. Spec: [Milestone 1](../spec.md), "The local API" (Notebook); decisions: [Notebook model](../../v1/issues/13-notebook-model.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 07 The app by the clock.

**Status:** ready-for-agent

- [ ] The main list shows all Lookups, newest first. Each row has the Expression, its sentence with the Expression in bold, and the short Persian meaning.
- [ ] A click on a row opens the full Explanation as the panel showed it (the last answer not marked rejected; when every one is rejected, the last one), plus More if it was opened, and how many times it was seen.
- [ ] The list can be ordered by Reading Source (pages of one website shown together) and by Expression A–Z; the same Expression in several sentences is grouped under that Expression.
- [ ] One search box searches the English Expression, the sentence and the Persian.
- [ ] Filters: Flagged, rejected, General, Known. (Setting the Flag and Known comes in ticket 10; the filters already work on stored marks.)
- [ ] The list stays quick with several thousand Lookups (results come in pages).
- [ ] No row links back to the web page, and no address is shown as a link.
- [ ] The small window's Notebook button opens the main window on this section.
