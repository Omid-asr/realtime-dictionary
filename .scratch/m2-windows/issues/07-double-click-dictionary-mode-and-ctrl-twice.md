# 07: Double-click, Dictionary Mode and Ctrl twice in the reading apps

**What to build:** the two opt-in triggers work in the Windows reading apps as they do on web pages, and Ctrl twice flips Dictionary Mode while a reading app is in front, with a short notice by the pointer. Spec: [Milestone 2](../spec.md), "The hooks", and stories 21–24.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** resolved

- [x] **Double-click** (when the reader turned it on): a double-click on a word in a reading app starts a Lookup of that word, and the reading app still gets both clicks and selects the word. The app grabs the window at the first click and reads it only if a second click follows within the system's double-click time and distance, so the selection colour never spoils the reading.
- [x] **Dictionary Mode** (when on): after the pointer moves and then rests about 0.7 s on a word over a reading app that is on (in front or not), a Lookup starts. Nothing on empty space, not again on the same word, never while the pointer is over the panel.
- [x] **Ctrl twice** (two presses and releases of Ctrl alone within the system's double-click time, nothing else in between) flips Dictionary Mode while a reading app that is on is in front. Ctrl with another key, with a button or with the wheel never flips it, and always reaches the reading app.
- [x] **The notice by the pointer:** a small topmost window that never takes focus shows, for a moment, the same wording as the page's notice, in the Explanation Language.
- [x] Both triggers follow Pause and the reading apps turned off; each Lookup records its trigger.
- [x] **Seam 1:** tests with the test's clock: a double-click grabbed at the first click and read only after the second; the 0.7 s rest, empty space, the same word, over the panel; Ctrl twice, and Ctrl+C, Ctrl+wheel and a slow second Ctrl that don't flip it; the notice's place and wording.

## Hand checklist

For the agent, on the real programs:

- [x] Double-click in Foxit on blue-selected text: the right word (the capture test's 8 of 8 after the first-click grab).
- [x] Dictionary Mode in Thorium: a rest on a word opens the panel; a rest on the margin doesn't.
- [x] Ctrl twice in Acrobat: the notice by the pointer, and Dictionary Mode flipped in the small window too.

*Checked on the real programs, in a trial copy on a copy of the reader's Notebook. See the comment of the hand checks. The Kindle app's own card, checked too, goes on in [ticket 13](13-the-kindle-apps-own-card-after-a-double-click.md).*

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

**2026-12-08, second session: the hand checks. The checklist passed; the Kindle app's card, checked too, showed two problems, now ticket 13.** A trial copy of commit 598494a on a copy of the reader's Notebook (27 Lookups, version 8: the reader's copy was updated at 13:54, after ticket 06's hand checks, as its `backup-before-version-8` folder shows), with `RTD_READING_LOG=1`; the reader's copy was stopped meanwhile. The screen is one monitor of 3440×1440 at 150%. Double-click was turned on, and Dictionary Mode on and off, in the trial copy's main window through its debugging port (`hand-check/window.cjs`), except where Ctrl twice did it.

- **Double-click in Foxit.** The same Foxit as in ticket 12, running since 08:33 and stretched ×1.5. The test book was in a tab of its own, on page 6, at Foxit's 150%.
  - Eleven double-clicks, each read the word under the pointer: "Hercules" (explained as "a Hercules"), "halfway", "vizard" ("vizard mask"), "cheekbones", "resolution", "that", "man", "matter" ("a matter of the most extreme importance"), "Bohemian" and "beryl".
  - The ninth was on "matter" again, still selected in blue by Foxit and lit by the highlight. It was read right, and was a repeat, with no call to the model.
  - So 11 of 11, against the capture test's 5 of 8 before the first-click grab. "man" and "Bohemian", misread then ("mafi", "Bohemiå"), came right, and every sentence was read without a misread.
  - Both clicks reached Foxit every time: it selected the word and showed its own small toolbar over it.
  - The picture took 240–288 ms at the first press (stretched), and the Lookup waited 0–89 ms for it after the second.
- **Dictionary Mode in Thorium.** The test book's EPUB, in a window of 1581×1194.
  - After the pointer moved, a rest opened the panel on "Obviously", "malignant" and "parallel" (explained as "almost parallel"), each lit over its word.
  - A rest on the left margin, the right margin, or the blank under the text read no word there and started nothing.
  - A rest a few pixels further along "Obviously", just looked up, read it again but started nothing.
  - A rest on the panel itself started nothing.
- **Ctrl twice in Acrobat.** The test book, on page 1.
  - Two taps of Ctrl turned Dictionary Mode on. «حالت دیکشنری روشن شد» showed just under the pointer. It was gone by the next grab, 3 s later (it shows for 1.8 s).
  - The small window by the clock, opened from the trial copy's icon, showed Dictionary Mode on.
  - Two more taps turned it off. «حالت دیکشنری خاموش شد» showed by the pointer, and the small window and the main window both showed it off.
  - Each flip was saved as the `dictionary-mode` setting.
- **The Kindle app's Dictionary card** (the comment of 2026-12-07), on the reader's own book, with its pictures kept on this PC and deleted after. The panel's saved place was forgotten first ("Put the panel back").
  - "capable", low on the page: the panel opened at the window's top right, clear of the Kindle app's menu and card.
  - "permissions", at the top of a column: the panel opened by the sentence, over half the Kindle app's menu and most of its card. The word was read as "Issions": the card of the double-click before still covered "perm" in the first click's picture.
  - Both are in [ticket 13](13-the-kindle-apps-own-card-after-a-double-click.md), for triage, with the details.

What was saved, read back from the trial Notebook: 14 new Lookups (10 by double-click in Foxit, 3 by Dictionary Mode in Thorium, 1 by double-click in the Kindle app), each with its trigger in `started_by`, its reading app, its Reading Source, and the Expression lit at the right place in its sentence (`highlight_spans`). There was 1 repeat, and 15 calls to the model.

**Seen once, not again.** In Thorium, the pointer was sent up across the open panel with no button pressed, and the panel moved with it, from about the third of the six moves. Its place was then saved as `reading-apps-panel-place`. The same moves over a new panel a few minutes later left it where it was. A drag needs the left button pressed on the panel, which the script never sent, so a press from outside the script (the reader's mouse or touchpad) is the likely cause. The reading log records no presses, so it can't tell. The wrong place was saved only in the trial copy's Notebook, which is gone. Nothing was changed.

Put back:
- Thorium, Acrobat and the Kindle app weren't running before, and are closed.
- In Foxit, only the test book's tab was closed. Foxit is minimized again, with the reader's own PDF in front.
- The reader's copy runs again, started in the background as at sign-in. Its Notebook is as it was (version 8, 27 Lookups).
- The trial copy, its folder and the screen grabs are gone.

Checks: no code changed in this session, so the tests weren't run again. At the end of the first session, `dotnet test tray` passed: 779, plus 1 skipped by design.
