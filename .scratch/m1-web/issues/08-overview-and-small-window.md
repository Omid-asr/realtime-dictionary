# 08: Overview and the small window

**What to build:** the reader can see how the app is doing. The main window's first page, Overview, shows the month's numbers. A click on the tray icon opens a small window by the clock with the same numbers and a button that opens the Notebook. Spec: [Milestone 1](../spec.md), "The local API" (Overview); design: [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 07 The app by the clock.

**Status:** ready-for-agent

**From 07:** until the small window exists, a click on the tray icon opens the main window (`TrayApp`, the icon's `MouseClick`). This ticket replaces that.

- [ ] Overview shows, for the current month (a calendar month in UTC): the number of Lookups, the rejected and Flagged answers, the cost on a bar marked at $10 and $20, the share of bad answers ("about 1 in 41"), and the average time to the first view.
- [ ] A click on the tray icon opens a small window by the clock that shows whether the app is ready, a button that opens the main window on the Notebook section, the month's cost on the same bar with the month's Lookups, rejected and Flagged answers, and a last row that opens the main window. (Its three switches arrive with ticket 12.)
- [ ] The small window closes with a click anywhere else, its own ✕, or another click on the icon, and can't be moved. A double-click on the icon is not special.
- [ ] The numbers include the cost of deleted Lookups, of failed calls and of answers that were not saved.
- [ ] The numbers are right at the month's edge (a Lookup just before and just after midnight UTC on the 1st).
