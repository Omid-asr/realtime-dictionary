# 16: Cost limits and notices

**What to build:** the app keeps the reader inside the budget and says plainly when something is wrong: a notice when the month's cost passes $10, a stop at $20 (or when Anthropic's own workspace limit is hit), and a clear state when there is no internet. Saved Lookups and the Notebook keep working in every case. Decisions: [Quality bar](../../v1/issues/12-quality-bar.md), [Part 1 setup: the tray app as the backend](../../v1/issues/19-part-1-setup-decisions.md), and the notices table in [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 08 Overview and the small window.

**Status:** ready-for-agent

**From 08:** both windows show the month's cost on the bar from `windows.js`, where $10 and $20 are written once (`REMINDER_AT`, `STOP_AT`); the stop itself belongs in the tray app. Overview's `notice` (`GET /app/api/overview`) says `none`, `key-missing` or `key-rejected`; this ticket adds its other values, and the boxes and the status pill («متوقف») that go with them.

**From 12:** the grey tray icon exists: `TrayApp` makes it once (`GreyCopy`) and shows it while paused, from `ShowSwitches`; the stop and no internet should share that place rather than set the icon on their own. Overview's `notice` now also says `paused`, after the two key problems; each entry of `NOTICES` in `windows.js` names its box's look (`stop`, `off`) and its pill. Pause sends no panel and refuses repeats too ("No panel opens"); this ticket's "a repeat still shows" applies to its own states only.

**From 13:** the app's notifications are new here, and follow the Explanation Language like the rest of the app: their words, in both languages, go in `AppText.cs`, beside the tray menu's and the tooltip's. The panel's lines for the stop and for no internet go in `PANEL_WORDS` (`content/panel.js`), in both languages. Every new text of the windows needs its English in `ENGLISH` (`Pages/language.js`); the tray test `PagesInEnglishTests` checks it.

**From 14:** the app's checks before a Lookup starts are in one place, `ExtensionSettings.WhyNothingStarts` in `TrayServer.cs` (Pause, then a site turned off), and each is answered with one notice (`NoticeReply`). The page closes its panel on those two notices (`paused`, `site-off`) and reads the settings again. The stop and no internet are not like them: a repeat still shows, and the panel shows a line. So they belong after the repeat check, not there.

**From 15:** `ExtensionSettings` is gone. The settings the pages and the windows follow are read once into `ReaderSettings` (`ReaderSettings.cs`): the switches, the choices, the sites turned off and the panel's place. `WhyNothingStarts` is there now, and `ForPages` is what `POST /settings` answers. Both `TrayServer` and `WindowApi` take it.

- [ ] When the month's cost passes $10: one Windows notification (once per month) and a yellow box in both windows until the month ends; nothing in the panel; the tray icon is unchanged.
- [ ] When the month's cost reaches $20: no more model calls until the next month; one Windows notification (once); a red box in both windows; one line in the panel in place of the Explanation; a grey tray icon.
- [ ] The total is checked before every model call; the stop lifts by itself when the new month (UTC) starts.
- [ ] When the API reports that the workspace's spend limit is reached, the app shows the same stop.
- [ ] With no internet: one line in the panel, a yellow box with a "try again" button in both windows, a grey tray icon, and no notification.
- [ ] In every one of these states, a repeat of a saved Lookup still shows its saved answer and the Notebook still opens.
- [ ] A short hand checklist in this ticket covers the Windows notifications and the tray icon's colour.
