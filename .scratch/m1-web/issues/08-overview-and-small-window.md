# 08: Overview and the small window

**What to build:** the reader can see how the app is doing. The main window's first page, Overview, shows the month's numbers. A click on the tray icon opens a small window by the clock with the same numbers and a button that opens the Notebook. Spec: [Milestone 1](../spec.md), "The local API" (Overview); design: [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 07 The app by the clock.

**Status:** resolved

**From 07:** until the small window exists, a click on the tray icon opens the main window (`TrayApp`, the icon's `MouseClick`). This ticket replaces that.

- [x] Overview shows, for the current month (a calendar month in UTC): the number of Lookups, the rejected and Flagged answers, the cost on a bar marked at $10 and $20, the share of bad answers ("about 1 in 41"), and the average time to the first view.
- [x] A click on the tray icon opens a small window by the clock that shows whether the app is ready, a button that opens the main window on the Notebook section, the month's cost on the same bar with the month's Lookups, rejected and Flagged answers, and a last row that opens the main window. (Its three switches arrive with ticket 12.)
- [x] The small window closes with a click anywhere else, its own ✕, or another click on the icon, and can't be moved. A double-click on the icon is not special.
- [x] The numbers include the cost of deleted Lookups, of failed calls and of answers that were not saved.
- [x] The numbers are right at the month's edge (a Lookup just before and just after midnight UTC on the 1st).

## Hand checklist

What the tests can't reach. Checked on 2026-12-06 on the development copy: the first two by the agent through clicks and screenshots, the rest by the reader by hand. The icon sits among the hidden icons (the ^ by the clock) until the reader drags it onto the taskbar.

- [x] A click on the icon opens the small window above the taskbar, by the icon: «📖 دیکشنری» with «آماده», the blue «📒 دفترچه‌ی کلمه‌ها» button, this month's cost on the bar with its $10 and $20 marks, the month's numbers in Persian digits, and «⚙ تنظیمات و پنجره‌ی اصلی ←». It is just as tall as what it shows, has rounded corners, and has no frame to drag it by.
- [x] Its ✕ closes it; so does Esc.
- [x] «📒 دفترچه‌ی کلمه‌ها» closes it and opens the main window on the Notebook section; the last row opens the main window as it was left (closed on «نمای کلی», it came back on «نمای کلی»).
- [x] A click anywhere else closes it (a click on the main window).
- [x] With the icon on the taskbar (dragged out of the hidden icons): a second click on the icon closes the open small window; a double-click leaves it open.
- [x] The main window's Overview shows the same numbers as the small window: Lookups, rejected, Flagged and the cost. (The line with the share of bad answers and the average wait was not looked at by itself; its look was checked by the agent in a hidden browser with made-up numbers.)

## Comments

**2026-12-06, built.** Tests: 205 in the tray app (seam 1; the paid one skipped) and 131 in a real browser (seam 2, run before the review's fixes, which touched only the tray app). New: `OverviewTests.cs` (7), `PersianWindowsTests.cs` (1), and 6 more in `MainWindowTests.cs`. Everything was tested with the fake Claude. No change to the Notebook's tables.

### How it works

- **Overview** is `GET /app/api/overview`, for the app's windows only. It reads `Notebook.FiguresOfMonth` for the calendar month (UTC) of the app's clock:
  - **Lookups:** saved Lookups made in the month, deleted ones too.
  - **Rejected:** their answers marked rejected. **Flagged:** those of them Flagged.
  - **Cost:** every model call that ended in the month, whatever came of it (saved, a name, failed, broken off, for a Lookup since deleted).
  - **Bad answers, "about 1 in N":** Lookups ÷ (rejected + Flagged), rounded, never below 1; none when there were no bad answers.
  - **Average wait:** the mean of the first-view times the extension reported for the month's Lookups; none when it reported none.
  - **Notice:** what stops new Lookups now, by the panel's own names (`key-missing`, `key-rejected`), or `none`.
- **The small window** (`Ui/SmallWindow.cs`) is the page `/app/small` in a frameless window that is always on top, not in the taskbar or Alt+Tab, with rounded corners and a shadow.
  - A click on the icon opens it beside the icon, in the screen's free area by the taskbar (above a taskbar at the bottom, beside one on a side). A taskbar that hides itself takes no room, so the edge nearest the click is used.
  - The page tells the window how tall it is, so the window fits what it shows. The page also says when its ✕ or Esc is pressed.
  - A click elsewhere takes the focus from it and closes it. Pressing on the icon does that too, before the click arrives. So a click on the icon within half a second of the close, at the same spot, is that same click and leaves the window closed.
  - Closed, it is only hidden, and the figures are read again each time it opens.
- **Its buttons** call `POST /app/api/open-main-window` with a section; the app closes the small window and shows the main window on it. The main window's page keeps its section after "#" in its address, so the app opens a section by going to that address.
- **Both windows** share `Ui/AppPage.cs` (the web view, the secret, the locked address, the right-click menu), `windows.css` and `windows.js` (talking to the app, Persian digits, the notices, the status pill, the cost bar).

### Decisions made while building

- **A double-click on the icon leaves the small window open,** as the approved prototype does ("not special: the small window stays"). It never opens the main window.
- **Esc closes the small window,** as it does other small windows of Windows; this was not asked for.
- **Rejected answers and Flags count in the month their Lookup was made;** the cost counts in the month each call ended. A "Not this meaning?" on 1 December for a Lookup of 30 November counts its rejection in November and its cost in December.
- **Lookups that are not saved** (a plain name, text that isn't English) are not counted as Lookups, as nothing of them is kept; their cost is counted.
- **«آماده» or «متوقف»:** the status pill says «متوقف» while the key is missing or refused, with the red box that says why. The other notices (cost, no internet, pause) arrive with tickets 12 and 16.
- **New wording,** for cases the prototype didn't show: «جواب‌های بد: این ماه هیچ.» when there were no bad answers; the average wait is left out when there is none.
- **The cost bar's marks** ($10 and $20) are made in one place, `windows.js`.

### Review

Two reviewers read the work (standards; the spec). Fixed:

- **On a PC whose Windows is set to Persian (Iran), Overview showed nothing.** The month's first day was written in the PC's own calendar: the year came out as 1405, matching no record. A test that runs the app in Persian failed first.
- **A double-click** flashed the small window and closed it; now it stays open (the prototype).
- **A click elsewhere and then quickly on the icon** didn't open the small window; the same-click check now also needs the pointer in the same place.
- **With a taskbar that hides itself,** the small window always went to the bottom of the screen.
- **A test checks that the main window's sections,** the ones the small window asks for, and the ones the app accepts all agree.
- **Smaller:**
  - The notice names are the panel's own.
  - "About 1 in N" is worked out by the month's figures themselves.
  - The two windows have clearer names in `TrayApp`.
  - The secret goes only to the app's pages.
  - The test project leaves out WebView2's part for WPF windows, as the app does, so the build has no warning.

### Left on purpose

- **Deleting and Flagging don't exist yet** (tickets 09 and 10). The cost of a deleted Lookup is counted by construction (the cost reads only the calls, which deleting won't touch), but no test deletes one. Ticket 10 has a note.
- **The small window stays in memory once opened,** with its web view, so that it opens at once; the main window still closes for good.
- **The section is a plain name** (`notebook`, `key` …); the app accepts only the main window's own.
- **The small window's tests are in `MainWindowTests`,** with the other tests of the windows' pages.
