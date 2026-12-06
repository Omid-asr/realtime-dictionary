# 09: Notebook: see and find Lookups

**What to build:** the Notebook section of the main window («دفترچه‌ی کلمه‌ها») lists every saved Lookup so the reader can review them: newest first, by Reading Source or A–Z, with one search box and filters, and the full Explanation one click away. Spec: [Milestone 1](../spec.md), "The local API" (Notebook); decisions: [Notebook model](../../v1/issues/13-notebook-model.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 07 The app by the clock.

**Status:** resolved

- [x] The main list shows all Lookups, newest first. Each row has the Expression, its sentence with the Expression in bold, and the short Persian meaning.
- [x] A click on a row opens the full Explanation as the panel showed it (the last answer not marked rejected; when every one is rejected, the last one), plus More if it was opened, and how many times it was seen.
- [x] The list can be ordered by Reading Source (pages of one website shown together) and by Expression A–Z; the same Expression in several sentences is grouped under that Expression.
- [x] One search box searches the English Expression, the sentence and the Persian.
- [x] Filters: Flagged, rejected, General, Known. (Setting the Flag and Known comes in ticket 10; the filters already work on stored marks.)
- [x] The list stays quick with several thousand Lookups (results come in pages).
- [x] No row links back to the web page, and no address is shown as a link.
- [x] The small window's Notebook button opens the main window on this section.

## Hand checklist

What the tests can't reach: the section in the real window, with the reader's own Notebook. Its look was checked by the agent in a hidden browser with made-up Lookups, under the app's own page policy.

- [x] «دفترچه‌ی کلمه‌ها» shows the words looked up so far, newest first: the English with its sentence (the Expression in bold), the Persian meaning under it, and the page, its website and the day in small grey letters.
- [x] A click on a row opens its Explanation under it, as the panel showed it (with the example, if «مثال و توضیح بیشتر» was clicked), and how many times it was seen; a second click closes it.
- [x] «بر اساس منبع» puts the words under their website and page; «الفبا» puts them A to Z, each Expression as a heading.
- [x] Typing in «جست‌وجو در دفترچه…» (an English word, or a Persian one) narrows the list as you type.
- [x] A word looked up in the browser while the main window is open shows at the top of the list when you come back to the window.

## Comments

**2026-12-06, built.** Tests: 239 in the tray app (seam 1; the paid one skipped). New: `NotebookTests.cs` (33 cases, and one speed test that runs alone). The extension did not change, so its browser tests were not run. Everything was tested with the fake Claude. The Notebook file goes to version 5: a new table, `known`.

### How it works

- **The list** is `GET /app/api/notebook?order=&filter=&search=&from=`, for the app's windows only. It answers 50 Lookups at a time and how many match in all. `GET /app/api/notebook/{id}` gives one Lookup in full. Neither reply holds a page address.
- **What is listed** (`Notebook.List`): every saved Lookup not deleted, with its answer on show. A Lookup whose answer on show is a name is left out.
- **A row:** the Expression (its dictionary form), the sentence (for a long one, its shown part) with the HIGHLIGHT words in bold, the short meaning (EQUIVALENTS, or MEANING when there are none), the Reading Source, the day, and how many times it was seen (1 + its repeats).
- **The orders:**
  - Newest first.
  - By Reading Source: the website read last first, its pages by the latest Lookup on each, then newest first. General is a source of its own.
  - A–Z: by the dictionary form, ignoring case and accents ("déjà vu" among the d's); one Expression's Lookups stay together, newest first.
- **The search** (`NotebookSearch`): every word typed must be somewhere in the Expression, the sentence, or the answer's meaning and equivalents. Case, the kind of quote, a half-space or a space, Arabic or Persian ye and kaf, and the short vowel marks make no difference.
- **The filters** work on what is stored: the Flag, an answer marked rejected, the General source, and the Known marks (new table `known`: one row per Expression, by its dictionary form as the Notebook compares it).
- **The page** (`Pages/notebook.js`): the next 50 come when the end of the list scrolls into view (or with «کلمه‌های بیشتر»). The search asks a quarter-second after the last key. When the section comes on show, or the window comes back, the first page is asked again, and the list is redrawn only if it changed.

### Decisions made while building

- **A Known Expression leaves the main list, searched or not, and only that.** The Known filter brings it back; Flagged, rejected and General show their Lookups whether Known or not, so a poor answer stays easy to find for the next quality check.
- **One filter at a time;** a second click on the one that is on turns it off.
- **Rows on the next page** that a new Lookup pushed down are not shown twice.
- **A–Z gives each Expression a heading** and leaves it out of its rows; by Reading Source, each website and page is a heading and the rows leave out the source.
- **New wording,** for what the prototype didn't show: «کلمه‌های بیشتر», «هنوز کلمه‌ای در دفترچه نیست…», «چیزی پیدا نشد.», «یک بار دیده‌شده», a date (in the Persian calendar) for Lookups older than two weeks. The count follows the prototype: «۵۰ تا از ۳۰۰۰ کلمه», or «۵ کلمه» when all are shown.
- **The speed limit:** four pages of a Notebook of 3,000 Lookups take under a second. The check runs alone, not beside the other tests.
- **The app's own functions in the file's queries** (the search, the A–Z key, the name check) are registered on the connection only; nothing stored in the file needs them. The name check reads only answers whose KIND begins "name", so it costs almost nothing.

### Review

Two reviewers read the work (standards; the spec). Fixed:

- **A Flagged or rejected Lookup of a Known Expression** was missing from its filter; now only the main list leaves Known out.
- **The search's words, kept between Lookups,** could be read half-changed by two lists asked for at once.
- **A row seen again, or given another meaning,** kept its old count and meaning when the window came back; the whole first page is now compared.
- **The name check in the list** could disagree with the app's own (a KIND of "name , informal"); the list now asks the app's own check.
- **Smaller:** the page's "next page" no longer shares its name with More; the Notebook's description mentions the Known marks; the card's Expression is the dictionary form as stored; the order and its groups are decided in one place.
- **Two type errors** in `main-window.js` from earlier work, found by the type check, are fixed.

### Left on purpose

- **Tests set the Flag, Known and General marks by writing the file,** because ticket 10 builds the doors that set them. Ticket 10 should move those tests onto its doors.
- **The page repeats the panel's look and its way of keeping English runs inside Persian lines** (`showLine`, the `.nb-full` styles): the panel lives in the extension, which has no build step to share them.
- **The search compares in the app, Lookup by Lookup.** With 3,000 Lookups this is quick enough; an index would be the next step if it ever isn't.
- **A test start retries on a port another test took first** (`TrayUnderTest`); this race showed up once the Notebook tests ran beside the others.
- **One unexplained failure:** `CostLedgerTests` "A repeat costs nothing" failed once during this work and passed in every run since (about ten). Watch for it.
