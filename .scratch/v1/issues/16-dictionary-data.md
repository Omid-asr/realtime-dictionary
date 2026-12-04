# English–Persian dictionary data: sources and licences

Type: research
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

The user asked why the Meaning Engine doesn't use real dictionary entries, since they could make the Explanations better. The Meaning Engine options research found the model can detect Expressions without dictionary data, but nobody has checked what good dictionary data exists. Which dictionaries could we give the model, next to the sentence, as reference for a Lookup?

Look at:

- **English–Persian dictionaries:** Aryanpour, Hezareh (Farhang Moaser), Haim, and any others with good Persian. Also free or open sources (Wiktionary, open datasets on GitHub or Hugging Face) and how good their Persian is.
- **English–English dictionaries** strong on idioms, phrasal verbs and senses (WordNet, Wiktionary, Oxford, Cambridge, Merriam-Webster, Collins, Longman), and whether they offer an API or a download.

For each source, find:

- how well it covers idioms and phrasal verbs, and whether it splits a word into separate senses;
- whether we can get the data (a download, an API, or only a website or app);
- its **licence**: is it allowed in a personal app, and is it allowed in an app that is sold later? (See "Personal first, sale later" in the map Notes.) What does it cost?

Also find:

- how a Lookup would find the right entries for a word in its sentence (base forms like "ran" to "run"; phrasal verbs split by other words, like "turned it down");
- any evidence that giving entries to a model makes its meanings in context better or worse.

Deliver a short list of the 1 to 3 best sources for the "AI + dictionary entries" setup in the Meaning quality test, with how to get each one.
