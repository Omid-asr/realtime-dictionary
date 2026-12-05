# How a lookup starts on the PC

Type: prototype
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

The user points at a word instead of selecting it ("point, don't select"), but **pointing alone must never open the popup**: resting the mouse on text is part of normal reading. So what deliberate action starts a Lookup on the PC, both on web pages (Chrome, Edge) and in the Windows readers (Acrobat, Foxit, the Kindle app, Thorium)?

Build a throwaway test web page with real text (sentences from `notes/hard-sentences.md`) and let the user try a few triggers, for example:

- point and press a key once (which key: a function key, a rarely used key, a double-press of Ctrl or Alt)
- hold a key while pointing, and the popup shows while it's held
- point and click the middle mouse button or a mouse side button
- a "dictionary mode" switch: turn it on, and then a short rest on a word opens the popup until it's switched off

Check each trigger for: no accidental popups while reading, scrolling, selecting or typing; no clash with the readers' own shortcuts or with Ctrl+C; one hand; and how it closes again. The popup on Windows can't receive keys (see [research/windows-capture.md](../research/windows-capture.md)), so a key-based trigger may also be the way to close it. Prior art: [research/prior-art.md](../research/prior-art.md) ("explicit triggers win over hover", and don't use Shift).

The trigger on the phone is decided separately, once "Android: point at a word without selecting" is resolved.

## Comments

**2026-12-04, the user's wish (raised during "Explanation contract"):** while reading, nothing of the app is on screen. The app starts once and runs in the background, in the system tray. A Lookup starts with a mouse action the user picks in the app's settings, for example **Ctrl+click** or a **plain click**. Test both. A plain click is also how a reader places the cursor, follows a link or starts a selection, so check it carefully for accidental Lookups.

**2026-12-04, from [Part 1 architecture](18-part-1-architecture.md):** on web pages the panel lives inside the page, so the extension catches Esc and clicks itself; "the popup can't receive keys" is a part 2 (Windows readers) problem. The trigger the user picks is a tray-app setting that the extension keeps a copy of. One case to settle in the spec: a trigger while the tray app isn't running shows a one-line message ([ticket 19](19-part-1-setup-decisions.md)).
**2026-12-05, from [Main window and settings](20-main-window-and-settings.md):** the tray menu (right-click on the tray icon) has a tick for Dictionary Mode and a tick for double-click, and the small window by the clock has the same two switches. They are independent: both can be on. There is no Ctrl+click item, since it is always on. A **Pause** switch stops every trigger, Ctrl+click included, until it is turned off.

## Answer

Tested with the throwaway page [prototypes/lookup-trigger.prototype.html](../prototypes/lookup-trigger.prototype.html), on mock web-page text made of the reviewed sentences. It has five triggers, switchable with the black bar: A Ctrl+click, B plain click, C point and press Ctrl twice (or the right Ctrl once), D the middle or a side mouse button, E dictionary mode (rest on a word). It also has a log of every Lookup and every action that didn't start one. "Hold a key while pointing" was left out: prior art reports random popups, and every word passed over would be a paid Lookup. The user tried them and chose (2026-12-04):

**Ctrl+click starts a Lookup.** The user holds Ctrl and clicks the word. It is the default and always works. It takes two hands, which the user accepted.

- **On a link,** Ctrl+click looks the word up and the link doesn't open. To open a link in a new tab, use a middle click or right-click → open in new tab.
- **Closing,** as decided in [Popup design](05-popup-design.md): Esc, or a plain click outside the panel.

**Two extra triggers in the settings, both off by default:**

- **Double-click a word** starts a Lookup. Off by default because double-click is also how a word is selected for copying (prior art: Mate Translate). When it is on, double-clicking to select also costs a Lookup.
- **Dictionary Mode:** a switch the user turns on when they want Lookups without clicking. While it is on, resting the pointer on a word for about 0.7 s starts a Lookup. Every rest on a new word is a paid Lookup. It is switched on and off by pressing Ctrl twice; the tray menu may also offer it, which is a detail for the spec. This is the one exception to "pointing alone never opens the popup", and the user opts into it.

These are extra ways in, not replacements: Ctrl+click keeps working whatever the settings say.

**Not chosen:** plain click (B), point and press a key (C), and the middle or side mouse button (D).

**What this means for later work**

- **Part 1 (Chrome, Edge):** the extension's script in the page catches Ctrl+click and double-click, and stops the browser opening a link on Ctrl+click. Dictionary Mode's Ctrl-twice switch must ignore Ctrl+C, Ctrl+V, Ctrl+scroll and typing in text boxes; the prototype shows that this works.
- **Windows readers (part 2, [Windows capture test](08-windows-capture-test.md)):** the tray app needs a low-level mouse hook. On Ctrl+click it swallows the click, so the reader never sees it, and focus stays in the reader. Check in each reader that nothing else reacts to Ctrl+click, that double-click (if on) still selects normally, and what Dictionary Mode's OCR-on-rest costs in speed.
- **Phone (part 3):** still decided separately.
