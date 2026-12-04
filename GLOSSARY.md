# Realtime Dictionary

A personal in-context dictionary: while reading in someone else's app, the reader points at an English word and gets its meaning in that sentence, explained in English or Persian, and every lookup is kept for later review.

## Language

**Lookup**:
One act of pointing at a word while reading, started on purpose, and getting the meaning of its Expression in that sentence. Every Lookup is saved automatically.
_Avoid_: search, query, translation

**Expression**:
The unit that gets explained: a single word, a phrasal verb, an idiom, a collocation or another fixed phrase. It can be larger than the word pointed at ("turned it down" when the reader pointed at "down"), or split by other words.
_Avoid_: term, phrase (for the unit itself)

**Sense**:
The one meaning of an Expression that fits the sentence it was found in.
_Avoid_: definition, meaning (for the chosen meaning)

**Explanation**:
What the reader is told about the Expression's Sense in this sentence, written in the Explanation Language. It holds only the essentials; the Example and Details come only when the reader asks for more.
_Avoid_: translation, definition

**Explanation Language**:
The language the Explanation is written in: English or Persian. The text being read is always English.
_Avoid_: target language, translation language

**Example**:
One further sentence that uses the same Sense, shown only when the reader asks for more.
_Avoid_: usage sample

**Details**:
Notes shown with the Example, each only when it really matters: how the closest Persian equivalent differs, the nuance or tone, a warning about a misreading, or a second possible reading of the sentence.
_Avoid_: extras, notes

**Notebook**:
The collection of all saved Lookups, kept for later review. There is one Notebook across all of the reader's devices.
_Avoid_: history, word list, vocabulary list

**Flag**:
The reader's mark on a saved Lookup saying its Explanation was poor even though the Sense was right (for example, Persian that isn't natural), with an optional short note. It is different from rejecting an answer with "Not this meaning?", which asks for another Sense.
_Avoid_: report, thumbs down

**Test Set**:
The sentences, each with an Explanation the reader has approved, that the Meaning Engine is checked against when something changes. It grows from Flagged and rejected Lookups.
_Avoid_: benchmark, eval, test sentences (for the whole set)
