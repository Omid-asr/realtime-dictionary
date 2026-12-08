# 03: The highlight over the reading app

**What to build:** while the panel is open, the Expression's words light up over the reading app, as they do in a web page, also when other words split it ("turned … down"). The highlight is a transparent, click-through window over the words' boxes, and it goes away as soon as the text under it moves. Spec: [Milestone 2](../spec.md), "The highlight", and stories 39–40.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** resolved

- [x] Each HIGHLIGHT word is lit over the reading app, over its OCR box, so a split Expression lights up in parts.
- [x] The highlight window is topmost, transparent, click-through and never takes focus: clicks and the wheel reach the reading app through it.
- [x] It is cleared by the wheel, by the arrows, Page Up, Page Down, Home, End and Space while the reading app is in front, by the reading app's window moving or changing size, by the panel closing and by a new Lookup. The panel stays open when the reader scrolls.
- [x] It sits on the right words at any display scaling (the app is aware of each monitor's scaling).
- [x] **Seam 1:** tests of the boxes for a split Expression on a fixture picture, and of each event that clears them.

## Hand checklist

For the agent, on the real programs:

- [x] The highlight sits on the right words in Acrobat, Foxit, the Kindle app and Thorium, including a split Expression.
- [x] Scrolling or turning the page clears it, and the panel stays; also a two-finger scroll on the touchpad in Thorium and the Kindle app, which may reach them as touchpad input rather than the wheel.
- [x] It sits on the right words at this PC's display scaling (150%; 175% when checked), and a click and the wheel on it reach the reading app.

## Comments

**2026-12-07, first session: built, all but the hand checks (committed).**

How it works:
- The panel's page decides *what* to light, as on a web page. `windows-panel.js` gives `explanation.js` a sentence: the `open` message now carries the sentence as read, and each `lightUp(spans)` sends `{ type: 'light-up', id, spans }`. So the HIGHLIGHT line, a notice, a restart, Another meaning and the answer before it coming back all light or clear as they do on a page. Nothing is built twice.
- The tray app decides *where* (`ReadingSide/ReadingHighlight.cs`). `PrintedText.Find` now also gives `SentenceOnScreen`: each word of the sentence, its place in the sentence's text, and the boxes it was read from. Each piece is as tall as its line, a word broken at a line end gives two pieces, and part of a word ("down" of "down.") is found by its characters. The words of one stretch on one line are lit as one.
- What takes it away:
  - the wheel over its window, in front or not (not over the panel, which scrolls its own text, nor over another window);
  - the arrows, Page Up, Page Down, Home, End and Space while its window is in front (`IDesktop.WindowInFront`);
  - its window moving or changing size (a new `WindowChange.Moved`, from `EVENT_OBJECT_LOCATIONCHANGE`; counted only when the window really stands elsewhere);
  - the panel closing;
  - a new Ctrl+click, at the press, before the picture is taken.
- Once the text has moved, nothing more is lit for that Lookup. That also holds when it moved between the press and the panel opening (a count of moves, and the window's place, noted at the press).
- The window (`Ui/HighlightWindow.cs`):
  - a layered WinForms window with a colour key, yellow (255, 200, 0) at 38%;
  - `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`, topmost;
  - put just under the panel with `SetWindowPos`;
  - placed in physical pixels, like the OCR boxes (the app is PerMonitorV2); it restores its bounds on `WM_DPICHANGED`.
  The desktop's highlight calls are always posted to the window thread, as the reading side asks under a lock the hooks' thread waits on.

The code review's findings are fixed: the wheel over the panel, the keys going to any program, the late clearing at a new Lookup, the lock held across window work, the window moved during the reading, the data clump (`SentenceAsRead`), names and the spec's message lists. Left as they are, as judgement calls:
- `HighlightWindow` repeats a few lines of `PanelWindow` (no-activate styles, `WM_MOUSEACTIVATE`, `WM_DPICHANGED`). Sharing them would change the panel window, whose focus was checked by hand.
- The spans stay `int[][]`, as in `ExplainEvent.Spans`.

Checks: `dotnet test tray` passed (660, plus 1 skipped by design). `npm run typecheck` is clean. `npm test` passed (265).

**Left: the hand checklist**, on the real programs, while the reader is at the PC. Do it as ticket 02's third session did: a trial copy on a copy of the Notebook, `RTD_READING_LOG=1`, `tray/install.ps1 -TrialDataFolder`, driven with `hand-check/drive.ps1` (add a `Wheel` to it: `MOUSEEVENTF_WHEEL` 0x0800, mouseData 120 or −120). Things to see:
- In each app (Acrobat, Foxit, the Kindle app, Thorium), a split Expression on the screen. "Sit down in that armchair, Doctor, and give us your best attention." is on page 6 of the test book; Ctrl+click "give".
- The colour, light and dark pages.
- The highlight under the panel.
- A click and the wheel on the highlight reaching the app.
- That `EVENT_OBJECT_LOCATIONCHANGE` costs nothing noticeable.
- Ask the reader for one two-finger touchpad scroll in Thorium and the Kindle app, if this PC has a precision touchpad.

The reader's own copy was stopped for `npm test`; start it again afterwards (`%LOCALAPPDATA%\Programs\Realtime Dictionary\RealtimeDictionary.exe`).

**2026-12-08, second session: the hand checks, all passed.** A trial copy of commit c0f3e07 on a copy of the reader's Notebook, `RTD_READING_LOG=1`. The screen is now one monitor of 2560×1600 at 175%, not 150%. What each Lookup asked to light was read back from the trial Notebook (`lookup.highlight`, `highlight_spans`). The places below are in screen pixels.

- **Acrobat** (maximized, default zoom, light page): the highlight sat exactly on the words, checked on grabs at full size.
  - Split Expressions lit in parts: "Kindly look … up", "shall drop … a line".
  - One wheel notch on the highlight reached Acrobat (page 6 to 7). The highlight went, the panel stayed, and Acrobat kept the keyboard.
  - Page Down cleared it, and so did restoring the window from maximized. The panel stayed both times.
  - A double-click on the lit word "line" made Acrobat select that word, so clicks go through. The panel closed, as it does on any click outside it.
- **Foxit** (maximized, 150% zoom):
  - "a pity" was lit, and so was "give … us your best attention".
  - An Expression over two lines lit on both: "pushed to the" / "length of".
  - The down arrow, Space and the wheel each cleared it, and the panel stayed.
  - In the windows' stacking order, the highlight is directly under the panel.
- **Thorium** (the test book's EPUB, window 1844×1392):
  - Paginated: "drifted … away from each other", across two lines with "us" unlit; and "looked … over" with "me" unlit.
  - The right arrow turned the page and cleared it, and the panel stayed.
  - On the Night theme (white text on black), "work … out" was lit with "it" unlit. Over the dark page the yellow at 38% reads as a dark gold behind the white letters, which stay easy to read. On light pages it is a pale yellow.
  - Paginated Thorium does nothing with the wheel, also with no highlight. So the wheel was checked in the Scrollable layout: one notch on "looked … over" scrolled the text, cleared the highlight, and the panel stayed.
- **The Kindle app** (the reader's own book, its own window size, two columns):
  - "placing strong emphasis on" was lit as one stretch, which is what the page asked for (one span).
  - "treats … as" was lit with "safety and governance" unlit.
  - The right arrow turned the page and cleared it. One wheel notch on the highlight turned the page (3 to 4) and cleared it. The panel stayed both times, and the Kindle app kept the keyboard.
- **The touchpad** (a precision touchpad), the reader's own two-finger scroll, with a script logging the highlight's window every 50 ms:
  - In the Kindle app, it turned a page and the highlight went at once. The panel stayed.
  - In Thorium (Scrollable), it scrolled the text and the highlight went. The panel stayed.
  - So on this PC the touchpad reaches the mouse hook as the wheel, in both apps.
- **`EVENT_OBJECT_LOCATIONCHANGE`:** the trial copy's processor time did not move, measured under the timer's tick, over about 400 pointer moves and 150 window moves.
- **Times** in the log:
  - Reading the text took 35–673 ms: Kindle ×1, Foxit ×1, Thorium ×1–2, Acrobat ×3.
  - The first words came in 1.0–2.6 s.
  - The first Lookup after the copy started was slower: 6684 ms to read and 8.6 s to the first words.

**Seen once, not reproduced:** the first Lookup's panel in Acrobat closed by itself within a few seconds. The cause is not known. A log of window events (foreground, show, hide, minimize) ran for all the later Lookups, and nothing else closed a panel unasked. It is like ticket 02's panel that closed once in Acrobat. Worth watching at E4.

**Worth knowing, not a fault of this ticket:** a Ctrl+click that landed on "you" in "how you work it out" was explained as "work (something) out", with HIGHLIGHT "work | out". Neither part is the pointed word, so `SentenceText.HighlightSpans` lit the pointed word "you" alone, as it is written to do. The panel then names an Expression while a word next to it is lit. Web pages do the same, as the spans come from the same place.

The drive helper (`hand-check/drive.ps1`) has three changes:
- a `Wheel`;
- a `ScreenshotPart`, to grab a line at full size and aim at a word;
- the arrows, Page Up, Page Down, Home, End, Insert and Delete are sent as extended keys. Without that, Thorium took the right arrow for the number pad's 6 and never turned the page.

The apps were put back: Thorium on its Neutral theme and Paginated layout, the Kindle app on the book's cover. All four are closed. The reader's copy runs again, the trial copy and its folder are gone, and the screen grabs are deleted.
