# Realtime Dictionary

A personal in-context dictionary: while reading in someone else's app, the reader points at an English word and gets its meaning in that sentence, explained in English or Persian, and every lookup is kept for later review.

## Language

**Lookup**:
One act of pointing at a word while reading, started on purpose, and getting the meaning of its Expression in that sentence. Every Lookup that gets an Explanation is saved automatically; a Lookup on a plain name gets only a short note saying what it names, and is not saved. Looking up the same Expression in the same sentence again is a repeat of that Lookup, not a new one.
_Avoid_: search, query, translation

**Dictionary Mode**:
A switch the reader turns on when they want Lookups without clicking. While it is on, resting the pointer on a word for a moment starts a Lookup. It is off unless the reader turns it on, so pointing alone never starts a Lookup otherwise. Pressing Ctrl twice quickly turns it on or off, on a page or while a Windows reading app is in front, with a short notice by the pointer.
_Avoid_: hover mode, scan mode, auto mode

**Site turned off**:
A website on which the reader turned the dictionary off, from the panel or in the main window. On its pages nothing starts a Lookup and nothing is saved. A site is named by its host without "www." ("example.com"), and covers every host under it ("news.example.com"). The list belongs to the reader, like the Notebook, not to one PC.
_Avoid_: blocked site, blacklist, excluded domain

**Reading app**:
A program the reader reads English text in, where the dictionary works: Chrome and Edge, and on Windows the PDF readers, the ebook readers, the Kindle app and Word. Every other program is left alone: nothing in it starts a Lookup. Five Windows reading apps were tried and approved by hand (Acrobat, Foxit, the Kindle app, Thorium and Word); other well-known PDF and ebook readers count as reading apps without that check. The ones that come with the app make its **ready list**: the **tried** ones, then the **not tried** ones. The reader can turn a Windows reading app off, from the panel or in the main window, and can add another program they read in, from those with a window open. Unlike the sites turned off, these switches and added programs are settings of one PC: programs differ from one device to another. A Windows reading app is known by its program file ("FoxitPDFReader.exe").
_Avoid_: reader (that is the person), supported program, any program

**Expression**:
The unit that gets explained: a single word, a phrasal verb, an idiom, a collocation or another fixed phrase. It can be larger than the word pointed at ("turned it down" when the reader pointed at "down"), or split by other words. A foreign word or phrase inside an English sentence ("déjà vu") is an Expression too. A plain name (a person, a place, a company) is not, unless it is used with a meaning of its own ("a Trojan horse").
_Avoid_: term, phrase (for the unit itself)

**Sense**:
The one meaning of an Expression that fits the sentence it was found in.
_Avoid_: definition, meaning (for the chosen meaning)

**Explanation**:
What the reader is told about the Expression's Sense in this sentence, written in the Explanation Language. It holds only the essentials; the Example and Details come only when the reader asks for more.
_Avoid_: translation, definition

**Explanation Language**:
The language the Explanation is written in: English or Persian. The text being read is English; a Lookup on text that isn't English, or is no language at all, gets one line in the Explanation Language saying so, and is not saved. The same one setting is the language of the app itself: the panel's own words, the windows, the tray menu and the notifications.
_Avoid_: target language, translation language

**Translation**:
A stretch of text the reader selected (part of a sentence, a sentence, a paragraph or more), rendered whole in Persian. Where the selected text can't be copied (a locked or scanned PDF, a picture, a Kindle book whose copy limit is used up), the app says so and the reader draws a box around the text instead, which the app reads off the screen. It is a second thing the app does beside the Lookup: it explains no Expression, picks no Sense, and is not saved in the Notebook. An Explanation never holds the reader's sentence in Persian: putting a sentence into Persian is always a Translation.
_Avoid_: Lookup, Explanation (for a translated selection)

**Example**:
One further sentence that uses the same Sense, shown only when the reader asks for more.
_Avoid_: usage sample

**More**:
What the link under the meaning brings when the reader asks for it: one Example, with its Persian version when the Explanation Language is Persian, and Details. It belongs to the answer it was opened under and is saved with the Lookup.
_Avoid_: examples (plural), extra

**Another meaning**:
What "Not this meaning?" asks for: the next most likely Sense of the pointed word in its sentence, which may belong to a larger or a smaller Expression. The answer it takes the place of is kept with the Lookup, marked rejected. When the sentence allows no other Sense, the reader is told so in one line and the answer stays.
_Avoid_: retry, regenerate, second opinion

**Details**:
Notes shown with the Example, each only when it really matters: how the closest Persian equivalent differs, the nuance or tone, a warning about a misreading, or a second possible reading of the sentence.
_Avoid_: extras, notes

**Reading Source**:
What a Lookup was read in: one web page (one article), or one book or document (a PDF, an EPUB, a Kindle book), however many chapters it has. A web page's Reading Source also names its website, so all the pages read on one site can be seen together. When the Reading app gives no title (as Kindle and ReadEra on the phone don't, nor, often, a reading app that wasn't tried by hand), the Lookup goes to **General**, one shared Reading Source for every untitled Lookup, with the app's name kept beside it; the reader may later move such Lookups to a named book.
_Avoid_: document, site (for the source itself), book (when it may be a web page), Active Source (dropped: the reader never picks a source while reading)

**Notebook**:
The archive of all saved Lookups: the Expressions the reader had trouble with, kept for review so they can be learned. It is not a way back into the texts read. There is one Notebook across all of the reader's devices.
_Avoid_: history, word list, vocabulary list

**Known**:
The reader's mark on an Expression saying it has been learned. A Known Expression leaves the Notebook's main list but stays saved and can be shown again with a filter. Looking it up again clears the mark.
_Avoid_: learned, mastered, status

**Flag**:
The reader's mark on a saved Lookup saying its Explanation was poor even though the Sense was right (for example, Persian that isn't natural), with an optional short note. It is different from rejecting an answer with "Not this meaning?", which asks for another Sense.
_Avoid_: report, thumbs down

**Trial**:
The one Explanation the app asks of another company's model before adding it: of "off" in "The match was called off because of the heavy rain.". The model is added only when its answer has every line an Explanation needs. A Trial is not a Lookup: the reader pointed at nothing, and nothing goes in the Notebook; its cost counts like any other.
_Avoid_: trial Lookup, test (for the Trial itself)

**Test Set**:
The sentences, each with an Explanation the reader has approved, that the Meaning Engine is checked against when something changes. It grows from Flagged and rejected Lookups.
_Avoid_: benchmark, eval, test sentences (for the whole set)
