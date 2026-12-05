# Explanation contract

Type: grilling
Status: resolved
Blocked by: 05, 10
Map: [Realtime Dictionary v1](../map.md)

## Question

Exactly what does the popup show when it opens, and what does Examples add?

- For each Explanation Language (English, Persian): which parts appear and in what order. For example: the Expression found and its kind (idiom, phrasal verb, ...), a short definition, the Sense in this sentence, a natural Persian rendering of the user's own sentence, Persian equivalents and how their nuance differs, tone or register (slang, sarcasm, British), and warnings about literal-meaning traps.
- What Examples adds: how many examples, whether each gets a Persian translation, and whether they load only on click or ahead of time so the popup expands instantly.
- How the Explanation Language is chosen: one setting, or a switch on each popup.
- What the popup says when there is no special expression, or when it isn't sure.
- The two Meaning Engine operations: (sentence, selection, Explanation Language) → Explanation, and (the chosen Sense) → Examples.

Starting point: the labelled lines of the draft prompt from the [Meaning quality test](10-meaning-quality-test.md):
- EXPRESSION, KIND, MEANING;
- then DETAIL in English, or EQUIVALENTS and DIFFERENCE in Persian;
- then IN THIS SENTENCE and WATCH OUT.

The user rated these 42/54 native in Persian. That test also showed one model ignoring an Explanation Language given only in the system prompt.

Hard to reverse once lookups are saved: likely an ADR.

## Answer

Settled with the user in a grilling session (2026-12-04). The user's rule: **show only what is needed**, both for a clean panel and to save cost. The full tested answer is cut down to essentials; everything else waits for a click.

**Changed on 2026-12-05** ([ADR 0004](../../docs/adr/0004-a-lookup-explains-the-expression-only.md)): parts 3 and 6 below, the reader's sentence and the sentence in Persian, were taken out of the first view, in English mode too, and the `IN THIS SENTENCE` line out of Explain.

**First view of the panel (Persian), in this order:**
1. **Pronunciation** of the whole Expression in its dictionary form: dictionary IPA symbols (as Oxford and Cambridge use), **British only**. No Persian-letter spelling.
2. **The Expression and its kind.** The kind is shown in the panel's language (اصطلاح، فعل عبارتی، طعنه …).
3. **The reader's sentence,** with the Expression highlighted (from "Popup design").
4. **Meaning:** the Sense in this sentence, one short line.
5. **Persian equivalents:** one to three, still ordered from neutral to informal, but **without** register notes such as «معمولی» or «خودمانی».
6. **The sentence in natural Persian.**
7. A link, **«مثال و توضیح بیشتر»** (English panel: "Example and more"), at the end. It replaces the "Examples" link from "Popup design".

**After a click on that link,** in the same panel below the meaning:
- **One Example** (not three), with its Persian version underneath (as approved in "Popup design").
- **Details, only when they really matter:** how the closest Persian idiom differs, a warning about a misreading or literal trap, and a second possible reading of the sentence.
- This part is made by a second call **only when clicked**, so it costs nothing otherwise.

**English mode:** the same rule. First view: pronunciation, the Expression and its kind, the sentence, the meaning, the sentence in plain English. The nuance and tone line (DETAIL) and the warning go behind the click.

**Explanation Language:** **one setting, Persian by default.** There's no switch on the panel.

**"Not this meaning?":** it replaces the answer with the next most likely Sense, and the first answer is kept and marked rejected, so bad answers can be reviewed when quality is checked. If the sentence allows no other reading, it says so in one line.

**Plain words, doubt, failure:**
- A plain word gets the same panel, with the kind "word".
- When a sentence allows two readings, the likelier one is shown, and the other goes into Details.
- No confidence score.
- If no answer arrives (no connection, an error), the panel shows one line in the Explanation Language, "Couldn't explain this, click to try again", and **nothing is saved**.

**Why minimal: measured on the 54 Persian answers from the Meaning quality test (Sonnet 5.5, low).**
- The model wrote WATCH OUT in **54/54** answers and DIFFERENCE in **44/54**, although both were marked "only when useful". Together they were about **164 of 388 output tokens (42%)**. There were about three register notes per answer.
- Output is about 90% of the cost of a Lookup.
- **Estimate for the new shape:** about $0.0026 per Lookup for the first view, and about $0.003 for each click on «مثال و توضیح بیشتر». At 900 Lookups a month, with one click in five, that is **about $3 a month instead of ~$5**. The whole answer should finish in about 2.5 s instead of ~4.1 s.

**The Meaning Engine operations** (technical, decided by Claude):
1. **Explain:** (the sentence, with a little context and the pointed word marked `[[…]]`; the Explanation Language) → the first view. The Explanation Language goes both in the second, uncached system block and in the user turn, because Haiku ignored it when it was only in the system prompt. The output stays **plain labelled lines**: they stream, are easy to parse and are saved as they are. The lines, in order:
   - `EXPRESSION`: as in the sentence — dictionary form.
   - `HIGHLIGHT`: the exact words of the sentence that form the Expression, in order, e.g. `turned | down` (without "it"), so the page and the sentence can light up a split Expression.
   - `PRONUNCIATION`: British IPA.
   - `KIND`.
   - `MEANING`.
   - `EQUIVALENTS` (Persian only).
   - `IN THIS SENTENCE`.
2. **More:** (the sentence, the Explanation just given, the Explanation Language) → `EXAMPLE` (English, Expression marked `[[…]]`, same Sense), then `TRANSLATION` (Persian only), then, each only when it really matters, `DIFFERENCE` (Persian), `DETAIL` (English) and `WATCH OUT`. A second reading goes under `WATCH OUT`. It reuses the same cached system prompt.
3. **Another meaning:** (the sentence, the pointed word, the Explanation Language, the rejected Explanation) → a new Explanation in the same lines, with a different Sense or a different Expression boundary.

**Not tested yet.** These changes alter the answer the user rated 42/54: the lines removed from the first call, no register notes, PRONUNCIATION and HIGHLIGHT added, and a separate More call. So the new shape has to be re-tested on the 54 sentences (see "Quality bar"). That re-test should check four things: that the Persian equivalents don't get worse once DIFFERENCE leaves the first call; that the British IPA is right (it comes from the model, since part 1 uses no dictionary data); that HIGHLIGHT names the right words; and that More really leaves out Details that aren't needed.

**Carry forward:**
- **Quality bar:** re-test the new shape before it becomes the baseline, as above.
- **Notebook model:** a Lookup saves its first view and any More it opened. Rejected answers are kept and marked. Failed Lookups are not saved. Each saved Explanation should record which version of this contract produced it, so later changes don't break old Lookups.
- **Settings (fog):** the Explanation Language is one setting, Persian by default. Where settings live is still open.

Recorded as [ADR 0001](../../../docs/adr/0001-minimal-explanation.md). Glossary: "Examples" became **Example** (one), and **Details** was added.

## Comments

**2026-12-05, from [Main window and settings](20-main-window-and-settings.md):** the one language setting now also sets the language of the app's own windows, the tray menu and the notifications, not only the Explanation and the panel's labels.

**2026-12-05, from [Lookups on text that isn't an English word](21-not-an-english-word.md):** the Explain answer gains two KIND labels, `name` and `abbreviation`, and a language tag for foreign words (`word, French`). A `name` answer is short: no `IN THIS SENTENCE`, no More link, and it isn't saved. One new line, `NO EXPLANATION: <why>`, replaces the Explain lines when the sentence isn't English or the text is no language at all. For a sentence above about 40 words the model reads all of it but writes `IN THIS SENTENCE` only for the marked part the panel shows.
