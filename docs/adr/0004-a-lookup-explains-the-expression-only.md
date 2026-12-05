# A Lookup explains the Expression only; it never repeats or translates the reader's sentence

The minimal Explanation ([0001](0001-minimal-explanation.md)) kept two parts about the sentence in the first view: the reader's sentence repeated in the panel with the Expression lit up, and that sentence in natural Persian. On real pages the sentence was often most of a paragraph (68 words in one Lookup), so the panel opened with a long block of English the reader already had in front of them, followed by its Persian version. The user tried it on 2026-12-05 and took both out: this was never what they wanted from a Lookup. A Lookup lights the Expression up in the page and gives its meaning in this sentence; an Example comes with a click. Putting a sentence or a paragraph into Persian is a Translation, and the reader asks for it by selecting the text ([ticket 19](../../.scratch/m1-web/issues/19-translate-selected-text.md)).

The first view is now: the pronunciation, the Expression and its kind, the meaning, and one to three Persian equivalents. The model is no longer asked for the sentence in Persian: the instructions are version 3, which is version 2 without the `IN THIS SENTENCE` line.

## Consequences

- Each answer is shorter, so it ends sooner and costs less. For a long sentence the Persian version was most of what the model wrote.
- Version 3 of the instructions was not run on the Test Set. The lines the reader sees are written before the line that was taken out, and only that line, its rule and its copies in the worked examples were removed; still, the 42/54 baseline belongs to version 2.
- The highlight in the page is the only place that shows which words form the Expression. When the highlight can't be drawn, the Expression line of the panel still names them.
- Lookups saved before this keep their `IN THIS SENTENCE` line in the Notebook. The panel ignores it.
- Nothing downstream may count on a Persian version of the sentence: the Anki card, the English panel, and the handling of very long sentences were changed to match.
