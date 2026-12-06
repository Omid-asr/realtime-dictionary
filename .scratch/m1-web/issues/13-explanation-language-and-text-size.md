# 13: Explanation Language, model and text size

**What to build:** one setting chooses the Explanation Language, Persian or English, and the same setting sets the language of the windows, the tray menu and the notifications. A second setting chooses the Meaning Engine's model (Haiku, Sonnet or Opus; Sonnet by default). A third chooses the panel's text size. Decisions: [Explanation contract](../../v1/issues/11-explanation-contract.md), [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 03 The full panel; 08 Overview and the small window.

**Status:** resolved

- [x] The Lookup settings have the Explanation Language, Persian by default. There is no language switch on the panel.
- [x] With English chosen, the panel shows the pronunciation, the Expression and its kind, and the meaning in English, with no Persian equivalents, all left-to-right, with English labels ("Example and more", "Not this meaning?", "Saved to Notebook").
- [x] With English chosen, "Example and more" gives the Example and, only when they matter, the nuance line and the warning.
- [x] The windows, the tray menu and the notifications follow the same setting; in English they are left-to-right. (The app has no notifications yet; ticket 16 adds them, and their words have a place in `AppText.cs`.)
- [x] A Lookup saved in one language is not served as a repeat for the other language.
- [x] The Lookup settings have the model: Haiku 5.5, Sonnet 5.5 or Opus 5.5, with Sonnet as the default and one line of guidance on cost and quality (see the spec, "The Meaning Engine").
- [x] After a change of model, the next Explain, More and "Not this meaning?" calls use the chosen model with its own tested setup; the saved answer and the ledger row record the model that served them, and the cost uses that model's prices.
- [x] A saved Lookup is replayed free whatever model wrote it.
- [x] The Panel settings have the text size (small, medium, large); the choice shows in the next panel.

## Hand checklist

The agent checked the windows in a hidden browser, on a copy of the reader's own Notebook, and the panel in the test browser:

- [x] **The Lookup section** shows «زبان توضیح» with «فارسی» chosen and "English", then «مدل» with Haiku 5.5, Sonnet 5.5 (chosen) and Opus 5.5, under its line of guidance. A model chosen stays chosen when the window is read again.
- [x] **The Panel section** shows «اندازه‌ی نوشته» with «کوچک», «متوسط» (chosen) and «بزرگ». A size chosen stays chosen.
- [x] **English chosen,** the main window redraws itself in English at once, left-to-right. Its side list reads Overview, Notebook, Lookup, Panel, Sites turned off, App; the pill reads "Ready". No section has a Persian word left, except the reader's own Persian Lookups in the Notebook, which keep their Persian.
- [x] **The small window in English** reads left-to-right, with the month's box ("19 Lookups · 3 meanings rejected") and the three switches.
- [x] **Persian chosen again,** the window redraws itself in Persian.
- [x] **On a page,** the English panel reads left-to-right with English words, and the large size draws it larger. Seen in screenshots: the English panel at the large size, before and after "Example and more" ("Watch out:" before the warning), and a Persian panel at the small size, still right-to-left.

Left for the reader, on their installed copy once it has this ticket's build (ticket 17):

- [ ] **The tray menu in English:** a right-click on the icon shows "Open the main window", "Dictionary Mode", "Double-click on a word", "Pause" and "Exit", left-to-right. While paused, pointing at the icon says "Dictionary: paused". The windows' title bars say "Dictionary".
- [ ] **In Chrome and in Edge, with English chosen:** Ctrl+click on a word opens an English panel; "Example and more" brings an English Example. With «بزرگ» chosen, the next panel's text is larger.
- [ ] **Haiku and Opus, once each:** choose the model, look up one word, and see an answer come (each costs well under a cent). Then choose Sonnet 5.5 again.

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 349 passed (the paid test skipped). Once, in a run started straight after a build, the timed test of ticket 09 took 1.1 seconds for its four pages, over its limit of one; it passed alone three times and in the next whole run. New: `AppChoicesTests.cs` (26) and `PagesInEnglishTests.cs` (3).
  - **Browser:** 165 passed. They ran on a copy of the extension that uses other ports, because the reader's own tray app was running; nothing of theirs was touched. New: `explanation-language-and-text-size.spec.js` (10).
- **The Notebook file's tables did not change.** The three choices are rows of `setting`: "explanation-language" ("Persian" or "English"), "model" (the model's id) and "text-size" ("small", "medium" or "large"). None means the first choice: Persian, Sonnet 5.5, medium. A saved value that is no longer a choice (a model no longer offered) counts as the first choice too.

### How it works

**The choices** (`AppChoices.cs`) are read from the Notebook once and kept in memory, as the switches of ticket 12 are. A change saves only what changed and tells the app.

**In the main window:**

- **The Lookup section** has «زبان توضیح» («فارسی» / "English") and «مدل» (Haiku 5.5, Sonnet 5.5, Opus 5.5) with the spec's line of guidance.
- **The Panel section** has «اندازه‌ی نوشته» («کوچک», «متوسط», «بزرگ»).

**The model.** Each Explain, More and "Not this meaning?" is asked of the model chosen at that moment, with that model's tested setup:

- **Sonnet 5.5 and Opus 5.5:** effort low, adaptive thinking, and the refusal fallback.
- **Haiku 5.5:** effort medium, thinking off, and no refusal fallback (Haiku has none).

The saved answer and the ledger row record the model that answered (the fallback's, if it answered), and the cost is at that model's prices. A repeat makes no call, whatever model wrote it.

**The Explanation Language** is part of what makes a Lookup a repeat, so a Lookup saved in Persian is never the answer to the same word in English. More and "Not this meaning?" are asked in the language of the Lookup on show. An English answer has no Persian equivalents. Its kind shows as written ("phrasal verb"), and its More is the Example, then the nuance line (DETAIL) and the warning only when they matter.

**The windows in English:**

- The app serves both pages marked English and left-to-right.
- `Pages/language.js` puts every word of the pages in English from one table before the page is first drawn. The scripts' own words go through it too.
- A tray test checks that every Persian text of the pages has its English there.
- A change of language redraws both open windows at once.
- Outside the pages, `AppText.cs` holds the app's own words in both languages: the tray menu (left-to-right in English), the icon's tooltip, the windows' titles and the "Save as" windows.

**The panel:**

- **The page's copy of the settings** (ticket 12) now also has the Explanation Language and the text size. A panel opens speaking that language, at that size.
- **The reply's start says which language the answer is in,** and the panel speaks it. The page's copy can be a moment behind a change made in the app; when the two differ, the page reads the settings again.
- **In English** every part of the panel reads left-to-right in the English font, and its own words are English:
  - "Looking up…", "Example and more", "Not this meaning?", "Saved to Notebook";
  - the notices, "This text isn't English.", and "Watch out:" before the warning.
- **The text size** draws every text of the panel, and its width with them, at 90 % (small), 100 % (medium) or 115 % (large). The panel looks the same, only smaller or larger.
- **On the page,** Ctrl twice says "Dictionary Mode is on" (or off) in English.

### Decisions made while building

- **More and "Not this meaning?" follow the Lookup on show, not the language chosen now.** The More of an English answer is in English, even just after a switch back to Persian.
- **The panel trusts the answer's language over the page's copy,** so a change made in the app shows in the very next panel.
- **The language buttons are named in their own language** in both window languages: «فارسی» and "English".
- **The text size scales the panel's width with its text,** so a line holds as many words at every size.
- **«جست‌وجو» is "Lookup"** in the side list and the section heading (the spec's list), and "lookups" under the month's count in Overview.
- **The Notebook's cards keep each Lookup's own language:** a Persian Lookup reads right-to-left in the English window, and the other way round.

### Review

Two reviewers read the work, one for the code's standards and one for the spec. Fixed:

- **The side list said "Lookups".** The spec's list says "Lookup". It does now, and the section's heading with it; the month's count in Overview says "lookups" under its number, through a key of its own (`data-key` in the page).
- **"Couldn't explain this, click to try again"** is now worded as the spec has it.
- **A window whose web view failed to start threw away the shared setup,** even when the setup itself was fine. The next window would then make a second one, maybe in another language, which the web view refuses. Now only a setup that failed is made again.
- **Two comments named a file that doesn't exist** (`english.js` for `language.js`).
- **`GLOSSARY.md`:** the Explanation Language is now also the language of the app itself; the entry says so.
- **Smaller:**
  - `AppChoices.Set` no longer gives back a yes/no nobody read; a value that isn't a choice is a mistake of the code, and says so;
  - the panel's size variable is named `--text-scale`;
  - the panel's reading direction has a type of its own;
  - the language and text-size types are declared in `panel.js`, the first script that uses them;
  - the pages' copy of the settings has one name, `PageSettings`, as in the tray app;
  - an English label for the Persian-only "difference" line is gone: an English answer never has that line;
  - in the English window, the Notebook marks each line of a Persian answer as Persian.

### Left on purpose

- **The text box's right-click menu** (cut, copy, paste) is drawn by Windows' web view, which is set up once per start of the app. A language chosen later shows there from the next start.
- **The Anki file and the full backup** keep their Persian column titles and kinds in either language. They are files for the reader's other tools; the cards inside follow each Lookup's own language.
- **A change of switch and choice in one click** (none of the windows makes one, but the app accepts it) tells each window twice; each reads its settings twice.
- **`AppChoices` and the switches of ticket 12** are kept the same way, in two small classes. They change for different reasons.
- **The request is written out twice in `Engine.cs`,** with and without the refusal fallback: the Claude library sets a request once, when it is made, and a request without the fallback must say nothing of it.
- **Persian is the first choice everywhere it is unknown:** in the Notebook, in the extension's copy, and in a reply that doesn't say.
- **The extension checks the settings it reads in two places,** the background script and the pages. The background script is a module and the pages' scripts are not, so they share no code.
- **The language goes to the Meaning Engine and to the reply's start separately** in `LookupRunner`: the one is the question, the other what the panel is told.

### New wording

- **The Lookup section:** «زبان توضیح» — «زبان معنی‌ها، و زبان پنجره‌ها، منوی کنار ساعت و پنل. کلمه‌های ذخیره‌شده به زبان خودشان می‌مانند.» — «فارسی» / "English". «مدل» — the spec's line of guidance, in Persian: «Sonnet پیش‌فرض است. Haiku خیلی ارزان‌تر است، ولی در آزمایش فقط حدود نیمی از جواب‌های فارسی‌اش طبیعی بود. Opus تقریباً هم‌کیفیت Sonnet است، با حدود دو برابر هزینه.»
- **The Panel section:** «اندازه‌ی نوشته» — «از پنل بعدی دیده می‌شود.» — «کوچک», «متوسط», «بزرگ».
- **English, everywhere:** the windows' table in `Pages/language.js`; the tray menu, tooltip and "Save as" windows in `AppText.cs`; the panel's words in `extension/src/content/panel.js`; the page notices in `extension/src/content/main.js`.
