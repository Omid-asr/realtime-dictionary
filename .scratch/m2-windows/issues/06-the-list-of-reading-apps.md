# 06: The list of reading apps

**What to build:** the main window gets a "Reading apps" section that lists where the dictionary works on Windows, each reading app with a switch; the reader can add another program they read in, chosen from the programs open now, and remove one they added. The panel's last line in a Windows reading app is «در این برنامه خاموش شود» ("Turn off in this program"). In a reading app turned off, nothing starts and nothing is saved, and its clicks and keys reach it as usual. Spec: [Milestone 2](../spec.md), "Reading apps" and "Settings and the main window", and stories 1–12, 82–83.

**Blocked by:** 01 First Lookup in a PDF reader; 02 The panel in the reading apps.

**Status:** ready-for-agent

- [x] **The ready list** comes with the app: the five tried reading apps (Acrobat, both programs; Foxit; the Kindle app; Thorium; Word) and the untried PDF and ebook readers the spec names, each by its program file (confirmed in this ticket) and a display name. PowerPoint, Excel and Outlook are not on it.
- [x] **The section "Reading apps"** («برنامه‌های خواندن») in the main window's side list, after "Sites turned off": the tried ones, then the untried ones, then the ones the reader added, each with a switch, on unless turned off.
- [x] **"Add a program"** («افزودن برنامه») lists the programs with a window open now, except the tray app, Chrome and Edge, and adds the one chosen. A program the reader added can be removed.
- [x] The switches and the added programs are settings of this PC, in the Notebook's existing settings record. No new table.
- [x] **The panel's last line** in a Windows reading app is «در این برنامه خاموش شود» / "Turn off in this program". A click turns that reading app off and closes the panel.
- [x] **In a reading app turned off,** and everywhere while paused, nothing is swallowed and nothing starts. Turning it on again in the main window takes effect at once (the hook's cache is refreshed).
- [x] **A reading app running as administrator** is let through, since the tray app can't act in it.
- [x] **No English text recognition installed:** the reading side does nothing, and the section says how to add English text recognition in Windows' settings.
- [x] The Lookup section's line that Ctrl+click is always on says it works in the reading apps too.
- [x] The new wording is in the windows' and the panel's per-language tables, in Persian and English.
- [x] **Seam 1:** tests of the list through the windows' API (read, switch, add, remove); a program turned off let through; an added program swallowed; Pause; "Turn off in this program" from the panel's message saved for this PC; an app running as administrator let through; the line about missing English text recognition.

## Hand checklist

For the agent, in the main window (a hidden browser, on a copy of the reader's Notebook) and on the real programs:

- [ ] The section in Persian and in English, the three groups, the switches, "Add a program" with the programs open now.
- [ ] Foxit turned off from the panel: a Ctrl+click in Foxit then reaches Foxit; turned on again in the main window, Lookups work again.
- [ ] Notepad added by hand: a Lookup works in it; removed, it is left alone.

## Comments

**2026-12-08, first session: built, all but the hand checks (committed).**

What changed:
- **The list** is `ReadingSide/ReadingAppList.cs`: the ready list (five tried apps, then the twelve untried ones the spec names), and the reader's switches and added programs, saved as one setting of this PC (`reading-apps` in the `setting` table, as JSON: the program files turned off, in lower case, and the programs added, each with its file and name). Program files are compared without case. A saved list that doesn't read is taken as no list. An added program that a later ready list has, or that may never be listed, is left out.
- **Never listed and never offered:** the app itself, `chrome.exe`, `msedge.exe`, and `ApplicationFrameHost.exe`, the frame Windows puts around every Store app (added, it would make Settings, Calculator and Photos reading apps). "Add a program" also leaves out a program run as administrator, and any already on the list.
- **The hooks' side:** `ReadingAppProcesses` (was `ReadingApps`) keeps only each process's program file, and asks the list each time whether it is on, so a switch counts at once, with no move of the pointer. A process run as administrator is kept as nothing, so it is let through. `WindowsDesktop.RunsAsAdministrator` compares its integrity level with the app's own. A process whose token can't be read counts as run as administrator. One that can't be opened at all gives no program file either.
- **Before every model call** in a reading app, its switch is asked again: a Ctrl+click whose app was turned off between the press and the release starts nothing, and More and Another meaning do nothing once it is off. Turning a reading app off, from the panel or in the main window, closes a panel showing one of its Lookups.
- **No English text recognition:** the app asks Windows for it once at start (`TrayServerOptions.EnglishTextRecognition`). Without it, the hooks are never started, and the main window gets `readsEnglish: false` and shows a warning box in the section with how to add English in Windows' settings. The dictionary must be started again after.
- **The window API:** `GET /app/api/reading-apps/open`; `POST /app/api/reading-apps/switch`, `/add`, `/remove`. Each change gives back the window's settings, which now have `readingApps` (name, programs, group, on) and `readsEnglish`. A program not open now, one that may not be added, or a switch for a program on no list, is refused (400).
- **The panel:** `openPanel` takes `turnOffIn: 'program'`, and the Windows panel shows «در این برنامه خاموش شود» / "Turn off in this program" (`data-action="turn-off-program"`) once the answer ends, or with a notice, and sends `{ type: 'turn-off', id }`. On web pages the link is as before.
- **The main window:** the section «برنامه‌های خواندن» after «سایت‌های خاموش»: «امتحان‌شده», «امتحان‌نشده» (with a line that they weren't tried), «افزوده‌ی شما» (each with its ✕), «+ افزودن برنامه» with the programs open now, and the line on the panel's link. Each row shows its program files. The Lookup section's Ctrl+click line says it works in the Windows reading apps too. All new words have their English in `language.js` and `PANEL_WORDS`.
- The glossary's **Reading app** says what the ready list, tried and not tried are, and that these switches belong to one PC, unlike the sites turned off.

**The program files** of the untried apps, as their makers ship them, from process libraries and the makers' pages: `SumatraPDF.exe`; `PDFXEdit.exe` and `PDFXCview.exe` (pdfa.org, Wikipedia); `NitroPDF.exe` (processlibrary.com, fleetdm.com); `okular.exe`; `Drawboard.Win10.exe` (freefixer.com); `Xodo.exe` (spyshelter.com, winget's Apryse.XodoPDFReader); `PDFelement.exe` (freefixer.com, any.run); calibre's `ebook-viewer.exe`; `DigitalEditions.exe` (Adobe's forum); `Kobo.exe` (freefixer.com); `readest.exe` (the project's pages). The tried ones were seen running in tickets 01 to 05.

**A limit: Store apps.** The reading side takes the process of the window's top-level frame. A Store app's frame belongs to `ApplicationFrameHost.exe`, not to the app, so Drawboard PDF (and Xodo, if installed from the Store) may never be known as itself, though it is on the list. Not checked on a real Store app: none is installed here. A later ticket could take the app's own window inside the frame.

The tests (seam 1): `ReadingAppListTests`, 27:
- the ready list, in order;
- switching, with the setting checked as this device's and no new table;
- Acrobat's two programs;
- refused switches;
- "Add a program" (the app, the browsers, the Store frame, one run as administrator and those listed are left out);
- adding, with a Lookup saved with the added program's name;
- refused adds and removes;
- removing;
- an app turned off let through, turned on again working at once, and turned off between the press and the release;
- Pause in an added program;
- "Turn off in this program" from the panel, saved for this PC, closing the panel;
- the panel closing when its app is turned off in the main window;
- an app run as administrator let through;
- English text recognition missing and present;
- the section in the main window's page.

In the extension, `windows-panel.spec.js` checks the link in both languages, that it waits for the answer's end, and what it sends.

Checks: `dotnet test tray` passed: 723, plus 1 skipped by design; the build has no warnings. `npm run typecheck` passed. `npm test` passed: 266. After the review's fixes, `windows-panel.spec.js` and `turn-off-on-a-site.spec.js` passed again: 48. The reader's tray app was stopped for those runs and started again.

Review: the spec reviewer found the model call didn't ask the switch (added, with its test), the Ctrl+click line said "the only way" (wrong once ticket 07 is in; taken out), and "Not tried yet" (now "Not tried", as the spec says). Both reviewers found the Store frame and programs run as administrator offered under "Add a program" (both left out now, tested). The standards reviewer's points taken:
- one way of comparing program files in the list, in place of lower-casing in five places;
- `MayAdd` asks the list it is given;
- `ReadingAppList.ReadingAppOf` in place of `On`;
- `ReadingAppProcesses` in place of a third "ReadingApps";
- each group named in the window API;
- `turnOffIn` asked once;
- one CSS rule for both ✕;
- the glossary;
- the nits.

Left as they are: `WindowApi`'s long constructor, and a section named in three places (`SECTIONS`, `WindowApi.Sections`, the side list), as before this ticket.

**Left: the hand checklist**, on the real programs, while the reader is at the PC. Do it as ticket 12 did: a trial copy (`tray/install.ps1 -TrialDataFolder`) on a copy of the reader's Notebook, with `RTD_READING_LOG=1`, driven with `hand-check/drive.ps1`. The main window's section can be seen in the trial copy's own window, or in a hidden browser with its window secret.
