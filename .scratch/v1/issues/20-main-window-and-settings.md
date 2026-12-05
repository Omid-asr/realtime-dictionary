# Main window and settings

Type: prototype
Status: resolved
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

## Answer

Tested with the throwaway page [prototypes/main-window.prototype.html](../prototypes/main-window.prototype.html) on 2026-12-05. It began with three layouts on a mock Windows desktop: A, a small window by the clock; B, a window with a side list; C, one long page. The user dropped C and asked for A and B together, then refined that over several rounds. What follows is the design the user approved. In the prototype it is variant **AB**, the default.

### Three surfaces

- **The small window** opens with a **click on the tray icon**, by the clock. It shows:
  - whether the app is ready;
  - a button that opens the Notebook;
  - this month's cost on a bar marked at $10 and $20, with the month's Lookups, rejected and Flagged answers;
  - three switches: pause, Dictionary Mode, double-click;
  - a last row that opens the main window.

  It has no settings page of its own. It closes with a click anywhere else, its own ✕, or another click on the icon. It stays by the clock and can't be moved.
- **The tray menu** opens with a **right-click on the tray icon**:
  - Open the main window
  - Dictionary Mode (a tick)
  - Double-click on a word (a tick)
  - Pause
  - Exit

  There is no Ctrl+click item, because Ctrl+click is always on ([How a lookup starts on the PC](15-how-a-lookup-starts.md)). The user asked for one, then dropped it once that was clear.
- **The main window** opens from the tray menu, from the small window's last row, or by starting the app from the Start menu or the desktop icon. If the app is already running, starting it again shows this same window, not a second copy.
  - It is an ordinary window: the user can **drag it** by its title bar, and it reopens where it was left.
  - **It closes only with its own ✕** (or Exit). A click or right-click on the tray icon never closes it: the small window or the menu opens beside it. Closing it leaves the app running by the clock.
  - Its side list: Overview (the first page), Notebook, Lookup, Panel, Sites turned off, App.
- A double-click on the tray icon is not special.
- When Windows starts, the app starts silently, with no window.
- **Exit** closes everything and removes the tray icon. A Lookup on a web page then gets the one line from [Part 1 setup: the tray app as the backend](19-part-1-setup-decisions.md): the app isn't running, open it from the Start menu.

### The Notebook is a section of the main window

The Notebook is the second item in the main window's side list, labelled «دفترچه‌ی کلمه‌ها», not a separate window. The small window's button opens the main window on that section. The user expected the list of looked-up words inside the main window and didn't recognise a bare "Open Notebook" button. This refines [Notebook model](13-notebook-model.md), which said only that an option in the main window opens the Notebook; the Notebook's own design is unchanged, and Overview is still the first page.

### The settings, in full

- **Lookup**
  - **Explanation Language:** Persian or English. **This one setting also sets the language of both windows, the tray menu and the notifications** (the user's proposal). In English they are left-to-right.
  - **Ctrl+click:** one line saying it is always on. No switch.
  - **Double-click on a word:** a switch, off by default.
  - **Dictionary Mode:** a switch, off by default. Pressing Ctrl twice flips the same switch.
  - Double-click and Dictionary Mode are independent: both can be on at once.
  - **Pause:** a switch. While it is on, nothing starts a Lookup.
- **Panel**
  - **Text size:** small, medium or large.
  - **Put the panel back:** a button, for after the user has dragged the panel ([Windows capture test](08-windows-capture-test.md)).
- **Sites turned off:** the list, an ✕ beside each site to turn it back on, and a box to add a site by its address.
- **App**
  - **Start with Windows:** a switch, on by default.
  - **The Anthropic API key:** shown as entered, with a button to change it. **Personal use only:** this row exists because the key lives on the PC ([ADR 0003](../../../docs/adr/0003-tray-app-is-the-part-1-backend.md)) and goes away with a hosted backend.
  - **Exit.**
- **Overview** (shown, not set): the month's Lookups, rejected and Flagged answers and cost on the $10/$20 bar, the share of bad answers ("about 1 in 41"), and the average time to the first view.

### Notices

| What happened | Windows notification | Both windows | Panel | Tray icon |
|---|---|---|---|---|
| Cost passed $10 | Once | A yellow box until the month ends | Nothing | Unchanged |
| Cost reached $20, or the Anthropic workspace limit was hit | Once (the user's addition) | A red box: Lookups stop until the next month | One line in place of the Explanation | Grey |
| No internet | None (Claude's choice: it happens too often) | A yellow box with a "try again" button | One line | Grey |
| Paused | None | A grey box | No panel opens | Grey |

In every case the Notebook still opens, and a repeat of a saved Lookup still shows its saved answer.

### Turning a site off

- **From the panel:** a link at the bottom of the panel, «در این سایت خاموش شود», beside "Saved to Notebook", "Not this meaning?" and "More". One click, with no address to type.
- **From the main window:** type the site's address in "Sites turned off".
- **Turning it back on** is only in the main window's list, because no panel opens on a site that is off.
- On a site that is off, nothing starts a Lookup and nothing is saved.

### Left for the spec

- The English wording of the windows and the menu. The prototype shows them in Persian only.
- Whether Ctrl twice should do anything before Dictionary Mode has ever been switched on from the app. The prototype treats it as the same switch.
- The size of the main window, and whether it can be resized.
- How the API key is entered and replaced.

### The prototype

[`prototypes/main-window.prototype.html`](../prototypes/main-window.prototype.html) is throwaway and stays on `master` like the others. The black bar at the bottom switches the layout (AB, and the earlier A, B and C) and the situation (normal day, $10 passed, $20 reached, no internet, account limit). The Notebook rows, the numbers and the web page are scenery.

Glossary: no new terms. No ADR: every choice here is easy to change later.

**2026-12-05, from the [Milestone 1 spec](../../m1-web/spec.md):** the user asked for the model to be a setting. The Lookup settings gain a row with Haiku 5.5, Sonnet 5.5 and Opus 5.5; Sonnet stays the default.

**2026-12-05, from the [Milestone 1 spec](../../m1-web/spec.md):** the user also asked to be able to add models from other companies (OpenAI, Google, DeepSeek and others). The main window gains a seventh section, "Models", which also takes over the Anthropic key row from App.
