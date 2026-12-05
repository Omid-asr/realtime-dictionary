# 07: The app by the clock

**What to build:** the tray app becomes a real app the reader can see and control: an icon by the clock, a right-click menu, a main window with a side list, a proper place to enter and replace the API key, starting with Windows, and Exit. The main window's pages are web pages inside the app that use the same local API as the extension. Spec: [Milestone 1](../spec.md), "The two programs" and "Installing"; design: [Main window and settings](../../v1/issues/20-main-window-and-settings.md) and `.scratch/v1/prototypes/main-window.prototype.html` (variant AB).

**Blocked by:** 01 First Lookup, end to end.

**Status:** ready-for-agent

- [ ] The app shows an icon by the clock. A right-click opens a menu with "Open the main window" and "Exit" (later tickets add the other items).
- [ ] The main window opens from the tray menu or by starting the app from its shortcut. Starting the app while it is running shows the same window; there is never a second copy.
- [ ] The main window has the side list Overview, Notebook, Lookup, Panel, Sites turned off, App, with the Persian wording from the prototype. Sections built by later tickets are present but empty.
- [ ] The main window can be dragged and resized, opens at about 900 × 620 the first time, and reopens where and as it was left.
- [ ] The main window closes only with its own ✕ or Exit; a click or right-click on the tray icon never closes it; after it closes, the app keeps running and Lookups keep working.
- [ ] On first start the main window opens on a page that asks for the API key (this replaces ticket 01's simple box). The App section shows that a key is entered, with its last four characters only, and a button to change it.
- [ ] A missing or rejected key gives a clear message in the window and one line in the panel.
- [ ] "Start with Windows" is a switch in the App section, on by default; when Windows starts, the app starts silently with no window.
- [ ] Exit closes everything and removes the tray icon.
- [ ] The windows' requests carry a secret made fresh at each start; requests without it, or with a wrong `Origin` or `Host`, are refused, and the key is never returned by any operation.
- [ ] A short hand checklist in this ticket covers what tests can't: the tray icon, the menu, starting with Windows.
