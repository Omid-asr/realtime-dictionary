# How a lookup starts on the PC

Type: prototype
Status: open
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
