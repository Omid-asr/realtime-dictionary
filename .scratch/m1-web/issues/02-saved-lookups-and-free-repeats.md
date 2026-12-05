# 02: Lookups are saved, and repeats are free

**What to build:** every Lookup that gets an Explanation is saved in the Notebook under the web page it was read on, its cost is recorded, and looking up the same Expression in the same sentence again shows the saved answer at once without asking Claude. The panel gains a quiet "Saved to Notebook" line. Spec: [Milestone 1](../spec.md), sections "Repeats", "The Notebook's data" and "Cost and limits" (the ledger only).

**Blocked by:** 01 First Lookup, end to end.

**Status:** resolved

- [x] A completed Explain saves a Lookup with every field the spec lists, including the exact text sent to the Meaning Engine, the model, the effort and the prompt version.
- [x] The Lookup belongs to a Reading Source named by the page title, with its website, identified by the page's address without the part after `#` and without tracking parameters. A second Lookup on the same page joins the same Reading Source.
- [x] Every model call adds one ledger row (time, operation, model, token counts, cost, outcome), also when the call fails.
- [x] The format guards run before the answer is shown or saved: `[[ ]]` stripped from HIGHLIGHT, an equivalent with Latin letters dropped, unlabelled lines ignored, the last complete answer kept if the model repeats itself.
- [x] Pointing again at any HIGHLIGHT word of a saved Lookup in the same sentence (same Explanation Language) streams the saved answer with no model call and records a repeat; pointing at another word in that sentence makes a new call.
- [x] If a new call returns an Expression already saved for that sentence, it is counted as a repeat of that Lookup, not a duplicate; the call's cost stays in the ledger.
- [x] A second trigger for a request that is still streaming joins it instead of starting a second call.
- [x] Closing the panel before the answer finishes still saves the Lookup; a failed Lookup is not saved.
- [x] The extension reports the times to the first words and to the whole first view, and they are stored with the Lookup.
- [x] Every record has a time-ordered unique id made on the device, created and changed times, its device, a deleted mark and an empty owner field; General exists with its fixed id.
- [x] The panel shows "Saved to Notebook" once the Lookup is saved.

## Comments

**2026-12-05, built.** The Notebook is one SQLite file, `notebook.db`, in the app's data folder (`%LOCALAPPDATA%\RealtimeDictionary`), opened only by the tray app. Tests: 87 in the tray app (seam 1), 21 in a real browser (seam 2).

### How it works

- **The tables:** `reading_source`, `lookup`, `answer`, `repeat`, `model_call` (the ledger) and `this_device`. Things that are counted (repeats, model calls, answers) are rows that are added, never numbers that are changed, so two devices can sync later without losing a count.
- **Explain no longer depends on the panel.** Each Lookup runs to its end in the tray app whoever is listening. That is what makes "closing the panel still saves" and "a second trigger joins" true: a second request for the same word in the same sentence reads the same reply from its first event.
- **The reply has two new things:** `end` carries the saved Lookup's id (`lookupId`), and a `restart` event tells the panel to empty itself when the model writes its answer a second time.
- **Timing:** the page script measures from the click, and the background script posts the two times to `POST /timing`. Only the first report for a Lookup is kept. A repeat reports nothing.
- **The tests read `notebook.db` directly.** There is no way to read the Notebook through the local API until ticket 09, and the file's tables are a lasting format (syncing and the backup read them), so checking them is checking the contract.

### Decisions made while building

- **A repeat is decided by place, not by spelling.** The Lookup stores where its HIGHLIGHT words stand in the sentence (`highlight_spans`). Pointing at one of those places is a repeat; the same word elsewhere in the sentence is not ("it" in "I think it is late, so let's call it a day").
- **The same Expression means the same dictionary form in the same place.** "She can open the can" gives two Lookups. The spec reviewer found the first version compared the dictionary form alone; fixed, with a test.
- **A word that was once answered with a saved Expression is free from then on.** Pointing at "it" in "turned it down" costs one call, which returns the Expression already saved; that is counted as a repeat, and "it" is then remembered as belonging to that Lookup. The spec names only HIGHLIGHT words; without this the same click would be paid for every time.
- **An answer must have every line of an Explanation to be saved** (seven in Persian). One with a line missing ends in the "couldn't explain" notice and is not saved; its cost is still in the ledger.
- **Money is stored as whole billionths of a dollar** (`cost_nano_usd`), so adding up thousands of small costs loses nothing. A model the price list doesn't know is priced as the dearest one: too high is safer than too low. When Anthropic's fallback model takes over, each attempt is priced at its own model's rate.
- **Explain now refuses a request without a web address, a known browser (Chrome, Edge) or a known trigger**, because a Lookup can't be saved without them.
- **Persian wording** of the saved line, «در دفترچه ذخیره شد», is from the approved popup prototype.

### Review (two reviewers, standards and spec)

No documented standard broken; all eleven boxes met. Fixed: the duplicate rule above; a model call that fails in an unforeseen way now still gets its ledger row; a Lookup's background work can no longer fail in a way that stops the app from closing cleanly; a failed start leaves nothing open; a repeat whose count can't be written still shows as saved.

Left as they are, on purpose:

- **When a new call is folded into an older Lookup, its times can be stored with that Lookup** if the older one never got a report (its panel was closed early). They are a real wait for a real call, so the month's average stays honest.
- **A HIGHLIGHT line the model writes wrongly** (no ` | ` between the parts) leaves only the pointed word as the Expression's place. The other word then costs one call and is free after that.
- **Glossary:** "repeat" and "cost ledger" are used as the spec uses them but have no entries of their own in `GLOSSARY.md`. ADR-0003 says "cost counter" for the same thing.
- **For ticket 04:** a Lookup whose answers were all rejected is skipped when looking for a repeat but still matched after a call. **For ticket 10:** a deleted Reading Source is joined again by its address.
- Only the Sonnet 5.5 row of the price list is used today; the other rows are there for the fallback model and for the day the model changes.

### Tried by the user in Chrome (2026-12-05)

With the real tray app, the real Claude and the reloaded extension, on a search results page. The user's words: the second time the answer came at once, and the saved line was there.

The Notebook file after the try agrees: one Lookup under a Reading Source for that page, one answer, two repeats of the same pointed word, and one ledger row (outcome `done`, 2.6 cents, most of it the first write of the cached instructions). The repeats added no ledger row.

One thing to look at in `STEP-BY-STEP.md` step D6: this Lookup's first words reached the screen 5.9 s after the click, while the tray app counted 2.2 s from its call to Claude's first words. So about 3.7 s went by outside the call. It was the first Lookup after both the tray app and the extension were restarted, and it is one sample; where the time went is not measured.

Three more Lookups by the user 26 minutes later, with nothing restarted in between: first words on screen after 1.8 s, 1.2 s and 1.0 s, and the whole first view after about 3 s each. The time outside the call to Claude was 94 ms, 8 ms and 7 ms. So the 3.7 s was a cost of the first Lookup after a restart only; which of the two restarts caused it is still not measured. Each of these three cost about 0.4 cents, the cached instructions being read instead of written.
