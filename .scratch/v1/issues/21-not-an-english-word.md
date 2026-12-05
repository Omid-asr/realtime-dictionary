# Lookups on text that isn't an English word

Type: grilling
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

A Lookup normally starts on an English word inside an English sentence (Ctrl+click, or the opt-in double-click or Dictionary Mode; [How a lookup starts on the PC](15-how-a-lookup-starts.md)). What should the panel do when it doesn't?

- **Not English:** a French or Persian word inside English text, or a whole page in another language. Other languages are out of scope (map), so this is only about what the reader sees.
- **Not a word to explain:** a number, a date, a web or email address, a piece of code, a symbol, or empty space between words or lines.
- **A name:** a person, a place, a brand. Explain it, say it is a name, or skip it?
- **Text already selected:** the reader has selected a few words or a whole sentence and Ctrl+clicks inside it. Is the selection a hint for the Expression, or ignored?
- **No ordinary sentence:** a very long sentence (a 200-word legal sentence), or no sentence at all (a heading, a menu item, a button, a caption).

For each case: is a Lookup made at all, is it saved to the Notebook, and does it cost a model call? Where the model is the one that notices (for example a name), the answer may need one more labelled line in the [Explanation contract](11-explanation-contract.md).

## Answer

Settled with the user in a grilling session (2026-12-05). The user accepted all seven recommendations. One rule runs through them: **only a real Explanation is saved**, and whatever the app can rule out by itself costs nothing.

| The reader Ctrl+clicks on … | What happens | Model call? | Saved? |
|---|---|---|---|
| Empty space, a number, a date, a web or email address, a symbol, a word in another script (Persian, Arabic, Chinese) | **Nothing.** No panel. | No | No |
| A foreign word or phrase inside an English sentence ("déjà vu", "Merci beaucoup") | A normal Explanation; the kind names the language (for example "French") | Yes | **Yes** |
| A word in a text that isn't English (a German or French page) | The panel opens with one line: "This text isn't English" | A very small one, or none | No |
| A plain name (a person, a place, a company) | A short panel: pronunciation, the kind "name", one line on what it names, its Persian spelling | Yes, a short one | **No** |
| A name with a meaning of its own ("a Trojan horse") | A normal Explanation | Yes | Yes |
| A word inside text the reader has selected | The selection is ignored; the word under the pointer is looked up as usual | Yes | Yes |
| A word in a heading, a caption, a button or a menu | A normal Explanation; that short text stands in for the sentence | Yes | Yes |
| A word in a box the reader types in | Nothing | No | No |
| A word in a very long sentence | A normal Explanation, but the panel shows and translates only the part around the Expression (about 40 words, "…" at the cut ends) | Yes | Yes |

**Notes on the user's choices**

- **Not a word:** the cost of this rule is that a few number-only Expressions ("24/7") aren't explained. The user accepted that.
- **Foreign word in English text:** it is part of the English text, so it is explained and saved like any Expression. Other languages stay out of scope: the line is drawn at the **sentence's** language, not the word's.
- **A text that isn't English:** one line instead of silence, so the reader can tell the app isn't broken.
- **Names:** the short panel has no sentence in Persian and no «مثال و توضیح بیشتر» link. It isn't saved because the Notebook is for learning Expressions, not names. "Not this meaning?" stays on it, because a capital letter can fool the model ("Mark", "Rose", "Bill" at the start of a sentence).
- **Selection:** ignored because the app can't read a selection in Acrobat, Foxit or the Kindle app (OCR only; [Windows capture test](08-windows-capture-test.md)), and the app should behave the same everywhere. "Not this meaning?" already covers a wrong Expression boundary. A selection hint could be added later in the browser without changing anything stored.
- **Buttons:** Ctrl+click on a button looks the word up and doesn't press it, the same rule as for links ([How a lookup starts on the PC](15-how-a-lookup-starts.md)).
- **Long sentences:** translating a 200-word sentence would be slow and costly (output is about 90% of a Lookup's cost) and wouldn't fit the panel. The model still reads the whole sentence, so the Sense isn't harmed.

**The same rules for the opt-in triggers:** double-click and Dictionary Mode follow the table above. In Dictionary Mode, resting on a number or empty space does nothing and costs nothing.

**Technical details** (decided by Claude; for the spec)

- **What counts as a word, checked by the app, free:** the text under the pointer must hold at least one Latin letter. Apostrophes and hyphens inside a word belong to it ("don't", "well-known", "o'clock"). Letters mixed with digits count as words ("1990s", "B2B", "COVID-19"). Web and email addresses are recognised by their shape and skipped. When the app skips, it leaves the click alone, so the browser or the reader handles it as usual.
- **Abbreviations and acronyms** ("NATO", "ASAP", "e.g.") are Expressions: explained and saved. New KIND label: `abbreviation`.
- **Foreign words:** KIND keeps its usual label and adds the language, for example `fixed phrase, French` or `word, Latin`. PRONUNCIATION is the one British dictionaries give for it.
- **Names:** new KIND label `name`. The answer has only `EXPRESSION`, `HIGHLIGHT`, `PRONUNCIATION`, `KIND`, `MEANING` and, in Persian, `EQUIVALENTS` with the one usual Persian spelling. No `IN THIS SENTENCE`. `MEANING` says what kind of thing the name is and, only when it is widely known, who or what it is in a few words; otherwise only what the text itself shows. It never guesses facts. A word made from a name ("Kafkaesque") or a name used with a meaning of its own ("a Trojan horse", "no Einstein") is an ordinary Expression, not a `name`.
- **Unsaved answers are remembered until the tray app closes,** so pointing at the same name again (or resting on it in Dictionary Mode) is free. Their cost still counts in the month's total.
- **One new labelled line for everything the model declines:** `NO EXPLANATION: <one short line in the Explanation Language saying why>`, written in place of the Explain lines, like `NO OTHER READING`. It covers a sentence that isn't English and text that is no language at all (a piece of code, garbled OCR). The panel shows that line; nothing is saved. Code gets no special handling beyond this.
- **A text that isn't English:** before calling the model, the extension may use the browser's built-in language detector on the paragraph and skip the call when it is sure. Otherwise the model answers with `NO EXPLANATION`, which costs a few output words.
- **No sentence:** the "sentence" is the block of text the word sits in (the heading, caption, label, list item or table cell), with a little nearby text as context, as usual. The repeat rule from [Notebook model](13-notebook-model.md) works on that text as it does on a sentence.
- **Boxes the reader types in** (text fields and editable areas on a web page): no Lookup; the click is left alone.
- **Long sentences:** above about 40 words, the app cuts the shown part at clause punctuation (comma, semicolon, colon, dash) on both sides of the pointed word. The model gets the whole sentence with the shown part marked, and writes `IN THIS SENTENCE` for the shown part only. If `HIGHLIGHT` names words outside the shown part (a split Expression), the app widens it to include them. If no sentence end is found within about 300 words (text without punctuation), only about 150 words on each side are sent. The Notebook keeps the whole sentence as the Lookup's identity and shows the cut part. The 40-word figure and the cut rule are checked when the prompt is updated.

**Carry forward to the part 1 spec**

- The prompt (`prototypes/meaning-quality-test.prototype/system-prompt-v2.txt`) gains: the KIND labels `name` and `abbreviation`, the language tag for foreign words, the `NO EXPLANATION` line, the name answer, and the rule for a marked part of a long sentence. Under the [Quality bar](12-quality-bar.md), Claude re-runs the Test Set after that change and adds about ten new sentences for these cases; the user sees only wrong meanings. The model stays Sonnet.
- [Explanation contract](11-explanation-contract.md): a comment there lists the new lines.

Glossary: **Lookup** and **Expression** were sharpened (a foreign word inside an English sentence is an Expression; a plain name is not, and its Lookup isn't saved). No ADR: every choice here is easy to change later.
