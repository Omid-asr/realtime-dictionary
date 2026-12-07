# 06: The list of reading apps

**What to build:** the main window gets a "Reading apps" section that lists where the dictionary works on Windows, each reading app with a switch; the reader can add another program they read in, chosen from the programs open now, and remove one they added. The panel's last line in a Windows reading app is «در این برنامه خاموش شود» ("Turn off in this program"). In a reading app turned off, nothing starts and nothing is saved, and its clicks and keys reach it as usual. Spec: [Milestone 2](../spec.md), "Reading apps" and "Settings and the main window", and stories 1–12, 82–83.

**Blocked by:** 01 First Lookup in a PDF reader; 02 The panel in the reading apps.

**Status:** ready-for-agent

- [ ] **The ready list** comes with the app: the five tried reading apps (Acrobat, both programs; Foxit; the Kindle app; Thorium; Word) and the untried PDF and ebook readers the spec names, each by its program file (confirmed in this ticket) and a display name. PowerPoint, Excel and Outlook are not on it.
- [ ] **The section "Reading apps"** («برنامه‌های خواندن») in the main window's side list, after "Sites turned off": the tried ones, then the untried ones, then the ones the reader added, each with a switch, on unless turned off.
- [ ] **"Add a program"** («افزودن برنامه») lists the programs with a window open now, except the tray app, Chrome and Edge, and adds the one chosen. A program the reader added can be removed.
- [ ] The switches and the added programs are settings of this PC, in the Notebook's existing settings record. No new table.
- [ ] **The panel's last line** in a Windows reading app is «در این برنامه خاموش شود» / "Turn off in this program". A click turns that reading app off and closes the panel.
- [ ] **In a reading app turned off,** and everywhere while paused, nothing is swallowed and nothing starts. Turning it on again in the main window takes effect at once (the hook's cache is refreshed).
- [ ] **A reading app running as administrator** is let through, since the tray app can't act in it.
- [ ] **No English text recognition installed:** the reading side does nothing, and the section says how to add English text recognition in Windows' settings.
- [ ] The Lookup section's line that Ctrl+click is always on says it works in the reading apps too.
- [ ] The new wording is in the windows' and the panel's per-language tables, in Persian and English.
- [ ] **Seam 1:** tests of the list through the windows' API (read, switch, add, remove); a program turned off let through; an added program swallowed; Pause; "Turn off in this program" from the panel's message saved for this PC; an app running as administrator let through; the line about missing English text recognition.

## Hand checklist

For the agent, in the main window (a hidden browser, on a copy of the reader's Notebook) and on the real programs:

- [ ] The section in Persian and in English, the three groups, the switches, "Add a program" with the programs open now.
- [ ] Foxit turned off from the panel: a Ctrl+click in Foxit then reaches Foxit; turned on again in the main window, Lookups work again.
- [ ] Notepad added by hand: a Lookup works in it; removed, it is left alone.
