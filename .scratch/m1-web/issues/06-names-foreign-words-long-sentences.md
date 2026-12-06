# 06: Names, foreign words, text that isn't English, and very long sentences

**What to build:** the Meaning Engine handles the cases where the reader's word is not an ordinary English Expression in an ordinary sentence. A plain name gets a short panel and is not saved. A foreign word inside an English sentence is explained and saved with its language named. Text in another language, or no language at all, gets one line. A very long sentence is read whole; the Notebook shows only the part around the Expression. Spec: [Milestone 1](../spec.md), "The Meaning Engine" (prompt additions) and "The extension on the page"; decisions: [Lookups on text that isn't an English word](../../v1/issues/21-not-an-english-word.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 03 The full panel.

**Status:** resolved

- [x] The prompt gains the KIND labels `name` and `abbreviation`, the language tag for foreign words, the short `name` answer, and the `NO EXPLANATION` line. No Test Set sentence is used in its worked examples.
- [x] A plain name shows a short panel: the pronunciation, the kind "name", one line on what it names (no guessed facts), and its Persian spelling; no «مثال و توضیح بیشتر», no "Saved to Notebook".
- [x] A name is not saved to the Notebook; pointing at it again before the tray app closes is free; its cost is in the ledger. "Not this meaning?" works on it.
- [x] A name used with a meaning of its own ("a Trojan horse") and an abbreviation ("NATO") are explained and saved as ordinary Expressions.
- [x] A foreign word or phrase inside an English sentence is explained and saved, with its language shown in the kind.
- [x] A sentence that isn't English, garbled text or a piece of code shows one line in the Explanation Language (for example "This text isn't English") and is not saved. When the browser's language detector is sure about the paragraph, no model call is made.
- [x] A sentence of any length is sent to the model whole. The panel shows no sentence ([ADR 0004](../../docs/adr/0004-a-lookup-explains-the-expression-only.md)), so nothing is cut for it.
- [x] When no sentence end is found within about 300 words, about 150 words on each side are sent.
- [x] The Notebook keeps the whole sentence as the Lookup's identity. For display, a sentence above about 40 words is cut around the Expression at clause punctuation, with "…" at the cut ends, wide enough to hold every HIGHLIGHT word.
- [x] About ten new test sentences for these cases are added beside the Test Set for the quality check.
- [x] After this ticket, Claude suggests a Test Set check to the user, with a one-line reason and its cost; it runs only if the user says yes, and the user sees only answers with a different meaning. (Suggested on 2026-12-06; the user said yes, and it was run the same day: see the comments.)

## Comments

**2026-12-06, built.** Tests: 165 in the tray app (seam 1; the paid one skipped) and 130 in a real browser (seam 2). New: `NamesAndTextThatIsNotEnglishTests.cs` and `LongSentenceTests.cs`; `names-and-text-that-is-not-english.spec.js` on a new fixture page, `other-texts.html`. The instructions are version 4 (`system-prompt-v4.txt`). The Notebook file is version 3: `lookup` has a new column, `shown_part`. The new test sentences are in [sentences-names-and-other-texts.json](../../v1/prototypes/meaning-quality-test.prototype/sentences-names-and-other-texts.json) (ids 55 to 67).

### How it works

- **Instructions version 4** add a section on names, abbreviations, foreign words and text that isn't English:
  - `KIND: name`, with a short answer. MEANING says what kind of thing it is, and who or what only when widely known; it never guesses facts. EQUIVALENTS gives the one usual Persian spelling.
  - `KIND: abbreviation`.
  - The language right after the kind of a foreign word (`fixed phrase, Latin`).
  - `NO EXPLANATION: <why>` in place of the Explain lines.

  The worked examples (Margaret, "per se", a German sentence) are in no Test Set sentence.
- **A plain name is not saved.**
  - The tray app reads `name` as the first part of KIND and keeps the answer in memory (`UnsavedAnswers`) until it closes, under an id of its own. The end says `saved: false` and gives that id.
  - Pointing at the name again replays it free.
  - Its call is in the ledger with no Lookup id. More on it answers 404.
- **"Not this meaning?" on a remembered name** sends the name, and any name rejected before it, as rejected.
  - A real Explanation that comes back is saved as a new Lookup, with the rejected names written first, marked rejected.
  - Another name takes the first one's place under the same id.
  - `NO OTHER READING` leaves the name as it was.
- **"Not this meaning?" on a saved word that brings a name** keeps the name as the Lookup's answer (the Lookup keeps every answer it got), but shows it as a name: `saved: false` with the Lookup's id, and no More. A repeat shows it the same way. The spec now says that the Notebook window and the Anki file leave such a Lookup out.
- **`NO EXPLANATION`**
  - The panel shows the one line where a notice goes, with no link and nothing lit up. Lines the model writes after it are dropped.
  - The line is remembered for the whole sentence until the tray app closes, so any word of that sentence is free.
  - A saved Lookup of the same sentence is found first.
- **The browser's language check** (`chrome.i18n.detectLanguage`) reads the paragraph around the word, 500 characters on each side. When it is sure and finds no English, the panel says «این متن انگلیسی نیست.» and nothing is asked of the tray app.
- **Long sentences**
  - The tray app sends to Claude whatever sentence it gets, whole. The extension sends a sentence of up to 300 words whole; above that, it sends 150 words on each side of the pointed word.
  - The Notebook keeps the whole sentence. Above 40 words it also keeps `shown_part`: the clauses that hold the pointed word and every HIGHLIGHT word, widened one clause at a time on each side while the part stays within 40 words, with "…" at each cut end.
  - The part follows the Expression of another meaning.

### Decisions made while building

- **The browser checks the paragraph,** not the sentence with the text around it. The text after an English sentence can be the next paragraph, in German.
- **Garbled text counts as "not English"** when the browser is sure. Otherwise the model decides.
- **A name's Explain call stays in the ledger with no Lookup id,** even when "Not this meaning?" saves a Lookup later.
- **A clause longer than 40 words is not cut inside.** A long sentence that can't be cut (no clause punctuation) is shown whole, and `shown_part` stays empty.
- **`shown_part` is worked out once,** when the answer is saved, not each time it is shown.
- **The text before and after the sentence is still not sent to Claude** ([ADR 0004](../../../docs/adr/0004-a-lookup-explains-the-expression-only.md)).

### Review

Two reviewers read the work (standards; the spec). Fixed, each with a test that failed first:

- "Not this meaning?" on a saved word that brought a name saved the name, with the saved line and the More link (see above).
- A `NO EXPLANATION` remembered for a sentence hid a word of that sentence saved before it.
- A long sentence with nowhere to cut kept a second copy of itself as its shown part.

Also:

- GLOSSARY ("Explanation Language") and the spec's Explain events now match the code.
- The test helpers `ReadersTurn` and `LineEvent` moved to `Support/Sentences.cs`.
- Clearer names: `AskedByLink`, `askByLink`, `partToSend`, `AnswerShape.ExplanationOr`.

### Left on purpose

- **The tray app's limit of 4,000 characters on a sentence stays.** A part of 301 words is longer only when its words average more than 13 letters.
- **Only the Test Set check tests the model's labels** (that "NATO" is an abbreviation, that "a Trojan horse" is no plain name). The tray tests play the labels back.
- **The new sentences have no approved Persian yet.** The check compares their kind, meaning and outcome, not their Persian.
- **A name's answer uses the Explanation type.** Only its KIND says it is a name.
- **Nothing reads `shown_part` yet.** The Notebook window, in a later ticket, will show it.

### The Test Set check (2026-12-06)

The user said yes. [retest_v4.py](../../v1/prototypes/meaning-quality-test.prototype/retest_v4.py) ran Explain on the 54 Test Set sentences and the 13 new ones, with the tray app's own instructions and request (Sonnet 5.5, effort low). It checked the answers automatically. Then Opus 5.5 compared each meaning with the answer key (the 54) or the expected meaning (the 13); the three texts that aren't English were checked automatically only. Round `v4` in `retest-results.jsonl` and `retest-judge.jsonl`. **Cost: $1.01** ($0.21 Sonnet, $0.80 Opus).

- **Different meaning: 0.** As good: 53; worse: 11 (a weaker equivalent, such as «شماتت» for "Schadenfreude"). Nothing was shown to the user.
- **No Test Set sentence was taken for a name, an abbreviation or text that isn't English.** "Nice work, Sherlock" stays sarcasm.
- **The 13 new sentences:**
  - Priya, Lisbon and Microsoft are names, each with its one Persian spelling and no guessed facts.
  - "Rose petals" is the flower: KIND `literal`, where `word` was expected; not a name.
  - "a Trojan horse" is an idiom.
  - NATO and ASAP are abbreviations.
  - Schadenfreude is `word, German`; carte blanche is `fixed phrase, French, formal`.
  - The French sentence, the line of code and the garbled text each got one `NO EXPLANATION` line.
  - "call off" in the 65-word sentence is right.
- **Still there from the last re-test (r8):** HIGHLIGHT misses or the Expression is too small in #20 "Oh great", #22 "Nice work, Sherlock", #32 and #36 "take … with a pinch of salt", #35 "can take it or leave it", #38 "her heart sank", and #33 "freshly squeezed".
