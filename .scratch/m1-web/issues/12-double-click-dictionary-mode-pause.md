# 12: Double-click, Dictionary Mode and Pause

**What to build:** the three switches that change how a Lookup starts. Double-click on a word and Dictionary Mode are extra ways in, both off until the reader turns them on; Pause stops every Lookup. Each switch shows in the Lookup settings, the tray menu and the small window, and all three places agree. Ctrl+click keeps working whatever the switches say. Decisions: [How a lookup starts on the PC](../../v1/issues/15-how-a-lookup-starts.md), [Main window and settings](../../v1/issues/20-main-window-and-settings.md); behaviour: `.scratch/v1/prototypes/lookup-trigger.prototype.html`.

**Blocked by:** 03 The full panel; 08 Overview and the small window.

**Status:** resolved

**From 08:** the small window (`Pages/small-window.html`) has room for the three switches between the month's box and its last row, as in the prototype. Pause also needs a value of Overview's `notice` and a grey status pill («موقتاً خاموش»).

- [x] The Lookup settings show a line saying Ctrl+click is always on (no switch), and switches for double-click, Dictionary Mode and Pause. The tray menu shows Dictionary Mode and double-click as ticks, and Pause. The small window has the three switches.
- [x] Double-click is off by default. When on, a double-click on a word starts a Lookup and the browser still selects the word.
- [x] Dictionary Mode is off by default. When on, resting the pointer about 0.7 s on a word starts a Lookup; not again on the same word, and never while the pointer is over the panel.
- [x] Pressing Ctrl twice flips Dictionary Mode and shows a short notice on the page saying whether it is now on or off. Ctrl with another key (Ctrl+C, Ctrl+V), Ctrl with the mouse wheel, and typing in a text box never flip it.
- [x] While Pause is on, nothing starts a Lookup and no panel opens; both windows show a grey box and the tray icon turns grey.
- [x] A switch changed in the app reaches an open page when its tab next gains focus; a switch changed on the page (Ctrl twice) shows at once in the app.
- [x] In Dictionary Mode, resting on a number or empty space does nothing and costs nothing.

## Hand checklist

The agent checked the windows in a hidden browser, on a copy of the reader's own Notebook, and the page in the test browser:

- [x] **The Lookup section** shows «Ctrl + کلیک روی کلمه» with «همیشه روشن», then the three switches with their hints. Each switch turns over and stays turned over when the window is read again.
- [x] **Paused, the main window** shows the grey box in Overview and the grey pill «موقتاً خاموش».
- [x] **Paused, the small window** shows the grey box (without the key button) and the same pill. It grows to fit and still fits on the screen.
- [x] **A switch turned in the small window** shows in the main window.
- [x] **The grey icon**, drawn next to the normal one on a dark taskbar colour, is grey and a little faded.
- [x] **On a page,** Ctrl twice shows «حالت دیکشنری روشن شد» at the top, and a rest on a word then opens the panel.

Left for the reader, on their installed copy once it has this ticket's build (ticket 17):

- [ ] **The tray menu:** a right-click on the icon shows «حالت دیکشنری» and «دوبار کلیک روی کلمه» with a tick when on, and «خاموش کردن موقت». A tick turned in the menu shows in the small window. Ctrl twice on a page changes the tick.
- [ ] **Pause, by the clock:** the icon in the taskbar turns grey. Pointing at it says «دیکشنری: موقتاً خاموش». Turning Pause off brings the usual icon back.
- [ ] **In Chrome and in Edge:**
  - with double-click turned on, a double-click on a word opens the panel;
  - in Dictionary Mode, a short rest on a word opens it;
  - while paused, Ctrl+click on a link opens the link in a new tab.

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 320 passed (the paid test skipped). New: `LookupSwitchesTests.cs` (24), and two in `SavedLookupTests.cs`.
  - **Browser:** 155 passed. They ran on a copy of the extension that uses other ports, because the reader's own tray app was running; nothing of theirs was touched. New: `ways-to-start-a-lookup.spec.js` (24).
- **The Notebook file's tables did not change.** The switches are three rows of `setting`: "paused", "double-click" and "dictionary-mode", each "true" or "false"; none means off.

### How it works

**The switches** (`LookupSwitches.cs`) are read from the Notebook once and then kept in memory. `Set` saves only what changed and then raises `Changed`; `Now` gives all three at one moment.

**In the app:**

- **The tray menu** has «باز کردن پنجره‌ی اصلی», then Dictionary Mode and double-click as ticks, then Pause, then «خروج از برنامه». The prototype's order.
- **The icon** is a grey, slightly faded copy of the usual one while paused, and its tooltip says so.
- **The main window's Lookup section** has a line for Ctrl+click and the three switches. **The small window** has the three switches with the same hints.
- **Overview's `notice`** says `paused` after the two key problems. Both windows then show the grey box and the grey pill.
- **A switch changed anywhere** (menu, window, page) puts the ticks right and tells both open windows to read again.

**Between the app and the extension:**

- `POST /settings` gives the three switches.
- `POST /settings/change` lets a page change Dictionary Mode only (Ctrl twice).
- While paused, Explain, More and Another meaning get one `paused` notice: no model call, nothing saved. That is for a page whose copy of the switches is older than the Pause.
- The trigger the page sends is saved as the Lookup's `started_by` ("ctrl-click", "double-click", "dictionary-mode").

**On the page:**

- **The copy:** the background script keeps one copy of the switches for every page, in the extension's storage. Each page reads it, hears of each change, and asks the background script to read the app again when its tab gains focus or comes into view.
- **Ctrl twice** changes the copy at once and then tells the app. While the app isn't running, the change waits and is sent first when the app next answers. Otherwise the app's older setting would undo it.
- **Double-click:** the left button, no other key, not on the panel or in a text box. The browser still selects the word.
- **Dictionary Mode:** the pointer still (within 4 px) for 0.7 s on a word.
  - The wait ends on a key, a press of the mouse, the wheel, scrolling, the pointer leaving the window, or the window losing focus.
  - Not on the panel or in a text box. A number or empty space starts nothing.
- **Ctrl twice:** two taps of Ctrl alone, each under 0.35 s, the second within 0.45 s of the first.
  - Another key, a press of the mouse, or Ctrl with the wheel in between undoes the taps. So does a tap while typing.
  - The notice shows at the top of the page for about 2 s. It takes no focus and lets clicks through.
- **Only the reader's own hand counts.** Clicks and key presses made up by a page's script start nothing and turn nothing over.

### Decisions made while building

**Pause**

- **The page learns of a Pause** when its tab next gains focus. An open panel then closes.
- **While paused, Ctrl+click on a link is the browser's,** so the link opens in a new tab, as it would without the extension.
- **A repeat of a saved Lookup is refused too.** The notices table says "No panel opens" for Pause. Its line "a repeat still shows its saved answer" fits the other states, where the reader didn't choose to stop.
- **A missing or refused key comes before Pause** in the windows: it is a problem to solve, and Pause is the reader's own choice.
- **The grey box** is in Overview in the main window, as the other boxes are, and in the small window.

**Ctrl twice**

- **It works while paused too.** It turns Dictionary Mode over, ready for when Pause is off, and the notice says «حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است».
- **Turned off, it closes the panel** on that page, as the prototype does.

**Dictionary Mode's "not again on the same word"** is a little stricter than the prototype: it also holds after the panel was closed, until the pointer has rested somewhere else (empty space counts).

**The small window** keeps the prototype's hint under each switch. They fit in its height.

### Review

Two reviewers read the work, one for the code's standards and one for the spec. Fixed:

- **A page's script could turn Dictionary Mode on.** It could also start paid Lookups by making up key presses and clicks. Now only events from the reader's own hand count. A new test sends made-up ones; it fails without the fix.
- **Ctrl twice while paused** did nothing and showed nothing. Now it works, with its own notice.
- **Ctrl twice turning Dictionary Mode off** left an open panel on the page.
- **A change made with Ctrl twice while the app was closed** was undone the next time the app answered. Now it waits and is sent first.
- **After the extension was reloaded,** a page left open kept opening «couldn't explain» panels in Dictionary Mode. Now double-click and Dictionary Mode start nothing there until the page is reloaded. Ctrl twice shows no notice there, since nothing can change.
- **The switches were read from the Notebook** for every Explain and every opening of the tray menu, on the window thread. Now they are kept in memory.
  - The menu no longer reads them again when it opens.
  - The app now listens for changes before it shows them, so a change at start-up isn't missed.
- **Tests:**
  - a tray test for `started_by` with double-click and Dictionary Mode;
  - "a key, a press of the mouse or scrolling during the wait" now tries all three;
  - the notice test now clicks through the notice;
  - the test of the app not running is named for what it checks, and now also checks that the change reaches the app later.
- **Smaller:**
  - one helper for "the panel or where the reader types";
  - one for forgetting Ctrl taps;
  - the switches go out as they are, not copied field by field;
  - two functions no longer share a name;
  - the grey colours are named in the style sheet;
  - comments corrected.

### Left on purpose

- **A More or Another meaning answered `paused`** shows its line in the panel. Unlike Explain, it doesn't make the page read the switches again: that would close the panel the line is in. The page learns of the Pause when its tab next gains focus.
- **A page whose copy is older than the Pause** opens the panel for a moment before the app's notice closes it.
- **The app doesn't check that double-click or Dictionary Mode is on** before it explains: a page with an old copy can start one until its tab next gains focus.
- **A change waiting from a page** is sent even if the reader changed the same switch in the app in between. That takes a closed app, Ctrl twice, the app started again, and a change in its window, all before the page gains focus.
- **The switch rows are written twice,** in the main window and the small window. These are plain pages with no shared parts.
- **A switch changed in a window makes that window read itself twice**: once after its own change, once on the app's message. Both are small local reads.
- **The small window shows no message** when a switch can't be changed; it has no room, and only a broken server causes it. The switch stays as it was.
- **The test helper `settingsKept`** waits 150 ms after the storage has the switches, for the pages to hear of them. A page's copy lives where the tests can't read it.
- **"Pause" is a domain word** with no entry in `GLOSSARY.md` yet. Noted for `/domain-modeling`.

### New wording

- **Tray menu:** «حالت دیکشنری», «دوبار کلیک روی کلمه», «خاموش کردن موقت». Tooltip while paused: «دیکشنری: موقتاً خاموش».
- **The Lookup section (and the small window's switches):**
  - heading «جست‌وجو»;
  - «Ctrl + کلیک روی کلمه» — «راه اصلی. همیشه کار می‌کند، حتی وقتی دو راه پایین روشن‌اند.» — «همیشه روشن»;
  - «دوبار کلیک روی کلمه» — «وقتی روشن است، دوبار کلیک برای انتخاب کردن کلمه هم یک جست‌وجوی پولی حساب می‌شود.»;
  - «حالت دیکشنری» — «تا وقتی روشن است، مکث کوتاه روی هر کلمه یک جست‌وجوی پولی است. با دو بار زدن Ctrl هم روشن و خاموش می‌شود.»;
  - «خاموش کردن موقت» — «تا دوباره روشنش نکنید، هیچ جست‌وجویی انجام نمی‌شود.».
- **The grey box:** «دیکشنری موقتاً خاموش است» — «تا دوباره روشنش نکنید، هیچ جست‌وجویی انجام نمی‌شود.». Pill: «موقتاً خاموش».
- **On the page:** «حالت دیکشنری روشن شد», «حالت دیکشنری خاموش شد», «حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است».
- **In the panel,** for More or Another meaning while paused: «دیکشنری موقتاً خاموش است. آن را در برنامه‌ی دیکشنری دوباره روشن کنید.».
