# 17: Install for daily use

**What to build:** the reader can use the app every day without a development setup: the tray app is installed as one program with shortcuts, starts with Windows, and the extension works in both Chrome and Edge. Spec: [Milestone 1](../spec.md), "Installing" and "Personal-use flags".

**Blocked by:** 07 The app by the clock.

**Status:** resolved

**From 07:** a copy that carries its own .NET adds itself to Windows' start list on its own (`Program.CanStartOnItsOwn`); a development copy never does. So the hand check of starting with Windows, in ticket 07's checklist, is done here, on the installed copy.

**From 11:** the tray app uses `DocumentFormat.OpenXml` 3.5.1 and `DocumentFormat.OpenXml.Framework` 3.5.1 (Microsoft's Open XML SDK, MIT) for the backup workbook. Put them in the licence list; MIT asks for its notice to ship with the app.

**From 13:** ticket 13's hand checks of the tray menu in English are done on the installed copy too.

**From 14:** so are ticket 14's: turning a site off from the panel in Chrome and in Edge, and back on from the main window.

**From 15:** and ticket 15's: the panel's own place on a real news page and as a card in a narrow window, a drag in Chrome that Edge follows, and «برگرداندن به جای اول» in the main window. The extension's storage may still hold `panelPosition` from the first build of dragging; the extension hands it to the app once and removes it, so nothing needs doing by hand.

**From 16:** and ticket 16's: no internet, by turning off the Wi‑Fi. Its two notifications ($10 passed, and the stop) and the grey icon of the stop need a month's cost the reader never reaches; show them on a trial copy of the app, on a temporary data folder with a made-up month, with the reader watching, since it puts a second icon in the tray for a minute. The app's settings of this PC now include three months it remembers (`spend-limit-month`, `cost-reminder-announced-month`, `stop-announced-month`); like every setting, they are in the Notebook file and survive a new build.

- [x] One step builds the tray app as a single self-contained program, puts it in the user's programs folder and makes the Start menu and desktop shortcuts.
- [x] After installing, the app starts with Windows, and the shortcuts open the main window.
- [x] Installing a newer build over an older one keeps the Notebook, the settings and the API key.
- [x] The extension, loaded unpacked, works in Chrome and in Edge against the same tray app, and keeps the same id after a reload.
- [x] A short note, in plain words, tells the user how to load the extension in each browser (one action at a time).
- [x] A list of every library and font used, with its licence, shows that each allows a paid app.
- [x] Hand check written into this ticket: a Lookup works in Chrome and in Edge after a restart of Windows, with no development tools running.

## Hand checklist

The agent checked these on trial copies of the installed app (`install.ps1 -TrialDataFolder`), each with a temporary data folder holding a copy of the reader's Notebook and a made-up key, beside the reader's own running copy, which was never touched:

- [x] **The install step:** one run built the single program (171 MB) in a temporary folder, put it in its programs folder with `THIRD-PARTY-NOTICES.md` and the nine licence texts, made its shortcut (the program, its folder and its icon), and started it. It took 39 seconds. The temporary folder was removed, and the project's own build folders were left as they were.
- [x] **The installed program runs on its own .NET:** it answers on its port; the main window draws the page that asks for the key; an Explain reaches Anthropic (the made-up key comes back refused, as it should).
- [x] **Installing again over the running copy:** the running copy was asked to exit and closed by itself; the new build took its place and started. The Notebook (19 Lookups, in the older format the reader's copy still uses) was brought to the current format and kept its 19 Lookups and its setting; the key file was unchanged.
- [x] **The request to exit** waits until the running copy is gone (2 seconds), and ends at once when none runs.
- [x] **A trial copy stays out of the way:** it listens on its own port (49613; the reader's copy kept 47613), and Windows' start list gained no entry.
- [x] **Both browsers:** the whole browser test suite in Edge (200 passed; the one that failed expected the extension to say "Chrome", and Edge rightly says "Edge": the test now expects the browser it runs in). The extension has the id the tray app answers in Chrome and in Edge, on a fresh profile each time.

Left for the reader, on their own PC:

- [ ] **Install.** Double-click `install.cmd` in the project's folder. The app running now is a development copy that doesn't know the install step's request to exit, so it is closed after about 20 seconds. Then the installed app opens its main window, on Overview: the key is kept.
- [ ] **The shortcuts.** «Realtime Dictionary» in the Start menu, and on the desktop, opens the main window.
- [ ] **Starting with Windows** (ticket 07). Sign out and in: the icon is by the clock, and no window opens. Turn «اجرا با روشن شدن ویندوز» off, sign out and in: the app doesn't start. Turn it on again.
- [ ] **Edge.** Load the extension in Edge, following `INSTALL.fa.md`.
- [ ] **After a restart of Windows,** with no development tools open: Ctrl+click a word in Chrome and in Edge. The panel shows its meaning, and the Notebook lists it.
- [ ] **A reload of the extension.** On `chrome://extensions`, click the round arrow on Realtime Dictionary, reload a page, and Ctrl+click a word: it still works. (The test browser can't check this: an unpacked extension that reloads itself doesn't come back there.)
- [ ] **The hand checks carried over** to the installed copy, each written in its own ticket:
  - ticket 12: the tray menu's ticks, Pause's grey icon, and in both browsers double-click, Dictionary Mode and Ctrl+click on a link while paused;
  - ticket 13: the tray menu in English, an English panel in both browsers, Haiku and Opus once each;
  - ticket 14: turning a site off from the panel in both browsers, and back on from the main window;
  - ticket 15: the panel's own place on a news page and as a card in a narrow window, a drag in Chrome that Edge follows, «برگرداندن به جای اول»;
  - ticket 16: no internet, by turning off the Wi‑Fi; and the two notifications and the stop's grey icon, shown on a trial copy with the reader watching.

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 444 passed (the paid test skipped). New: `AppCopyTests.cs` (6), and `ThirdPartyNoticesTests.cs` (2), which fails when a package the app is built with is missing from the licence list or listed at another version, or when a licence text the list names is missing.
  - **Browser:** the whole suite in Edge, for the first time (`RTD_TEST_BROWSER=msedge`): 200 passed and one failed, as told above; after the fix, `first-lookup.spec.js` and the new `the-extension-id.spec.js` passed in Chrome and in Edge (15 each). The extension's own code didn't change in this ticket.
- **The Notebook file's tables did not change.**

### How it works

**`install.cmd`**, in the project's folder, runs `tray/install.ps1`, which:

1. builds the app with the .NET 10 SDK as one program that carries its own .NET (in a temporary folder, so the project's build folders stay as they were);
2. starts the new program with `--exit`: it asks the running copy to exit, as its own Exit does, and waits until it is gone. A build from before this ticket doesn't hear the request; after 20 seconds the reader's own copy is stopped (only a copy in this Windows session, and never a trial copy);
3. copies the program into `%LOCALAPPDATA%\Programs\Realtime Dictionary`, with `THIRD-PARTY-NOTICES.md` and a `licenses` folder. If the copy fails, the program that was there is started again;
4. makes the «Realtime Dictionary» shortcuts in the Start menu and on the desktop;
5. starts the app, which opens its main window. Being a copy that carries its own .NET, it puts itself in Windows' start list (ticket 07).

The reader's data folder, `%LOCALAPPDATA%\RealtimeDictionary`, is never touched: the Notebook, the settings and the key are where they were, and a newer build opens them as they are (bringing the Notebook to its format, as every start does).

**A trial copy** (`install.ps1 -TrialDataFolder <folder>`, or the program with `--trial-data-folder <folder>`): its data, program and shortcut all go in that folder. It runs beside the reader's own copy as a copy of its own (its signals are named after its folder), listens on ports the extension doesn't look at, starts in the background, and never goes in Windows' start list. It is how an agent tries a real build.

**The licence list** is `THIRD-PARTY-NOTICES.md`, in the project and beside the installed program. The licence texts are in `tray/licenses/` and, for the font, `extension/src/fonts/`.

**Notes for installing:** `INSTALL.md`, and in Persian `INSTALL.fa.md` (with the English names of buttons each alone on its own line).

### Decisions made while building

- **One program, not compressed.** Compressed it would be 69 MB instead of 171 MB, but it unpacks itself into memory at every start and uses about 175 MB of memory instead of 69 MB. Disk is cheaper than memory for an app that runs all day.
- **The install step builds on the reader's PC**, from the project's folder, with the .NET 10 SDK: there is no download to give yet. Publishing a built program (a GitHub release) is for when the project is published.
- **The running copy is asked to exit, not stopped,** so it ends as its own Exit ends it. Only a copy that doesn't close in 20 seconds is stopped, which is what the reader's development copy needs, once.
- **The extension's id needed no change:** the key in its manifest fixes it, in Chrome and in Edge alike. The browser tests can run in either.
- **Every licence here allows a paid app** (MIT, Apache 2.0, the WebView2 SDK's BSD-style licence, public domain, and the SIL Open Font License for the font). The list says what each asks, and points to ADR 0003 for what else has to change before selling.

### Review

Two reviews ran: one against the project's standards, one against this ticket.

- **Fixed after the reviews:**
  - A trial copy listened on the extension's ports, so the reader's browser could have sent its Lookups to it. It now listens on ports of its own.
  - Given only a trial folder, the install step put the trial build in the reader's programs folder and rewrote the reader's shortcuts. A trial copy's program and shortcuts now go in its own folder.
  - The fallback that stops a copy that won't close stopped every copy of the program; it now stops only the reader's own, in this Windows session.
  - The name of a trial copy's signals was worked out twice, in the program and in the install step. The program now says itself whether the copy closed (`--exit` waits, and its exit code says), so the install step needs no name. A test checks how a start finds its copy (`AppCopy`).
  - `--trial-data-folder` with no folder after it started the reader's own copy (and with `--exit` would have closed it). It now starts nothing.
  - The build ran in the project's own build folders, which a licence test reads; it now runs in a temporary folder. A build that fails leaves nothing behind, and a failed copy starts the old program again.
  - A path ending in `\` was read wrongly once quoted; the backslash is now doubled, and the program drops a trailing one.
  - The Anthropic SDK also ships an MIT licence for its code from before version 13; it is now in the list and the folder. The .NET row no longer names one patch version, which the next SDK would make wrong.
  - The notes: one action per step, and where Developer mode is said without left or right, which a Persian browser turns around. The Persian note has no English words inside its sentences.
  - The WebView2 Runtime is not part of every Windows 10; the list says where it comes from.
- **Left as they are:**
  - `TrayServer.AppName` names the data folder, the signals, the start entry and the health check. Renaming the app would move the Notebook out of reach; it isn't going to be renamed.
  - `TrayApp` takes its two signals side by side, each with its own name and comment.
  - `RTD_TEST_BROWSER` is explained in `extension/tests/support/browser.js`, not in `CLAUDE.md`.

### Left on purpose

- **No installer package, no code signing,** as the spec says: Windows may say it protected the PC on the first run of `install.cmd`, and the note tells what to click.
- **A copy that doesn't close in 20 seconds is stopped.** For a current build that would only be one stuck in the middle of something; the Notebook's database survives being stopped.
- **A reload of the extension** is checked by hand: in the test browser, an unpacked extension that reloads itself doesn't come back.

### New wording

- **The install step** (English only, in the black window): "Building the app. The first time this takes a few minutes...", "Closing the app if it is running. This can take half a minute...", "Installed in …, and started.", "It has shortcuts in the Start menu and on the desktop, and Windows starts it when you sign in." Its errors: "The .NET 10 SDK is not installed. Install it from https://dot.net, then run this again.", "The build failed. Nothing was installed.", "The running app did not close. Exit it from its icon by the clock, then run this again.", "The new program could not be put in place, so the app that was there was started again."
- **The program,** started with `--trial-data-folder` and no folder: "--trial-data-folder needs a folder after it."
- **`INSTALL.md` and `INSTALL.fa.md`.** No new words in the windows or the panel.
