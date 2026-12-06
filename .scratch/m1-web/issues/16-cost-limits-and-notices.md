# 16: Cost limits and notices

**What to build:** the app keeps the reader inside the budget and says plainly when something is wrong: a notice when the month's cost passes $10, a stop at $20 (or when Anthropic's own workspace limit is hit), and a clear state when there is no internet. Saved Lookups and the Notebook keep working in every case. Decisions: [Quality bar](../../v1/issues/12-quality-bar.md), [Part 1 setup: the tray app as the backend](../../v1/issues/19-part-1-setup-decisions.md), and the notices table in [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 08 Overview and the small window.

**Status:** resolved

**From 08:** both windows show the month's cost on the bar from `windows.js`, where $10 and $20 are written once (`REMINDER_AT`, `STOP_AT`); the stop itself belongs in the tray app. Overview's `notice` (`GET /app/api/overview`) says `none`, `key-missing` or `key-rejected`; this ticket adds its other values, and the boxes and the status pill («متوقف») that go with them.

**From 12:** the grey tray icon exists: `TrayApp` makes it once (`GreyCopy`) and shows it while paused, from `ShowSwitches`; the stop and no internet should share that place rather than set the icon on their own. Overview's `notice` now also says `paused`, after the two key problems; each entry of `NOTICES` in `windows.js` names its box's look (`stop`, `off`) and its pill. Pause sends no panel and refuses repeats too ("No panel opens"); this ticket's "a repeat still shows" applies to its own states only.

**From 13:** the app's notifications are new here, and follow the Explanation Language like the rest of the app: their words, in both languages, go in `AppText.cs`, beside the tray menu's and the tooltip's. The panel's lines for the stop and for no internet go in `PANEL_WORDS` (`content/panel.js`), in both languages. Every new text of the windows needs its English in `ENGLISH` (`Pages/language.js`); the tray test `PagesInEnglishTests` checks it.

**From 14:** the app's checks before a Lookup starts are in one place, `ExtensionSettings.WhyNothingStarts` in `TrayServer.cs` (Pause, then a site turned off), and each is answered with one notice (`NoticeReply`). The page closes its panel on those two notices (`paused`, `site-off`) and reads the settings again. The stop and no internet are not like them: a repeat still shows, and the panel shows a line. So they belong after the repeat check, not there.

**From 15:** `ExtensionSettings` is gone. The settings the pages and the windows follow are read once into `ReaderSettings` (`ReaderSettings.cs`): the switches, the choices, the sites turned off and the panel's place. `WhyNothingStarts` is there now, and `ForPages` is what `POST /settings` answers. Both `TrayServer` and `WindowApi` take it.

- [x] When the month's cost passes $10: one Windows notification (once per month) and a yellow box in both windows until the month ends; nothing in the panel; the tray icon is unchanged.
- [x] When the month's cost reaches $20: no more model calls until the next month; one Windows notification (once); a red box in both windows; one line in the panel in place of the Explanation; a grey tray icon.
- [x] The total is checked before every model call; the stop lifts by itself when the new month (UTC) starts.
- [x] When the API reports that the workspace's spend limit is reached, the app shows the same stop.
- [x] With no internet: one line in the panel, a yellow box with a "try again" button in both windows, a grey tray icon, and no notification.
- [x] In every one of these states, a repeat of a saved Lookup still shows its saved answer and the Notebook still opens.
- [x] A short hand checklist in this ticket covers the Windows notifications and the tray icon's colour.

## Hand checklist

The agent checked both windows in a hidden browser, on made-up data, with the app driven into each state, and the panel in the test browser:

- [x] **Past $10:** a yellow box in both windows, «هزینه‌ی این ماه از ۱۰ دلار گذشت» — «مصرف عادی حدود ۵ دلار در ماه است. در ۲۰ دلار، جست‌وجو تا آخر ماه متوقف می‌شود.» The pill stays «آماده».
- [x] **No internet:** a yellow box «به اینترنت وصل نیست» with the button «دوباره امتحان کن», and the pill «بدون اینترنت»; the $10 box stays under it. A click while still offline says «هنوز به اینترنت وصل نیست.»; once back, «وصل شد.» and the box goes.
- [x] **Anthropic's limit:** a red box «جست‌وجو تا اول ماه بعد متوقف است», saying the account's limit is reached though this app's count shows less, and the pill «متوقف».
- [x] **$20 reached:** a red box saying the month's cost reached $20; the $10 box goes. While paused, the windows still say the stop.
- [x] **English chosen:** the boxes and the pill in English.
- [x] **The panel's line** for each, in Persian and in English. The line for no internet tries again when clicked; the stop's line can't be clicked.

Left for the reader, on their installed copy (ticket 17):

- [ ] **No internet.** Turn off the Wi‑Fi and Ctrl+click a word not looked up before: the panel says «به اینترنت وصل نیست. کمی بعد دوباره امتحان کنید.», the tray icon turns grey, its tooltip says «دیکشنری: بدون اینترنت», and no notification comes. Ctrl+click a word looked up before: its saved answer shows. Turn the Wi‑Fi back on and click «دوباره امتحان کن» in the main window: it says «وصل شد.», and the icon has its colour again.
- [ ] **The two notifications and the grey icon of the stop.** Normal use never reaches $10, so they are shown on a trial copy of the app with a made-up month, with the reader watching (ticket 17): «هزینه‌ی این ماه از ۱۰ دلار گذشت» once, with the icon unchanged; then «جست‌وجو تا اول ماه بعد متوقف شد» once, with the icon grey and its tooltip «دیکشنری: متوقف».

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 436 passed (the paid test skipped). New: `CostLimitsTests.cs` (21). `MainWindowTests` also checks that a stranger can't use "try again".
  - **Browser:** 201 passed, on a copy of the extension that uses other ports, because the reader's own tray app was running; nothing of theirs was touched. New: `cost-limits-and-notices.spec.js` (9). After the review changed the panel's line for Anthropic's limit, that file and `full-panel.spec.js` ran again: 40 passed.
- **The Notebook file's tables did not change.** Three settings of this PC are new rows in the `setting` table, each holding a month written like `2026-12`: `spend-limit-month` (Anthropic's limit was reached that month), `cost-reminder-announced-month` and `stop-announced-month` (that month's notification was shown).

### How it works

**Before every model call** (Explain, More, "Not this meaning?"), the app adds up the month's cost from the ledger. At $20 or more it makes no call, and answers with the stop. The month is the calendar month in UTC, so the stop lifts by itself at midnight UTC on the first.

**Anthropic's own limit.** When Anthropic refuses a call because the account's limit is reached, the app shows the same stop and remembers it for the month. Each Lookup still asks Anthropic, since a refused call costs nothing: the stop lifts as soon as a call is answered again (the reader raised the limit), or at the new month.

**No internet.** When a call can't reach Anthropic at all (the address can't be looked up, or no connection can be made), the panel says so and the windows show a yellow box with «دوباره امتحان کن». The button asks whether Anthropic's address answers, and the box goes when it does. The next Lookup that gets through clears it too. A connection lost in the middle of an answer stays "couldn't explain this", as before: that call had reached Anthropic.

**What the reader sees:**

| | Panel | Windows | Tray icon | Notification |
|---|---|---|---|---|
| Past $10 | nothing | yellow box | unchanged | once a month |
| $20 reached | one line | red box, pill «متوقف» | grey, «دیکشنری: متوقف» | once a month |
| Anthropic's limit | one line | red box, pill «متوقف» | grey, «دیکشنری: متوقف» | once a month |
| No internet | one line; a click tries again | yellow box with «دوباره امتحان کن», pill «بدون اینترنت» | grey, «دیکشنری: بدون اینترنت» | none |

In every state a saved Lookup still shows its saved answer (and its More, once saved), and the Notebook opens.

**The windows show one problem at a time,** in this order: the key missing, the key refused, the stop, Pause, no internet. The yellow $10 box is apart from them and shows with any of them, until the $20 stop.

**The windows and the tray icon hear of a change** when a call ends, and within a minute of a new month: the app looks again every minute.

### Decisions made while building

- **Anthropic's errors, from its current documentation** (API errors, and rate limits): a limit set in Anthropic's Console comes back as 400 `invalid_request_error`, "You have reached your specified (workspace) API usage limits"; the account's monthly cap comes back as 429 `rate_limit_error` with `error_code` `enforced_spend_limit_reached`. Both are the stop. A 402 `billing_error` (a payment problem) or a credit balance too low is "couldn't explain this": neither lifts at the new month.
- **The stop is announced once a month, whichever kind came first.** After the notification for Anthropic's limit, reaching $20 in the same month brings no second one; the box says which.
- **No $10 notification after the stop:** a month that jumps past $20 shows only the stop.
- **"Try again" sends no key and calls no model.** It asks Anthropic's address for its headers only: it costs nothing, and any answer means the internet is back.
- **The panel's line for no internet can be clicked to try again,** as "couldn't explain this" can. The stop's line can't: nothing changes until the next month.
- **One grey icon for Pause, the stop and no internet;** the tooltip says which.

- **"Not this meaning?" at the stop changes nothing:** the answer is not marked rejected, since nothing is asked in its place. The reader asks again next month. With no internet it is marked rejected, as when an answer fails: the reader's judgement stands whatever comes of asking.

### Review

Two reviews ran: one against the project's standards, one against this ticket.

- **Fixed after the review against this ticket:**
  - "Not this meaning?" at the stop marked the answer rejected though nothing was asked: it now changes nothing (a test reads the answer from the Notebook file).
  - Two lines were not the approved prototype's: the panel's line for Anthropic's limit is now «جست‌وجو تا اول ماه بعد متوقف است.», and its notification «سقف ماهانه‌ی حساب پر شده است. …», without the company's name.
  - $10 and $20 were written in five places. The app's own are in `ClaudeAccess`; the notifications are made from them, and a test checks that the windows (`windows.js`) and the panel's line (`panel.js`) say the same.
- **Fixed after the standards review:**
  - The notifications have names of their own (`Announcement`), not the panel's notices mixed with a word, so the text for each is chosen without a fallback.
  - The settings that hold a month say so in their names (`…-announced-month`); a test reads all three from the Notebook file.
  - Smaller: the stop is worked out in one place; "try again" returns nothing no one reads; the step that takes a due notification is named for what it does; a comment named a method by its old name, another left no internet out, the tray's summary now says a key problem doesn't grey the icon; the new tests write the notices' names as the other tests do; the main window's "try again" and key check reuse what the page already has.
- **Left as they are:**
  - The order of the problems (the stop, Pause, no internet) is written in two places, the windows' Overview and the tray icon, each with a comment pointing at the other: the windows also show the key problems first, the icon doesn't.
  - `ClaudeAccess` holds both the budget and "try again": both are what keeps a Lookup from Claude, and the windows and the icon ask one place about both.
  - "Stop", "reminder" and "spend limit" are not yet in `GLOSSARY.md`; noted for a glossary pass.

### Left on purpose

- **Two Lookups started together at $19.99** both run, and the month can end a little over $20.
- **"No internet" shows after a couple of seconds:** Anthropic's library tries again twice before it gives up. On a network that swallows connections instead of refusing them (a broken router, rare), each try waits for Windows to give up on it, and the line can take about a minute.
- **The account's monthly cap** (the 429 refusal) is tried again by Anthropic's library too, so with that cap reached each Lookup waits a few seconds before the stop shows. That cap is far above $20, so the app's own stop comes first.
- **No internet is known only from the last try.** After a restart with no internet, the windows say «آماده» and the icon has its colour until a Lookup fails.
- **The look every minute runs on real time,** not on the tests' clock; the tests move the clock and ask again.

### New wording

- **The panel:** «جست‌وجو تا اول ماه بعد متوقف است (سقف ۲۰ دلار در ماه).» — «جست‌وجو تا اول ماه بعد متوقف است.» — «به اینترنت وصل نیست. کمی بعد دوباره امتحان کنید.» English: "Lookups are stopped until next month (the $20 a month limit)." — "Lookups are stopped until next month." — "Not connected to the internet. Try again in a moment."
- **The windows' boxes:**
  - «جست‌وجو تا اول ماه بعد متوقف است» — «هزینه‌ی این ماه به ۲۰ دلار رسید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید مثل همیشه کار می‌کنند.» / «سقف ماهانه‌ی حساب Anthropic پر شده است، هرچند شمارنده‌ی این برنامه کمتر نشان می‌دهد. دفترچه مثل همیشه کار می‌کند.»
  - «به اینترنت وصل نیست» — «معنی کلمه‌های تازه نمی‌آید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید بدون اینترنت کار می‌کنند.» — «دوباره امتحان کن»; after a click «هنوز به اینترنت وصل نیست.» or «وصل شد.».
  - «هزینه‌ی این ماه از ۱۰ دلار گذشت» — «مصرف عادی حدود ۵ دلار در ماه است. در ۲۰ دلار، جست‌وجو تا آخر ماه متوقف می‌شود.»
  - Pills: «متوقف», «بدون اینترنت». Their English is in `Pages/language.js`.
- **The notifications:** «هزینه‌ی این ماه از ۱۰ دلار گذشت» with the same line as the box; «جست‌وجو تا اول ماه بعد متوقف شد» with «هزینه‌ی این ماه به ۲۰ دلار رسید. دفترچه‌ی کلمه‌ها مثل همیشه کار می‌کند.» or «سقف ماهانه‌ی حساب پر شده است. دفترچه‌ی کلمه‌ها مثل همیشه کار می‌کند.» In English: "This month's cost passed $10", "Lookups stopped until next month", "This month's cost reached $20. The Notebook works as always.", "The account's monthly limit is reached. The Notebook works as always."
- **The tray icon's tooltip:** «دیکشنری: متوقف», «دیکشنری: بدون اینترنت»; "Dictionary: stopped", "Dictionary: no internet".
