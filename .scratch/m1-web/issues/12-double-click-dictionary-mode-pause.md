# 12: Double-click, Dictionary Mode and Pause

**What to build:** the three switches that change how a Lookup starts. Double-click on a word and Dictionary Mode are extra ways in, both off until the reader turns them on; Pause stops every Lookup. Each switch shows in the Lookup settings, the tray menu and the small window, and all three places agree. Ctrl+click keeps working whatever the switches say. Decisions: [How a lookup starts on the PC](../../v1/issues/15-how-a-lookup-starts.md), [Main window and settings](../../v1/issues/20-main-window-and-settings.md); behaviour: `.scratch/v1/prototypes/lookup-trigger.prototype.html`.

**Blocked by:** 03 The full panel; 08 Overview and the small window.

**Status:** ready-for-agent

**From 08:** the small window (`Pages/small-window.html`) has room for the three switches between the month's box and its last row, as in the prototype. Pause also needs a value of Overview's `notice` and a grey status pill («موقتاً خاموش»).

- [ ] The Lookup settings show a line saying Ctrl+click is always on (no switch), and switches for double-click, Dictionary Mode and Pause. The tray menu shows Dictionary Mode and double-click as ticks, and Pause. The small window has the three switches.
- [ ] Double-click is off by default. When on, a double-click on a word starts a Lookup and the browser still selects the word.
- [ ] Dictionary Mode is off by default. When on, resting the pointer about 0.7 s on a word starts a Lookup; not again on the same word, and never while the pointer is over the panel.
- [ ] Pressing Ctrl twice flips Dictionary Mode and shows a short notice on the page saying whether it is now on or off. Ctrl with another key (Ctrl+C, Ctrl+V), Ctrl with the mouse wheel, and typing in a text box never flip it.
- [ ] While Pause is on, nothing starts a Lookup and no panel opens; both windows show a grey box and the tray icon turns grey.
- [ ] A switch changed in the app reaches an open page when its tab next gains focus; a switch changed on the page (Ctrl twice) shows at once in the app.
- [ ] In Dictionary Mode, resting on a number or empty space does nothing and costs nothing.
