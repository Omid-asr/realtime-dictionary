# 07: Double-click, Dictionary Mode and Ctrl twice in the reading apps

**What to build:** the two opt-in triggers work in the Windows reading apps as they do on web pages, and Ctrl twice flips Dictionary Mode while a reading app is in front, with a short notice by the pointer. Spec: [Milestone 2](../spec.md), "The hooks", and stories 21–24.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [x] **Double-click** (when the reader turned it on): a double-click on a word in a reading app starts a Lookup of that word, and the reading app still gets both clicks and selects the word. The app grabs the window at the first click and reads it only if a second click follows within the system's double-click time and distance, so the selection colour never spoils the reading.
- [x] **Dictionary Mode** (when on): after the pointer moves and then rests about 0.7 s on a word over a reading app that is on (in front or not), a Lookup starts. Nothing on empty space, not again on the same word, never while the pointer is over the panel.
- [x] **Ctrl twice** (two presses and releases of Ctrl alone within the system's double-click time, nothing else in between) flips Dictionary Mode while a reading app that is on is in front. Ctrl with another key, with a button or with the wheel never flips it, and always reaches the reading app.
- [x] **The notice by the pointer:** a small topmost window that never takes focus shows, for a moment, the same wording as the page's notice, in the Explanation Language.
- [x] Both triggers follow Pause and the reading apps turned off; each Lookup records its trigger.
- [x] **Seam 1:** tests with the test's clock: a double-click grabbed at the first click and read only after the second; the 0.7 s rest, empty space, the same word, over the panel; Ctrl twice, and Ctrl+C, Ctrl+wheel and a slow second Ctrl that don't flip it; the notice's place and wording.

## Hand checklist

For the agent, on the real programs:

- [ ] Double-click in Foxit on blue-selected text: the right word (the capture test's 8 of 8 after the first-click grab).
- [ ] Dictionary Mode in Thorium: a rest on a word opens the panel; a rest on the margin doesn't.
- [ ] Ctrl twice in Acrobat: the notice by the pointer, and Dictionary Mode flipped in the small window too.

## Comments

**2026-12-07, found in ticket 04 (the Kindle app at 175%).** A plain double-click on a word selects it and shows the Kindle app's own menu just above the word (Highlight, Note, Copy, Share) and its Dictionary card below it. The panel at its saved place (the window's top right) did not cover the menu; with no saved place, a card placed by the sentence could land on the Dictionary card: check that here. A Ctrl+click over the selected word read "oundation" for "foundation", and the Dictionary card's text was read too (31 lines): the picture must be the one taken at the first click, as planned.

**2026-12-08, first session: built, all but the hand checks (committed).**

What changed:
- **The hooks' events carry Windows' own time** (`MouseEvent.Time`, `KeyEvent.Time`), and `IDesktop` gives the double-click time and distance as the reader set them in Windows (`GetDoubleClickTime`, half of `SM_CXDOUBLECLK`/`SM_CYDOUBLECLK` either way), and shows a notice by the pointer.
- **Double-click** (`ReadingAppLookups.PressedAt`): a plain left press (no Shift, Ctrl, Alt or Windows key, not on the panel) over a reading app that is on takes the window's picture at once, and what is lit goes first. A second press within the time and distance starts a Lookup with that first picture; any other press lets it go. Both clicks always reach the reading app. The book title is asked at the second press.
- **Dictionary Mode**: the pointer must move, then rest 0.7 s (a drift of 4 pixels is still resting, as on the pages); a button held, a key or the wheel ends the rest. The rest is timed on the app's clock (`TrayServerOptions.Clock`). Over the panel, on empty space, and on the word of the last Lookup, nothing starts.
- **The same word** is the same window, the boxes overlapping, and the text not moved since (no wheel or scrolling key in between): read again, a word's box may differ by a pixel and a letter may be misread, so its text isn't compared. A rest anywhere else, on empty space or another word, lets it be looked up again (a repeat, with no new call). The word of a Ctrl+click or a double-click counts too.
- **Ctrl twice** (`ReadingSide/CtrlTaps.cs`): counted as Windows counts a double-click: the second press within the double-click time of the first, and each let go within that time of its press. Another key, a click or the wheel, with Ctrl held or between the taps, makes no Ctrl twice; every key reaches the program. It flips Dictionary Mode only while a reading app that is on is in front (not in Chrome or Edge: the extension has its own there). A press of Ctrl has the window in front looked at, so a reading app already in front before the app listened hears it. While paused it is flipped all the same, and the notice says so, as on the pages. Turned off, it closes the panel, as on the pages.
- **The notice** (`Ui/NoticeWindow.cs`): a layered, topmost, no-activate window just under the pointer (above it at the bottom of the screen), whole on the pointer's monitor, gone after 1.8 s. Its wording is the pages' own (`AppText`, checked against `DICTIONARY_MODE_NOTICES` in `main.js`), in the Explanation Language. The font is Windows' Segoe UI, not the pages' Vazirmatn. When the hooks never heard the mouse, it stands in the middle of the window in front.
- `LookupSwitches.FlipDictionaryMode` flips it in one step, for Ctrl twice and the tray menu both.
- A Ctrl or a mouse button let go where the hooks hear nothing (the lock screen) is asked of Windows, so it isn't taken as held forever.
- `TestClock`'s timers now go off when a test moves the clock. `ModelAccess`'s one-minute timer goes off too; the suite passes.

The tests (seam 1):
- `ReadingAppDoubleClickTests`, 10: the trigger saved; the picture from the first click; too slow; too far; as slow and as far as allowed; empty space; double-click off; paused; a reading app turned off; another program.
- `ReadingAppDictionaryModeTests`, 17: a rest on a word; too short; a drift and a new rest; empty space; the same word, and a repeat after a rest elsewhere; the same place after the text moved; the word of a Ctrl+click; over the panel; not in front; a button held; a button let go unheard; a key, the wheel and a click; off; paused while resting; a reading app turned off.
- `ReadingAppCtrlTwiceTests`, 24: on, with the notice and the setting saved; off; English; paused; the six wordings against `main.js`; Ctrl+C, Ctrl+wheel and Ctrl+right-click; a key between; a second press too late; Ctrl held too long; taps as slow as allowed; Chrome and Explorer in front; a reading app turned off; a reading app that came to the front, and one in front from the start, where the pointer never was; a Ctrl let go unheard; turning it off closes the panel.
- One older test changed: in `ReadingAppLookupTests`, the reading app not seen yet now has another program in front, since a press of Ctrl has the window in front looked at.

Checks: `dotnet test tray` passed three times: 779, plus 1 skipped by design. The build has no warnings. The extension wasn't changed, so `npm test` wasn't run.

Review: the standards reviewer found a timer exception that would end the app (now caught and logged); Ctrl twice and the tray menu flipping at once (one step now); a sleep in the tests (the flips are now part of `WorkDoneAsync`); `ReadingAppLookups` too large (Ctrl twice taken out to `CtrlTaps`); the trigger as a string (an enum now); a Windows key with a click counted as a plain click; the process look written twice; and unclear names. The spec reviewer found the notice's font comment wrong; Ctrl twice missed in a reading app in front from the start; the same word judged by its text; a rest timer that went off early starting nothing; a Ctrl or button let go unheard holding things up; and what is lit staying in the first click's picture. All fixed, with tests where seam 1 can see them.

Left as they are: `NoticeWindow` repeats the layered-window code of the highlight's window. Where the notice stands on the screen is not under the seam (the hand check sees it). That the picture is read only after the second click is seen by the tests only as the Lookup being of the first click's picture.

**Left: the hand checklist**, on the real programs, while the reader is at the PC, as tickets 06 and 12 did: a trial copy (`tray/install.ps1 -TrialDataFolder`) on a copy of the reader's Notebook, with `RTD_READING_LOG=1`, driven with `hand-check/drive.ps1`. Also check where a card lands next to the Kindle app's Dictionary card after a double-click (the comment above).
