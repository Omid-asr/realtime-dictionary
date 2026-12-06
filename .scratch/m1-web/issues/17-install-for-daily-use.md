# 17: Install for daily use

**What to build:** the reader can use the app every day without a development setup: the tray app is installed as one program with shortcuts, starts with Windows, and the extension works in both Chrome and Edge. Spec: [Milestone 1](../spec.md), "Installing" and "Personal-use flags".

**Blocked by:** 07 The app by the clock.

**Status:** ready-for-agent

**From 07:** a copy that carries its own .NET adds itself to Windows' start list on its own (`Program.CanStartOnItsOwn`); a development copy never does. So the hand check of starting with Windows, in ticket 07's checklist, is done here, on the installed copy.

**From 11:** the tray app uses `DocumentFormat.OpenXml` 3.5.1 and `DocumentFormat.OpenXml.Framework` 3.5.1 (Microsoft's Open XML SDK, MIT) for the backup workbook. Put them in the licence list; MIT asks for its notice to ship with the app.

**From 13:** ticket 13's hand checks of the tray menu in English are done on the installed copy too.

**From 14:** so are ticket 14's: turning a site off from the panel in Chrome and in Edge, and back on from the main window.

**From 15:** and ticket 15's: the panel's own place on a real news page and as a card in a narrow window, a drag in Chrome that Edge follows, and «برگرداندن به جای اول» in the main window. The extension's storage may still hold `panelPosition` from the first build of dragging; the extension hands it to the app once and removes it, so nothing needs doing by hand.

**From 16:** and ticket 16's: no internet, by turning off the Wi‑Fi. Its two notifications ($10 passed, and the stop) and the grey icon of the stop need a month's cost the reader never reaches; show them on a trial copy of the app, on a temporary data folder with a made-up month, with the reader watching, since it puts a second icon in the tray for a minute. The app's settings of this PC now include three months it remembers (`spend-limit-month`, `cost-reminder-announced-month`, `stop-announced-month`); like every setting, they are in the Notebook file and survive a new build.

- [ ] One step builds the tray app as a single self-contained program, puts it in the user's programs folder and makes the Start menu and desktop shortcuts.
- [ ] After installing, the app starts with Windows, and the shortcuts open the main window.
- [ ] Installing a newer build over an older one keeps the Notebook, the settings and the API key.
- [ ] The extension, loaded unpacked, works in Chrome and in Edge against the same tray app, and keeps the same id after a reload.
- [ ] A short note, in plain words, tells the user how to load the extension in each browser (one action at a time).
- [ ] A list of every library and font used, with its licence, shows that each allows a paid app.
- [ ] Hand check written into this ticket: a Lookup works in Chrome and in Edge after a restart of Windows, with no development tools running.
