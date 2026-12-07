# 03: The highlight over the reading app

**What to build:** while the panel is open, the Expression's words light up over the reading app, as they do in a web page, also when other words split it ("turned … down"). The highlight is a transparent, click-through window over the words' boxes, and it goes away as soon as the text under it moves. Spec: [Milestone 2](../spec.md), "The highlight", and stories 39–40.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [x] Each HIGHLIGHT word is lit over the reading app, over its OCR box, so a split Expression lights up in parts.
- [x] The highlight window is topmost, transparent, click-through and never takes focus: clicks and the wheel reach the reading app through it.
- [x] It is cleared by the wheel, by the arrows, Page Up, Page Down, Home, End and Space while the reading app is in front, by the reading app's window moving or changing size, by the panel closing and by a new Lookup. The panel stays open when the reader scrolls.
- [x] It sits on the right words at any display scaling (the app is aware of each monitor's scaling).
- [x] **Seam 1:** tests of the boxes for a split Expression on a fixture picture, and of each event that clears them.

## Hand checklist

For the agent, on the real programs:

- [ ] The highlight sits on the right words in Acrobat, Foxit, the Kindle app and Thorium, including a split Expression.
- [ ] Scrolling or turning the page clears it, and the panel stays; also a two-finger scroll on the touchpad in Thorium and the Kindle app, which may reach them as touchpad input rather than the wheel.
- [ ] It sits on the right words at this PC's display scaling (150%), and a click and the wheel on it reach the reading app.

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
