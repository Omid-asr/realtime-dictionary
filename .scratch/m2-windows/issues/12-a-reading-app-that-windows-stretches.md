# 12: A reading app that Windows stretches

**What to build:** a Lookup reads the word under the pointer also in a reading app that Windows stretches to the display scaling, and its highlight lands on that word. Windows stretches a program that isn't aware of each monitor's scaling: one that knows no scaling, or knows only the one it started with, once the reader moves to a screen with another scaling (docking a laptop, say). Spec: [Milestone 2](../spec.md), story 29 ("at any display scaling").

**Blocked by:** none.

**Status:** ready-for-agent

- [x] **The picture covers the window as the reader sees it.** When Windows stretches a window, its picture is stretched by the same factor before it is read. The click point, the words' boxes and the highlight then share the same screen pixels, as they do for the other apps.
- [x] A window Windows doesn't stretch is read as now, with nothing more done.
- [x] **Seam 1:** a fake desktop whose window is stretched by 1.5 (its picture comes back at two thirds of its place). The word under the pointer is the one read, and the highlight's place is over it.

## Hand checklist

For the agent, on the real programs (a trial copy, `RTD_READING_LOG=1`, `hand-check/drive.ps1`):

- [ ] Foxit stretched at this PC's scaling: the word under the pointer is the one explained, and the highlight sits on it.
- [ ] Acrobat, unstretched, still reads the word under the pointer.

## Comments

**2026-12-08, found in ticket 05's hand check.** Foxit had been started at 08:33, at 100%. The screen was 3440×1440 at 150% when the check was run. Foxit's window says it is aware of the system's scaling only (`GetAwarenessFromDpiAwarenessContext` 1), at 96 dpi (`GetDpiForWindow`). Windows stretches it ×1.5 on screen. The other four tried apps are aware of each monitor's scaling (2), at 144 dpi, and were read right.

What went wrong: a Ctrl+click on "astrakhan" in Foxit read the word "From", three lines lower and further right. Relative to the window, "From" stands at 1.5 times the click's distance from the corner. The highlight was placed over "astr", at the click: the box of "From", brought back to the screen by the same wrong factor. So the panel explained "From" while a piece of "astrakhan" was lit.

The cause, in `WindowsDesktop.PictureOf`: the picture is a bitmap the size of the window's place in screen pixels. `PrintWindow` draws a stretched window at its own size, so here it fills only the top-left two thirds of the bitmap. The rest stays empty. `IsBlank` doesn't notice, because part of the picture is drawn.

How to fix it:
- The factor is the monitor's dpi over the window's own, `GetDpiForMonitor(MonitorFromWindow(window), MDT_EFFECTIVE_DPI)` / `GetDpiForWindow(window)`. A window that isn't stretched gives 1.
- Recommended: `PrintWindow` into a bitmap of the window's own size, then draw it stretched to its place. This keeps what `PrintWindow` gives (no panel or other window over it).
- The other way, `CopyFromScreen`, would also catch a panel still open over the text.
- The stretched picture is no sharper than what Windows shows. Reading it ×2 or ×3, as now, should do; worth checking in the hand check.

To make a stretched Foxit on demand in the hand check, without changing any setting: close Foxit, then start it from a shell with `__COMPAT_LAYER=DpiUnaware` set for that process only. That should do it, but it wasn't tried. Foxit started before a change of screen is stretched the same way.

Programs added later (ticket 06) may be unaware of scaling too, so this covers them as well.

Story 29's second monitor is ticket 04's: it was checked in a fixture, and the real one is left for E4. A program that knows only one scaling is also stretched on a second monitor with another scaling, so this ticket covers that case too.

**2026-12-08, first session: built, all but the hand checks (committed).**

What changed:
- `WindowsDesktop.PictureOf` draws the window into a bitmap of the window's own size: its place divided by `StretchOf`, which is the monitor's dpi over the window's (`GetDpiForMonitor(MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST), MDT_EFFECTIVE_DPI)` / `GetDpiForWindow`). For a window that isn't stretched that is its place, as before. The `CopyFromScreen` fallback still fills a bitmap of the place, one to one.
- `IDesktop.PictureOf` now gives a stretched window at its program's own size. `ScreenPicture.AsSeen()` stretches it to its place (high-quality bicubic), or shrinks it, for a window Windows shrinks. A picture already the size of its place is given back as it is. `AsSeen` gives up the picture it is called on: it is disposed when a new one is made, or when making it fails.
- `ReadingAppLookups.TakePicture` calls `AsSeen` before anything is read, so the click, the words' boxes and the highlight all count in screen pixels, as for the other apps. It is the only caller of `PictureOf`.
- The log line `<app>: picture taken at the press in N ms` ends with `, stretched ×1.5` for a stretched window. It shows the picture's own stretch: a stretched window that fell back to `CopyFromScreen` would not show it, so the hand check reads Foxit's dpi from Windows as well.
- Stretching a whole window of 3440×1440 from two thirds of that took about 90 ms here (GDI+, measured outside the app). Only stretched windows pay it. It is done in the picture's own task at the press, so most of it falls before the release. Look at "waited N ms for the picture after the release" in the hand check.

The test (seam 1): `StretchedReadingAppTests`. Foxit's page 6 at its own size, on a fake desktop whose window is 1.5 times as large, on a screen at 150%. A Ctrl+click on "astrakhan" sends its sentence with "astrakhan" marked. The highlight is one box over the click, within 8 pixels of the box lit in the unstretched window, times 1.5. Before the fix, the test timed out: no word was read, as the click fell below the bottom of the picture.

Checks: `dotnet test tray` passed: 696, plus 1 skipped by design. The build has no warnings. The extension wasn't changed, so `npm test` wasn't run.

Review: the spec reviewer found nothing missing. The standards reviewer's points were taken:
- a picture leaked if `AsSeen` failed;
- the docs now say a window may also be shrunk;
- `using` in `Desktop.cs` in place of full names;
- `ScreenPicture.Stretch` in place of the sum in `TakePicture`;
- the test's name in the glossary's words, with a helper like `At` in `ReadingAppHighlightTests`.

Left as they are: the resampling in `AsSeen` and the enlargement in `TextRecognition.ReadAsync` look alike, but they do different jobs. The test spells out the marked sentence, as `ScreenReadingTests` does, because `Marked` is private to `ReadingAppLookupTests`.

**Left: the hand checklist**, on the real programs, while the reader is at the PC. Do it as ticket 05 did: a trial copy (`tray/install.ps1 -TrialDataFolder`) on a copy of the reader's Notebook, with `RTD_READING_LOG=1`, driven with `hand-check/drive.ps1`. Foxit has been running since 08:33. It is still at 96 dpi on the 144-dpi screen (`GetAwarenessFromDpiAwarenessContext` 1), so it is stretched already, with no need for `__COMPAT_LAYER`. It is minimized, with the reader's own PDF in front: open the test book in a tab of its own, and close only that tab after.
