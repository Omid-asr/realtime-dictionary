# 02: The panel in the reading apps

**What to build:** the panel in a Windows reading app does everything the panel does on a web page, and stays out of the reader's way. It opens at the right edge, the left edge or as a card by the sentence, whichever doesn't cover the clicked paragraph; the reader can drag it, and later panels open where it was left; it closes the ways a reader expects; and its links (More, Another meaning, try again) and one-line notices work. Spec: [Milestone 2](../spec.md), "The panel window", and stories 31–46 and 80–81.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** resolved

- [x] **Placement,** with the browser's own rule in screen terms: a full-height panel at the right edge of the reading app's window when that misses the clicked paragraph's column (from the OCR boxes); otherwise at the left edge; otherwise a card just above or below the sentence. A card stays where it opened when the reader scrolls.
- [x] **Dragging:** the reader can drag the panel anywhere. Later panels in the reading apps open where it was left, also after the app restarts. The place is a setting of this PC, in screen pixels, kept apart from the browser's place; dragging in one never moves the other.
- [x] A saved place that no monitor shows any more is ignored, and the panel finds its own place.
- [x] "Put the panel back" in the Panel settings puts back both places.
- [x] **Closing:** Esc closes the panel and is swallowed, only while a panel is open; with none open, Esc reaches the reading app. A plain click outside the panel closes it and reaches the window clicked. ✕ closes it. A new Lookup replaces it. It closes when its reading app's window closes or is minimized, and when another program comes to the front.
- [x] **Links:** "Example and more" brings More, "Not this meaning?" brings Another meaning, both streamed into the same panel; "Couldn't explain this, click to try again" asks again. The panel's links never activate it.
- [x] **One-line notices** as on web pages: the $20 stop, Anthropic's limit, no internet (clickable), a missing or rejected key, failed. Saved Lookups keep showing their saved answer after the stop.
- [x] The panel's own words follow the Explanation Language, its size the reader's text size, and its look Windows' light or dark setting for apps.
- [x] The bottom line has "Saved to Notebook" and "Not this meaning?" as on a web page, and no "Turn off on this site" (ticket 06 adds "Turn off in this program").
- [x] **Seam 1:** tests of the messages: the placement asked for (right, left, card) from fixture layouts; a dragged place kept and used, ignored when off every monitor; "Put the panel back"; closing by Esc (swallowed only with a panel open), by a click outside (let through), by another program in front; More and Another meaning from the page's messages.
- [x] **Seam 2:** the panel's page sends the right message for each link, ✕ and a drag (a press on no button: the tray app moves the window and keeps the place, and tells the page `placed`), and shows each notice in Persian and English.

## Hand checklist

For the agent, on the real programs:

- [x] The panel by the right edge in Acrobat, as a card in a maximized Foxit with text across the screen, and clear of the right column on a wide two-column Kindle page.
- [x] Dragged, then a new Lookup opens where it was left; "Put the panel back" returns it.
- [x] Esc closes the panel and the reading app doesn't react; Esc with no panel ~~leaves full screen in Thorium as usual~~ reaches Thorium (this Thorium never leaves full screen on Esc, see the last comment).
- [x] Alt+Tab to another program closes the panel.

## Comments

**2026-12-07, from ticket 01's build.** Some of this ticket is already there; check it rather than build it again:
- **Links:** the panel's page sends `more`, `another-meaning` and `retry`, and the reading side streams the replies back (`link-reply`), with Pause checked first. Tested in seam 1 (More while paused) and seam 2 (More and its Example). Not done: the hand check, and seam 2 for Another meaning and try again.
- **Look:** the panel takes Windows' light or dark setting for apps (`IDesktop.AppsAreDark`). Its own words and size already follow the Explanation Language and the text size.
- **To do here:** `Pages/windows-panel.js` repeats `main.js`'s handling of a reply's events (the NO EXPLANATION and NO OTHER READING lines, the end with its links, the Another meaning states). The code review of ticket 01 flagged it against the spec's "not built twice". When the notices are added here, share that handling with `main.js` (one script both pages load) instead of adding to the copy.

**2026-12-07, second session: built, all but the hand checks (committed).**

Every checklist item above is built and tested, and every finding of ticket 02's code review is fixed:
- (c)2, stuck keys: the hooks ask Windows whether Ctrl, Shift, Alt or a Windows key is down (`IDesktop.IsKeyDown`), so a key let go on the lock screen is up. Any other key going down ends a swallowed Esc's repeats.
- (c)3: a new Lookup's panel carries over where the last one stands until its page has measured it, so a click on it is the panel's.
- (c)4 and (c)5: the window events have a thread of their own, with its own message loop. They now cover the dictionary's own windows too, so its windows coming to the front close the panel. They leave out the panel's own window.
- The panel's handling of the mouse is in `ReadingPanel.OnMouse`; `ReadingAppLookups` keeps only the Ctrl+click.
- A test reads `notebook.db` for `reading-apps-panel-place`: the value `{"left":…,"top":…}`, this PC's id, `deleted` 0, and 1 after Put back.
- The smells, renames and docs (spec.md's panel messages, the seam‑2 line) are done.

Checks: `dotnet test tray` passed (635, plus 1 skipped by design). `npm run typecheck` is clean. `npm test` passed (262).

**Left: the hand checklist**, on the real programs, while the reader is at the PC. At 02:41 the screen was locked. To make the trial copy, stop the reader's copy and copy its `api-key.bin` and `notebook.db` into a new folder. Set `RTD_READING_LOG=1`, then run `tray/install.ps1 -TrialDataFolder <that folder>`, which builds and starts it there. Drive it with `hand-check/drive.ps1`. When done, close it with `<folder>\Program\RealtimeDictionary.exe --exit --trial-data-folder <folder>`, and start the reader's copy again. Acrobat, Foxit, the Kindle app and Thorium must be opened on the test book first. Then tick the hand checklist, mark the ticket resolved, update STEP-BY-STEP E3, and commit.

**2026-12-07, third session: the hand checks, all passed.** A trial copy of commit 58364d8 on a copy of the reader's Notebook, `RTD_READING_LOG=1`. The screen is now one monitor of 3440×1440 at 150%. In screen pixels:

- **Right edge, Acrobat** (window 3000×1320 at 100,20, default zoom, page 7): the panel at 2542,44, by the window's right edge, clear of the page's text. Acrobat kept the keyboard.
- **Card, Foxit** (maximized, Fit Width at 271%, text from 274 to 3224 across): "quarrel" opened a card at 1262,272–1787,692, just above its sentence's first line.
- **Clear of the right column, the Kindle app** (maximized, two columns, the reader's own book): a click in the right column opened the panel at the left edge (24,24).
- **Drag and Put back** (Acrobat): dragged from 2542,44 by (−660, +620); the next Lookup opened at 1882,664. "Put the panel back" in the main window's Panel section greyed its button and said so; the next Lookup opened at 2542,44 again.
- **Esc:** closed the panel in Foxit, in the Kindle app (which stayed on its page) and in Thorium. In Thorium in full screen, with its Display dialog open: a Ctrl+click opened the panel and the dialog stayed; Esc closed the panel and the dialog stayed; Esc again closed the dialog. So Esc with a panel never reached Thorium, and without one it did. **The checklist's "leaves full screen" can't be seen:** this Thorium never leaves full screen on Esc, also with no dictionary running; its own key for it is Ctrl+F11.
- **Alt+Tab** closed the panel at once, as the switcher came to the front.
- Times in the log: reading the text 206–364 ms (Thorium ×2, the Kindle app ×2, Foxit ×1, Acrobat ×3); first words 1.2–1.7 s.

**Seen once, not reproduced:** after the first drag in Acrobat the place was kept (the next panel opened there), but the panel was gone within a second of the release, as Acrobat put up its "Ask AI Assistant" bar. Three later drags, one with the same moves, kept the panel open, with a log of window events running (foreground, show, hide, minimize); nothing else closed a panel unasked. Worth watching at E4. In that log, Windows also reports the panel's own window as coming to the front each time it shows, while the reading app keeps the keyboard; the panel leaves its own window out, so that closes nothing.

The drive helper (`hand-check/drive.ps1`) is mended: `Windows` and `WindowsOf` failed ("Generic types cannot be marshaled"), and keys sent without a scan code never fired Thorium's shortcuts. Bringing a window to the front from the script is often refused by Windows; a click on its taskbar button works. The apps were put back: Acrobat maximized again, Foxit at 150%, the Kindle app on the book's cover in its own window size, Thorium out of full screen, all four closed; the reader's copy runs again.
