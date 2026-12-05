# 14: Turn the dictionary off on a site

**What to build:** the reader can turn the dictionary off on a website with one click in the panel, and turn it back on from the main window. On a site that is off, nothing starts a Lookup and nothing is saved. Decisions: [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 03 The full panel; 07 The app by the clock.

**Status:** ready-for-agent

- [ ] The panel's bottom line has «در این سایت خاموش شود» ("Turn off on this site") beside "Saved to Notebook" and "Not this meaning?". One click turns the site off and closes the panel.
- [ ] On a site that is off, Ctrl+click, double-click and Dictionary Mode start nothing, no panel opens and nothing is saved; this holds for every page of that website.
- [ ] The main window's "Sites turned off" section lists the sites, with an ✕ beside each to turn it back on and a box to add a site by its address.
- [ ] Turning a site back on takes effect in an open page of that site when its tab next gains focus.
