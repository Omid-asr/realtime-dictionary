# 14: Turn the dictionary off on a site

**What to build:** the reader can turn the dictionary off on a website with one click in the panel, and turn it back on from the main window. On a site that is off, nothing starts a Lookup and nothing is saved. Decisions: [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 03 The full panel; 07 The app by the clock.

**Status:** resolved

**From 12:** every page already keeps a copy of the app's switches (Pause, double-click, Dictionary Mode) in the extension's storage, read again from the app whenever a tab gains focus (`content/settings.js`, `keepSettingsFromTray` in `background.js`, `POST /settings`); the list of sites turned off can ride on the same copy. While paused, the app also answers Explain, More and Another meaning with one `paused` notice, for a page whose copy is old; a site turned off needs the same guard.

**From 13:** the page's copy of the settings also has the Explanation Language and the text size now (`PageSettings` in `tray-client.js` and `content/settings.js`; `PageSettings.Of` in the tray app). The panel's own words are in `PANEL_WORDS` in `content/panel.js`, one set per language: the new link needs its English there, "Turn off on this site". The Sites section's words need their English in the windows' table, `ENGLISH` in `Pages/language.js`; the tray test `PagesInEnglishTests` fails while any Persian text of the windows has none.

- [x] The panel's bottom line has «در این سایت خاموش شود» ("Turn off on this site") beside "Saved to Notebook" and "Not this meaning?". One click turns the site off and closes the panel.
- [x] On a site that is off, Ctrl+click, double-click and Dictionary Mode start nothing, no panel opens and nothing is saved; this holds for every page of that website.
- [x] The main window's "Sites turned off" section lists the sites, with an ✕ beside each to turn it back on and a box to add a site by its address.
- [x] Turning a site back on takes effect in an open page of that site when its tab next gains focus.

## Hand checklist

The agent checked the main window in a hidden browser, on a copy of the reader's own Notebook (which the app brought up to the new version on the way), and the panel in the test browser:

- [x] **The Sites section, empty,** says «هیچ سایتی خاموش نیست.» under its line on what a site turned off means, with the box and «افزودن» under it, and the line on the panel's link at the end.
- [x] **Adding a site:** "https://www.Example.com/stories/job-offer", typed and Enter, shows as "example.com"; "bbc.co.uk" goes above it (A to Z). The same site typed again ("www.example.com") is not listed twice. The box empties after each.
- [x] **The two error lines:** «افزودن» with the box empty says «نشانی سایت را بنویسید.»; "my site" says «این نشانی یک سایت نیست.» and stays in the box to be corrected.
- [x] **✕ turns a site back on,** hides an error line left from before, and keeps the keyboard in the list: on the next site's ✕, or in the box once the list is empty, also when the window draws itself again after the app's change. The list is the same after the window is read again.
- [x] **A long site name** wraps inside its row, with a gap before its ✕, in a narrow window.
- [x] **English chosen,** the section reads "Sites turned off", "No site is turned off.", "Add", the two error lines in English, and each ✕ says "Turn back on". No Persian word is left.
- [x] **On a page,** the panel's bottom line has «در این سایت خاموش شود» once the answer has come, not while it is on its way. It stands under «این معنی نیست؟», at the end of the line; «در دفترچه ذخیره شد» is at its start. In English, "Turn off on this site", left-to-right. Seen in screenshots.

Left for the reader, on their installed copy once it has this ticket's build (ticket 17):

- [ ] **In Chrome and in Edge:** on a website, open a panel and click «در این سایت خاموش شود». The panel closes. Ctrl+click and double-click on that site do nothing, on another page of it too. Another website still works.
- [ ] **In the main window,** «سایت‌های خاموش» lists that site. Click its ✕, go back to the site's tab, and Ctrl+click works again.

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 400 passed (the paid test skipped). New: `SitesOffTests.cs` (51).
  - **Browser:** 175 passed. They ran on a copy of the extension that uses other ports, because the reader's own tray app was running; nothing of theirs was touched. New: `turn-off-on-a-site.spec.js` (10).
- **The Notebook file's tables changed:** a new table, `site_off`, and the file's version is 6. One row per website: `id`, `created_at`, `changed_at`, `device_id`, `owner_id`, `deleted` (as every record has, ready for syncing) and `site`. A site turned back on keeps its row, marked deleted; turned off again, the same row is used. An older file gets the table, empty, when the app opens it.

### How it works

**A site** is a host, in lower case, without "www." in front ("www.example.com" is "example.com"; "www.com" stays). It covers its own pages and those of every host under it: "example.com" covers "news.example.com" too, but not "notexample.com". The app (`SitesOff.cs`) and the page (`isSiteOff` in `content/settings.js`) compare a page's host with the list the same way. Names of the web are kept in their ASCII form, as the browser gives them.

**The panel's link.** «در این سایت خاموش شود» is at the end of the bottom line, under «این معنی نیست؟», once the answer has come, or a notice in its place. One click of the reader's own hand:

1. closes the panel;
2. puts the site in the page's copy of the settings at once, so nothing starts on this page or the website's other open pages;
3. tells the app, which saves it. The extension takes the site from the tab's own address and names it as the app does, so a page can only turn off its own site.

While the app isn't running, the change waits in the extension, as Ctrl twice does (ticket 12), and reaches the app when it next answers.

**The main window's Sites section** lists the sites A to Z, each with ✕ to turn it back on, and has a box to add a site by its address, typed with or without "https://", "www.", a path or a port.

**On a site that is off,** Ctrl+click, double-click, a rest of the pointer in Dictionary Mode and Ctrl twice do nothing; Ctrl+click on a link is the browser's again. The app checks too, for a page whose copy is old: Explain, More and "Not this meaning?" get one `site-off` notice, nothing is asked of Claude and nothing is saved. The page then closes its panel and reads the settings again. More and "Not this meaning?" say which site the panel is on, for the app to check. Pause comes first: while paused, the notice is `paused`.

**Turned back on** in the main window, a site works again in an open page when its tab next gains focus, as the switches do.

### Decisions made while building

- **The site turned off from a panel is the page's own host,** less "www.". On "news.example.com" only that host is turned off; typing "example.com" in the main window turns off every host of it. Finding a website's main name from any of its hosts takes a list of every country's endings ("bbc.co.uk"), which the app doesn't have.
- **A site covers every host under it,** so "every page of that website" holds for "www." and the website's other hosts once the reader turns off its main name.
- **Ctrl twice does nothing on a site that is off,** not even turning Dictionary Mode on or off: nothing of the dictionary happens there.
- **The link comes when the answer has ended,** not while it is on its way: a Lookup asked for before the site was turned off would still be saved. With a notice in place of an answer (the app isn't running, the text isn't English), it is there at once.
- **The two links stand one under the other** at the end of the bottom line, so «در دفترچه ذخیره شد» keeps its place at the start. The prototype has them all on one line that wraps; at the panel's width, the line would wrap anyway.
- **The link is grey,** quieter than «این معنی نیست؟»: it is about the site, not the answer, and seldom wanted.
- **The list is the reader's, not this PC's:** each site is a record ready for syncing, unlike the switches, which are settings of one PC.
- **More or "Not this meaning?" on a panel left open on a site turned off since** closes the panel, as the click on the link does.
- **A site in a waiting change that the app can't read is left out,** not refused, so the rest of the change is not stuck in the extension forever.

### Review

Two reviewers read the work, one for the code's standards and one for the spec. Fixed:

- **The link was there while the answer was on its way,** so a click then turned the site off with the Lookup still to be saved. It now comes when the answer has ended.
- **While the app wasn't running, a site turned off on a page of "www." kept the "www."** in the page's copy, so the website's pages without it still worked until the app answered. The extension now names the site as the app does.
- **A script of the page could click the panel's links,** which are in its reach, and turn its own site off for good. The panel's links, and "couldn't explain this, click to try again", now answer only the reader's own clicks, as Ctrl+click already did. That also stops a page from asking for More or another meaning, which cost money.
- **The keyboard left the list after ✕** when the app told the window of the change and the window drew the list again. The list is drawn again only when it changed.
- **The fake tray app named "www.com" as "com";** the app keeps "www.com". It names sites as the app does now.
- **`GLOSSARY.md`:** a new entry, "Site turned off".
- **Smaller:**
  - the app's check is named `WhyNothingStarts`, as it gives the reason;
  - `SitesOff.Change` no longer gives back a yes that was always yes;
  - the panel's three links share one style (`.link`);
  - the pages' three messages to the background script go through one function, `tellBackground`.

### Left on purpose

- **More or "Not this meaning?" already on its way** when the site is turned off still finishes in the app and is saved, as one whose panel is closed is.
- **The reader may type any host,** even a single word such as "localhost" or "com". "com" turns the dictionary off on every site ending in ".com"; ✕ turns it back on.
- **The small window and the tray menu have no list of sites;** the spec puts it in the main window only.
- **A new setting of the pages is written in about a dozen places:** its first value in three (the background script, the pages, the fake tray app), its checks in two, its types in three. The background script is a module and the pages' scripts are not, so they share no code; ticket 13 left the same.
- **The switches, the choices and the sites turned off travel together** into the windows' API and the pages' settings. Each changes for its own reasons, and they are bundled where they are used together, in `ExtensionSettings`.
- **`Notebook.TurnSiteOff` uses the earliest row again as `MarkKnown` does.** Two tables, two short methods; one shared helper would hide which table each changes.

### New wording

- **The Sites section:** «در این سایت‌ها <kbd>Ctrl</kbd> + کلیک هیچ کاری نمی‌کند و چیزی هم ذخیره نمی‌شود. با ✕ دوباره روشن می‌شود.» — «هیچ سایتی خاموش نیست.» — «افزودن» — «راه دیگر: وقتی در همان سایت هستید، از پایین پنل «در این سایت خاموش شود» را بزنید.» The ✕: «روشن کردن دوباره». The error lines: «نشانی سایت را بنویسید.», «این نشانی یک سایت نیست.».
- **The panel:** «در این سایت خاموش شود», "Turn off on this site".
- **English:** the windows' table in `Pages/language.js`; the panel's words in `extension/src/content/panel.js`.
