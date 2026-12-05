# 06: Names, foreign words, text that isn't English, and very long sentences

**What to build:** the Meaning Engine handles the cases where the reader's word is not an ordinary English Expression in an ordinary sentence. A plain name gets a short panel and is not saved. A foreign word inside an English sentence is explained and saved with its language named. Text in another language, or no language at all, gets one line. A very long sentence is read whole but shown and translated only around the Expression. Spec: [Milestone 1](../spec.md), "The Meaning Engine" (prompt additions) and "The extension on the page"; decisions: [Lookups on text that isn't an English word](../../v1/issues/21-not-an-english-word.md).

**Blocked by:** 02 Lookups are saved, and repeats are free; 03 The full panel.

**Status:** ready-for-agent

- [ ] The prompt gains the KIND labels `name` and `abbreviation`, the language tag for foreign words, the short `name` answer, the `NO EXPLANATION` line, and the rule for the marked part of a long sentence. No Test Set sentence is used in its worked examples.
- [ ] A plain name shows a short panel: the pronunciation, the kind "name", one line on what it names (no guessed facts), and its Persian spelling; no sentence in Persian, no «مثال و توضیح بیشتر», no "Saved to Notebook".
- [ ] A name is not saved to the Notebook; pointing at it again before the tray app closes is free; its cost is in the ledger. "Not this meaning?" works on it.
- [ ] A name used with a meaning of its own ("a Trojan horse") and an abbreviation ("NATO") are explained and saved as ordinary Expressions.
- [ ] A foreign word or phrase inside an English sentence is explained and saved, with its language shown in the kind.
- [ ] A sentence that isn't English, garbled text or a piece of code shows one line in the Explanation Language (for example "This text isn't English") and is not saved. When the browser's language detector is sure about the paragraph, no model call is made.
- [ ] Above about 40 words, the panel shows the part of the sentence around the Expression, cut at clause punctuation, with "…" at the cut ends; the model gets the whole sentence and translates only the shown part; the shown part widens when HIGHLIGHT names words outside it.
- [ ] When no sentence end is found within about 300 words, about 150 words on each side are sent.
- [ ] The Notebook keeps the whole sentence as the Lookup's identity and the shown part for display.
- [ ] About ten new test sentences for these cases are added beside the Test Set for the quality check.
- [ ] After this ticket, Claude suggests a Test Set check to the user, with a one-line reason and its cost; it runs only if the user says yes, and the user sees only answers with a different meaning.
