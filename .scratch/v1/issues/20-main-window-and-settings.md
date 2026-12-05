# Main window and settings

Type: prototype
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

What does the tray app's main window look like, and exactly which settings does it have?

Already decided:

- The app starts once and runs in the background, near the clock, with nothing on screen while reading. Clicking or double-clicking the tray icon opens the main window.
- The main window has a way to open the Notebook ([Notebook model](13-notebook-model.md)).
- Its settings include the Explanation Language (one setting, Persian by default; [Explanation contract](11-explanation-contract.md)), the two opt-in triggers, double-click and Dictionary Mode (Ctrl+click is always on; [How a lookup starts on the PC](15-how-a-lookup-starts.md)), and turning the dictionary off on some sites.
- It shows the month's Lookups, the rejected and Flagged answers, and the cost, with the $10 notice and the $20 stop ([Quality bar](12-quality-bar.md)).
- The settings live in the tray app, and the extension keeps a copy ([Part 1 setup: the tray app as the backend](19-part-1-setup-decisions.md)).

Still open:

- The layout of the main window.
- The exact list of settings. Candidates: putting the panel back in its default place after the reader has dragged it ([Windows capture test](08-windows-capture-test.md)), text size in the panel, starting the app at sign-in, a pause switch.
- Where the $10 notice appears: in the main window, as a Windows notification, in the panel, or more than one.
- How a site is turned off: from the main window, or from the panel while on that site.
- What the main window shows when the tray app can't reach Claude (no internet, or the workspace limit reached).

Make it a rough page to react to, in Persian (right-to-left, Vazirmatn), like the earlier prototypes in `.scratch/v1/prototypes/`.
