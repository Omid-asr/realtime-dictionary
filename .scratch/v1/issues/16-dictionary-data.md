# English–Persian dictionary data: sources and licences

Type: research
Status: resolved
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

## Answer

Full findings: [research/dictionary-data.md](../research/dictionary-data.md).

- **No good Persian dictionary data is both licensable and proven.**
  - Hezareh, Aryanpour and Haim exist only as books or the publishers' own software: all rights reserved, no API, no public licence.
  - The one licensable Persian source found is **Lexicala's "Password"** learner's dictionary (K Dictionaries), which has a short Farsi translation per sense. Whether its API really returns Farsi, and how good that Farsi is, is unconfirmed.
- **Wiktionary (via kaikki.org)** is the best open English source for idioms, phrasal verbs and senses. Its Persian is thin and can be the wrong sense: for "pathetic" it gives only the "pity" sense, the false friend that test sentence 18 warns about.
- **The big English publishers don't fit.** Oxford forbids any AI use. Merriam-Webster and Collins are non-commercial only or forbid storing entries. Cambridge licenses only on request. Longman has no public API. None has Persian.
- **Do entries help?** Mostly for weak models, rare words and low-resource languages. For top models the gain is small and mixed, and wrong or irrelevant entries actively mislead them. So expect little gain in English and some risk on literal-trap sentences; the real hope is better Persian, which is where the sources are weakest.
- **Finding the right entries** for a word in its sentence uses standard tools: base forms, split phrasal verbs, and multi-word entries with gaps. Not worth building for the test.

**Sources for the "AI + dictionary entries" setup in the Meaning quality test:**

1. **Wiktionary English entries** from kaikki.org: free download, no account.
2. **Lexicala Password** through RapidAPI's free Basic tier; check first that it returns Farsi.
3. *Optional:* **Hezareh entries the user types in** from their own copy, only for the hardest Persian sentences.

**How to run the test:** an A/B run, the same model with and without entries. A script prepares the entries an automatic matcher would return, not only the right sense, and they go in a separate block labelled as candidates that may not fit. The extra cost is about 100–800 tokens per Lookup, at most about $3 a month on Opus.

**Personal use only (flagged):**

- **Hezareh:** typed-in entries must never ship.
- **Lexicala:** a paid app needs K Dictionaries' written consent and a negotiated price. Its terms forbid storing entries, which clashes with caching repeated lookups.
- **Wiktionary:** CC BY-SA allows a paid app if Wiktionary is credited and the dictionary data is shared under the same licence. Whether that also covers the model's Explanations is an open legal question.
