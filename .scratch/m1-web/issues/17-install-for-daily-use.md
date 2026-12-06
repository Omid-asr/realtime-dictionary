# 17: Install for daily use

**What to build:** the reader can use the app every day without a development setup: the tray app is installed as one program with shortcuts, starts with Windows, and the extension works in both Chrome and Edge. Spec: [Milestone 1](../spec.md), "Installing" and "Personal-use flags".

**Blocked by:** 07 The app by the clock.

**Status:** ready-for-agent

**From 07:** a copy that carries its own .NET adds itself to Windows' start list on its own (`Program.CanStartOnItsOwn`); a development copy never does. So the hand check of starting with Windows, in ticket 07's checklist, is done here, on the installed copy.

- [ ] One step builds the tray app as a single self-contained program, puts it in the user's programs folder and makes the Start menu and desktop shortcuts.
- [ ] After installing, the app starts with Windows, and the shortcuts open the main window.
- [ ] Installing a newer build over an older one keeps the Notebook, the settings and the API key.
- [ ] The extension, loaded unpacked, works in Chrome and in Edge against the same tray app, and keeps the same id after a reload.
- [ ] A short note, in plain words, tells the user how to load the extension in each browser (one action at a time).
- [ ] A list of every library and font used, with its licence, shows that each allows a paid app.
- [ ] Hand check written into this ticket: a Lookup works in Chrome and in Edge after a restart of Windows, with no development tools running.
