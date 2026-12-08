# 12: A reading app that Windows stretches

**What to build:** a Lookup reads the word under the pointer also in a reading app that Windows stretches to the display scaling, and its highlight lands on that word. Windows stretches a program that isn't aware of each monitor's scaling: one that knows no scaling, or knows only the one it started with, once the reader moves to a screen with another scaling (docking a laptop, say). Spec: [Milestone 2](../spec.md), story 29 ("at any display scaling").

**Blocked by:** none.

**Status:** ready-for-agent

- [ ] **The picture covers the window as the reader sees it.** When Windows stretches a window, its picture is stretched by the same factor before it is read. The click point, the words' boxes and the highlight then share the same screen pixels, as they do for the other apps.
- [ ] A window Windows doesn't stretch is read as now, with nothing more done.
- [ ] **Seam 1:** a fake desktop whose window is stretched by 1.5 (its picture comes back at two thirds of its place). The word under the pointer is the one read, and the highlight's place is over it.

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
