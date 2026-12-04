# English–Persian dictionary data: sources, licences, and whether entries help

Research for ticket `.scratch/v1/issues/16-dictionary-data.md`. Researched on 2026-12-04. Every claim has a source; the numbered sources are listed at the end.

- **(unconfirmed)** means I could not check it against a primary source.
- **(estimate)** means it is my own judgement or calculation.
- **(my check)** means I tested it myself on 2026-12-04, for example by downloading entries.
- Nothing here is legal advice. Before selling the app, a lawyer should read the licences that matter.

## 1. Summary

**Is there good dictionary data?**

- **For Persian, nothing is both good and ready to license.** The best-regarded English–Persian dictionaries are Hezareh (Farhang Moaser), Aryanpour (Jahan Rayaneh) and Haim (Farhang Moaser). They exist only as printed books or the publishers' own software. They are "all rights reserved", with no API and no public data licence [9][10][11].
- **The one licensable Persian source found is Lexicala's "Password" dictionary** (K Dictionaries). It is an English learner's dictionary split into senses, with a short Farsi translation for each sense [6].
  - It has an API (a way for a program to ask for entries) with a free tier that is big enough for the test.
  - A paid dictionary app needs K Dictionaries' written permission and a negotiated price.
  - How good its Farsi is, and whether it covers our test items, is **unconfirmed**.
- **For English, Wiktionary (via kaikki.org) is still the best open source** for idioms, phrasal verbs and slang. It is free, and its licence (CC BY-SA) allows a paid app if we credit Wiktionary and share the dictionary data under the same licence [17].
  - Its Persian is thin, and sometimes it is the wrong sense for the sentence. For "pathetic", its only Persian is the "pity" sense, which is the false friend that test sentence 18 warns about **(my check)**.
- **The big English publishers don't fit:**
  - Oxford's terms forbid using its data with any AI tool [3].
  - Merriam-Webster and Collins are free only for non-commercial use [1][2].
  - Cambridge licenses data only on request [4].
  - No public Longman API was found.
  - None of them has Persian.

**Can a Lookup find the right entries?**

Yes, with standard tools:

- reduce words to their base forms ("ran" to "run");
- detect the particle of a phrasal verb even when other words split it ("turned it down");
- search the dictionary's multi-word entries, allowing gaps.

This takes real building, and it only finds Expressions that are in the dictionary. **For the test, don't build it.** Instead, prepare by script the entries a matcher would return (section 3).

**Do entries make a model's meanings better?**

- **Entries help most when the model lacks the knowledge:** small models, rare words, low-resource languages [21][22][23].
- **For frontier models, the gain is small and mixed.** With idiom meanings in the prompt, GPT-4's idiom translations were judged slightly better, while an automatic translation score went slightly down [23]. Current top models already explain a word's meaning in context correctly 96–98% of the time [25].
- **Wrong or irrelevant entries actively mislead models.** Reasoning models even talk themselves into the wrong entry [28][29].
- **What this means here (estimate):** for English, expect little gain. The real hope is natural Persian equivalents, and that is exactly where the sources are weakest.

**Recommended sources for the "AI + dictionary entries" test** (section 5):

1. Wiktionary English entries via kaikki.org.
2. Lexicala "Password" Farsi translations.
3. Optional: Hezareh entries typed in by hand from the user's own copy, only for the hardest Persian sentences. **This is personal use only and must not ship.**

## 2. Sources at a glance

How to read the licence columns:

- **Personal** means the v1 app used only by the user.
- **Paid app** means the later sale (see "Personal first, sale later" in the map).

| Source | Idioms and phrasal verbs; split into senses? | Persian | How to get the data | Licence: personal use | Licence: paid app | Cost |
|---|---|---|---|---|---|---|
| **Hezareh** (Farhang Moaser; Haghshenas and Entekhabi) | 85,000+ entries and sub-entries in the 2-volume edition (secondary source [9b]). Coverage of idioms and phrasal verbs is reputed good, but I could not check it **(unconfirmed)**. | The best-regarded modern English–Persian dictionary (reputation only; not checked by me). | Printed book only. The publisher's site sells the one-volume edition and mentions no digital version, API or licensing [9]. No official app found **(unconfirmed)**. | Reading your own copy: fine. Typing entries into a test: private use only **(flagged: personal only)**. | Needs a licence from Farhang Moaser. None is offered publicly. | One-volume book: 3,400,000 toman [9]. Licence: unknown. |
| **Haim** (Farhang Moaser edition) | "About 60,000" words and phrases [10]. | Good but older wording **(estimate)**. | Print. The Internet Archive scan is lending-only [10]. | Same as Hezareh. | Needs a publisher licence. The book says "© Farhang Moaser Publishers 1995 … All rights reserved" [10]. | Book price. |
| **Aryanpour** ("Pishro Aryanpour", Jahan Rayaneh) | Large multi-volume dictionary. The software is listed as "500,000 words" by a retailer [11]. | Widely used (reputation). | Print, Windows and mobile software [11]. The free site aryanpour.com has no API, and its terms page returns "not found". Its link to the publisher is unclear [11]. | Reading only. | Needs a publisher licence. The publisher's site could not be reached from here **(unconfirmed)**. | Software price unknown. |
| **Iranian dictionary sites and apps** (Abadis, Fastdic, Vajehyab) | They mix many dictionaries. | Varies. | Websites and apps only. No public data API found [12]. | Reading only. | No licence path found. | n/a |
| **Lexicala API: "Password" English Multilingual** (K Dictionaries) | Learner's dictionary with multi-word expressions and senses [6]. Its English core is based on the *Chambers Concise Usage Dictionary* [6c]. The Turkish edition on Cambridge's site **(my check)** has: put up with, jump the gun, let the cat out of the bag, turn down, look over, put off (4 senses), cut corners, fall through, make out, pick up. It lacks come around, bite the bullet, catch-22 and piece of cake. The Farsi edition is assumed to share the English core **(unconfirmed)**. | A short Farsi equivalent for each sense, made by human translators [6]. Quality and coverage not checked **(unconfirmed)**. | API through RapidAPI (`source=password`), with search by inflected form (`morph=true`) [6b]. | Allowed "for the purpose of the development of services in the area of language" [6a]. Storing entries beyond display is not allowed [6a]. | **Needs written consent:** the terms forbid use where "the service or product is designed for presenting a dictionary entry to the user" without permission [6a]. Price by agreement. | RapidAPI: Basic free (200 requests a month; the docs say 50 a day), Ultra $20 a month (2,500), Mega $150 a month (120,000) [6d]. |
| **Microsoft Azure Translator, "Dictionary lookup"** | Single words and "a few idiomatic phrases". No definitions and no sentence context [8]. | English to Persian is supported [8b]. The translations come from machine-translation training data with a confidence score, not from a lexicographer [8]. | API. | Allowed. | Allowed under Azure terms (my reading; **unconfirmed**). | 2 million characters a month free [8c]. |
| **Persian Wordnet** (in Open Multilingual Wordnet) | Persian words for 17,759 English WordNet senses (30,461 entries; 4,313 for verbs) **(my check)**. Built automatically in 2010. Few idioms **(unconfirmed)**. | Automatic, so noisy **(estimate)**. | Download [15]. | Allowed. | Allowed. The licence says "It's free and you can use it everywhere you want" [15]. | Free. |
| **Persian Wiktionary** (fa.wiktionary.org) | 114,942 articles. Of 13 test Expressions I checked, only "turn down" and "sick" exist. "sick" has only "مریض شدن" (to fall ill), and the "turn down" text looks copied from Cambridge's layout **(my check)**. | Sparse. | Download or API [14]. | Allowed. | CC BY-SA. | Free. |
| **GitHub word lists** (for example VahidN/EnglishToPersianDictionaries) | 69 flat word-to-meaning lists with no senses. The "idioms" lists mix in slang **(my check)** [13]. | Mixed. | Download. | Risky: the sources are not stated. | **Not safe:** the repo's Apache licence can't cover third-party dictionary content. | Free. |
| **Wiktionary, English** (via kaikki.org) | Best open coverage: 10,801 idiom pages and 5,178 phrasal verb pages. Senses are split and slang is labelled. The right Sense was present for almost all 32 test items (earlier research [33]). | Few Persian translations, sometimes for the wrong sense or misspelled (section 4). | Per-word files or a full download; free, no account. Updated weekly [17]. | Allowed. | **Allowed:** CC BY-SA 4.0. Credit Wiktionary, and share the dictionary data itself under the same licence. The app's own code doesn't have to be shared [17]. | Free. |
| **Open English WordNet 2025** | 128,009 lemmas, 52,913 of them multi-word. Misses several test idioms and all slang senses [33]. | None (but it links to the Persian Wordnet above). | Download [17]. | Allowed. | Allowed: CC BY 4.0, credit only [17]. | Free. |
| **Merriam-Webster API** (Learner's, Collegiate) | Phrasal verbs and expressions appear as "defined run-ons" with their own senses. Inflected forms are searchable [1c]. | None. | API key [1]. | Free only if "non-commercial", under 1,000 queries a day, and two dictionaries at most [1]. The terms also forbid "automated or recorded queries" without written approval, and "comparison with or benchmarking against" other products [1]. | Must negotiate [1]. | Free, or by negotiation. |
| **Collins API** (COBUILD and others) | Phrases and examples [2]. | None. | Apply by form [2]. | Free for "personal, non-commercial use". You may not "download, store or cache" its content [2a]. | Commercial licence with published fees. Also: no use "in any product or service that competes with" Collins [2a]. | Free up to 5,000 calls a month. Then £50 to £375 a month (English only), or £75 to £400 a month (with bilingual) [2]. |
| **Oxford Dictionaries API** | Definitions, senses, examples [3]. | None found. | API [3]. | **Not usable.** Both the commercial and non-commercial terms forbid using the content "in combination with any artificial intelligence ("AI") tool (including to prompt, train, fine-tune, ground, develop or operate any AI tool)" [3a]. | Not usable, same clause. | Enterprise licences from £5,000 a year per language [3]. |
| **Cambridge** | Strong learner's dictionary. | None (it has semi-bilingual Arabic, Urdu, Turkish and others, but not Persian) [4]. | Its "Developer Hub" address now redirects to the main dictionary site **(my check)**. Data licensing "by enquiry" [4]. | By agreement. | By agreement. | Unknown. |
| **Longman** (Pearson) | Strong learner's dictionary. | None. | No public API found **(unconfirmed)**. | n/a | n/a | n/a |
| **Wordnik API** | Combines the American Heritage Dictionary, Century, GCIDE, Wiktionary and WordNet [5]. | None. | API for "pre-approved Wordnik licensees". No caching or storing [5]. | Allowed. | Restricted: "commercial uses" are barred [5]. | Free tier. |

**What the table shows (estimate):**

- For a paid app, the only licence-clean sources are the open ones (Wiktionary, Open English WordNet, Persian Wordnet) plus two commercial routes: Lexicala and Collins.
- Of those, only Lexicala has real Persian.
- The well-loved Persian dictionaries would each need a direct deal with an Iran-based publisher (see Risks).

## 3. Finding the right entries for a word in its sentence

### The steps

1. **Base forms.** Reduce every word in the sentence to its dictionary form ("ran" to "run", "picked" to "pick", "chickens" to "chicken"). Two ways to do this:
   - **spaCy**, a free English language library (MIT licence). Its standard English model includes a lemmatizer, which does exactly this [18].
   - **The dictionary itself.** Wiktionary lists inflected forms as entries; for example "ran" is "simple past of run" **(my check)**. Merriam-Webster's "stems" [1c] and Lexicala's `morph=true` [6b] do the same on their side.
2. **Phrasal verbs split by other words.** spaCy's grammar analysis tags a verb's particle (label `prt`) even when an object sits between them [18]. So "turned **it** down" gives "turn" + "down", and the app looks up "turn down".
   - A simpler backup: look for the verb and a particle within a few words of each other.
   - "look **these figures** over" (sentence 7) needs a gap of 2 words.
3. **Idioms and fixed phrases.** Wiktionary writes these in a standard form with placeholders: "count one's chickens before they hatch", "take with a grain of salt", "meet one's Waterloo" [33]. The matcher:
   - lists every multi-word entry that contains the base form of the tapped word;
   - keeps an entry only if all its other main words also appear in the sentence, in order, with gaps allowed;
   - treats "one's / someone / something" as "any word".

   The small open-source tool *idiomatch* works this way, including tense changes and "one's" slots [19]. But it is archived, has no stated licence, and has only 2,758 idioms, so it is prior art to learn from, not something to ship.
4. **Send all candidates, let the model choose.** The matcher finds candidates; the model decides which one, if any, fits the sentence. This is the "dictionary finds, model filters" design from the earlier research [33].

### How this plays out on the test sentences (estimate)

| Case | Example | What the matcher returns | Risk |
|---|---|---|---|
| Simple phrasal verb | 1 "came around", 5 "fell through" | The phrase entry plus all senses of the single word | Low |
| Split phrasal verb | 6 "turned it down", 7 "look these figures over", 8 "put you off" | Found through the particle tag or a gap search | The parser can miss long gaps |
| Three-word verb | 4 "puts up with" | Both "put up with" and "put up" | The model must prefer the longer one |
| Same phrase, different meaning | 2 vs 30 "picked up" | All 26 Wiktionary senses of "pick up" **(my check)** | The model must choose; a long list adds noise |
| Literal trap | 29 "The cat jumped out of the bag" | Nothing, if every main word must match ("let" is missing). A looser matcher would offer the idiom. | Too loose a matcher invents idioms |
| Variant wording | 25 "Don't count your chickens…", 28 "a pinch of salt" | Needs "your" to match "one's", and the British "pinch" to match the American "grain" | Variants can be missed |
| Hyphenated | 24 "catch-22" | spaCy may split it into "catch", "-", "22" | Rejoin hyphenated words before lookup |
| Sense of a single word | 14 "thin", 18 "pathetic", 26 "sick", 27 "bail" | All senses of the word; "bail" alone has 25 senses **(my check)** | Persian, where present, may fit the wrong sense |

### What the evidence says about matching

The CoAM benchmark (ACL 2025) found a dictionary-matching system caught 91.3% of the expressions that were in its dictionary, and none of the ones that were not [20]. A matcher is only as good as its dictionary's list.

### Two other designs

Both are slower, so not recommended **(estimate)**:

- **Model first, then dictionary.** The model names the Expression, the app looks it up, then the model writes the Explanation. That is two calls in a row.
- **A "look up" tool the model can call.** Also an extra round trip.

Both add a full model round trip before the first words, which works against the popup's speed goal.

### Size and cost

The definition text alone measured 30 to 360 tokens per tapped word for 11 test items **(my check)**: "put up with" about 30, "pick up" about 300, "bail" about 360. With labels, multi-word candidates and Persian, expect about **100 to 800 tokens per Lookup (estimate)**.

At 900 Lookups a month, 800 extra input tokens costs about:

- **$2.90 a month on Opus 5.5**;
- **$1.40 on Sonnet 5.5**;
- **$0.08 on Haiku 5.5**

(prices from the earlier research [33]).

Put the entries in the per-Lookup message, not in the cached system prompt, so the cache keeps working [33].

### For the quality test: simulate the matcher, don't build it

Claude can prepare the entries for each of the 32 sentences by script, the way the app would:

- all senses of the tapped word's base form;
- every multi-word entry that contains it and whose other words are all in the sentence.

**Don't hand-pick only the right sense.** That would show a benefit the real app could never deliver **(estimate)**.

## 4. Do dictionary entries make a model's meanings better or worse?

### Evidence that they help

- **Rare words and low-resource languages:**
  - Adding bilingual-dictionary hints for some words improved LLM translation in low-resource and out-of-domain settings (DiPMT, 2023) [21].
  - Chains of dictionary entries raised ChatGPT's translation score up to 13 times (chrF++ 3.08 to 42.63, English to Serbian Cyrillic) (Chain-of-Dictionary, 2023–24) [22].

  In both, the gain came where the model didn't know the words.
- **Idiom meanings (IdiomKB, AAAI 2024)** [23]:
  - Giving idiom meanings "consistently" helped small 7B models.
  - For GPT-4, the judged idiom quality (scale 1–3) rose only a little: 2.73 to 2.86 (Chinese to English), 2.73 to 2.83 (English to Chinese), 2.63 to 2.69 (Japanese to English).
  - At the same time its automatic COMET score fell: 82.43 to 81.38, 79.74 to 77.89, 77.55 to 76.02.
  - The judge was GPT-4 itself, which the authors warn may favour GPT outputs.
- **Idiom meanings again (MIDAS, 2025)** [24]:
  - Giving the intended meaning improved 32B models at writing idiom sentences and translating them (Korean, Turkish), with a smaller gain for translation.
  - Adding an example sentence improved choosing an idiom's meaning a lot (Korean: 52.78% to 82.81% for one model).

### Evidence that frontier models already know

- **Word senses (EMNLP 2025)** [25]:
  - Choosing a word's sense from a list of WordNet definitions, GPT-4o scored 82.3–83.2 F1 against 83.0 for the best specialised system, with no significant difference.
  - Explaining the meaning in context in their own words, top models were judged good **96–98%** of the time.
  - The authors blame many borderline errors on overly fine-grained dictionary sense lists.
  - Shuffling the order of the listed senses lowered scores (76.5 to 74.7 on average). The way entries are presented affects the answer.
- **Learners (International Journal of Lexicography, 2024)** [26]: learners solved vocabulary questions in a reading task just as well with GPT-generated definitions as with a learner's dictionary's definitions (Macmillan). There was no significant difference.
- **Persian idioms (2024–25)** [27]: Claude 3.5 Sonnet "delivers outstanding results in both translation directions" for Persian↔English idioms. Only weaker models gained from adding Google Translate.

### Evidence that they can make things worse

- **Wrong retrieved meanings mislead (AAAI 2026)** [28]. When the retrieved idiom context was noisy:
  - translations degraded, most for low-resource language pairs, often into nonsense;
  - reasoning models were "more easily misled" and "rationalize incorrect context";
  - confidence rose as accuracy fell;
  - fixes that made models resist bad context also hurt them on good context.
- **Irrelevant context distracts models (ICML 2023)** [29]. Adding irrelevant information sharply cut accuracy. Telling the model to ignore irrelevant information was one of the mitigations.
- **Literal traps are already the weak spot:**
  - LLMs "frequently fail to resolve idiomaticity when it depends on contextual understanding" (ACL 2025) [30].
  - Literal readings are "substantially harder" than figurative ones (2026) [31].
  - A dictionary candidate for the idiom on a literal sentence adds pressure toward the wrong reading **(estimate)**.
- **Spot checks on our own test items (my check):**
  - "pathetic" (sentence 18): Wiktionary's only Persian is «رقتانگیز». That is the "pity" sense, the exact false friend the sentence warns against, and it is spelled without its half-space (should be «رقت‌انگیز»).
  - "put off" (sentence 8): Persian exists only for the "delay" sense («به تعویق انداختن»), the wrong sense here.
  - No Persian at all for: turn down, come around, make out, put up with, jump the gun, pick up, sick.

### What this means for the app (estimate)

- **English senses:** expect little or no gain on Opus and Sonnet, perhaps some on Haiku, and a risk on literal traps.
- **Persian:** a real gain is possible only if the entries carry natural equivalents chosen by a lexicographer, matched to the right sense. Wiktionary's Persian could make things worse.
- **If entries are used**, the prompt should:
  - wrap them in their own tag, for example `<dictionary_candidates>` (Claude's docs recommend XML tags for mixed content [32]);
  - call them "candidates found automatically, which may not fit";
  - say the sentence decides, and that a literal reading wins when the context is literal;
  - not ask the model to copy Persian from them.

## 5. Recommended sources for the "AI + dictionary entries" test

**Run it as an A/B test.** Use the same model, prompt and settings as one of the earlier candidates (for example Sonnet 5.5 at `low` effort), once without entries and once with them. Only the entries block differs [33].

### 1. Wiktionary English entries, via kaikki.org (main source)

- **Why:** the best open coverage of idioms, phrasal verbs, slang and sarcastic senses, split into senses with labels. Its licence allows the paid app.
- **How to get it:** Claude downloads the per-word files, no account needed:
  - the address pattern is `https://kaikki.org/dictionary/English/meaning/<first letter>/<first two letters>/<word>.jsonl`;
  - this worked today for 11 test items **(my check)**;
  - for the real app later, use the weekly full download [17].
- **Licence:** CC BY-SA 4.0 [17]. Credit Wiktionary in the app. If the app ever ships or shares the processed dictionary data, share that data under CC BY-SA.
- **What to send:** all senses of the tapped word, plus matching multi-word entries (section 3). Include Wiktionary's Persian translations only with a warning label (section 4).

### 2. Lexicala "Password" Farsi translations (the Persian source)

- **Why:** the only licensable source found with a human-made Farsi equivalent for each sense.
- **How to get it:**
  1. The user signs up for Lexicala on RapidAPI and chooses the free Basic plan [6d]. The page shows "Request Access" for Basic, and RapidAPI may ask for a card **(unconfirmed)**.
  2. The key goes into `.env`.
  3. Claude asks for each test word with `source=password` and `morph=true`, and keeps the Farsi translation for each sense.

  About 50 to 100 calls cover the 32 sentences **(estimate)**, within the free tier.
- **First check:** confirm the API really returns Farsi for these entries, and how many test items it covers **(unconfirmed)**.
- **Licence:**
  - Use for a test counts as "development of services in the area of language" [6a].
  - **Before any paid app:** email api@lexicala.com for written consent (their terms require it for dictionary products) and a price. Their terms also forbid storing entries beyond display, which clashes with the app's result cache [6a].

### 3. Optional ceiling test: Hezareh, typed in by hand (flagged: personal only)

- **Why:** this tells us whether *top-quality* Persian entries help.
  - If they don't help, no Persian dictionary is worth chasing.
  - If they help a lot, it's worth asking Farhang Moaser for a licence.
- **How to get it:** the user types in the Hezareh entries from their own copy for the hardest Persian sentences only (for example 8, 9, 10, 13, 17, 18, 25, 27). Type the whole entry, not only the right sense, so the test stays fair.
- **Licence:** the book is "all rights reserved", with no licence offered [9][10]. This is private use for a measurement only. **It must never ship, and the typed entries must not leave the user's machine.**

**Not recommended for the test:**

- Merriam-Webster: its terms forbid automated queries and benchmarking against other products [1].
- Oxford: its terms forbid any AI use [3a].
- Collins: no Persian, and no storing allowed [2a].
- GitHub word lists: unknown sources [13].

**Fallback:** if CC BY-SA's share-alike rule ever becomes a problem, Open English WordNet (CC BY, credit only) can replace Wiktionary for English senses. It covers fewer idioms and no slang [33].

## 6. Open risks

1. **No licensable, high-quality Persian source is confirmed.**
   - Lexicala's Farsi is untested.
   - Hezareh, Aryanpour and Haim have no public licence route.
   - Dealing with Iran-based publishers may bring payment and sanctions complications for a paid app **(unconfirmed; needs legal advice)**.
   - Iranian works have no copyright treaty relations with the US [16]. That does not make copying them safe or fair elsewhere, or on app stores, which act on publisher complaints **(estimate)**.
2. **Entries can mislead the model:** literal traps, the wrong sense, the wrong Persian (section 4). A hints-on run may score worse than hints-off on sentences 8, 18, 29 and 30 **(estimate)**.
3. **The terms clash with how the app works:**
   - Collins, Lexicala, Oxford and Wordnik forbid storing or caching content, but the app keeps a result cache and a Notebook [2a][3a][5][6a].
   - Oxford bans AI use outright [3a].
   - Publishers change terms: Collins's were updated in February 2025 [2a], and Oxford has added an AI clause [3a].
4. **Share-alike is unclear for AI output.** If the model's Explanation draws on Wiktionary entries, is the Explanation "adapted material" under CC BY-SA? This is unclear **(unconfirmed; legal question)**.
5. **The matcher can miss Expressions:** long gaps, wording variants (pinch/grain, your/one's), hyphens, slang not yet in the dictionary. Building it also takes work: spaCy, an index, a local copy of the data.
6. **Cost and speed:** about +100 to 800 input tokens per Lookup, up to about $3 a month on Opus **(estimate)**. Speed impact should be small, but measure it.
7. **The test can mislead:**
   - 32 sentences is a small sample.
   - Hand-picked "right" entries would overstate the benefit.
   - Persian quality depends on the user's own review.
8. **Persian Wiktionary content may be copied** from commercial dictionaries. The "turn down" entry follows Cambridge's layout **(my check)**. Avoid it.

## 7. Sources

Dictionary publishers and APIs (all fetched 2026-12-04):

1. Merriam-Webster Dictionary API: home https://dictionaryapi.com/; [1] terms of service https://dictionaryapi.com/info/terms-of-service; [1b] list of APIs https://dictionaryapi.com/products/index; [1c] JSON documentation ("dros", "stems") https://dictionaryapi.com/products/json
2. Collins API, pricing: https://www.collinsdictionary.com/us/collins-api. [2a] Terms and conditions (last updated 13 February 2025): https://blog.collinsdictionary.com/terms-conditions-collins-api/
3. Oxford Dictionaries API: https://developer.oxforddictionaries.com/. [3a] Terms (commercial and non-commercial; AI clause): https://developer.oxforddictionaries.com/api-terms-and-conditions
4. Cambridge Dictionary: develop page https://dictionary.cambridge.org/us/develop.html; licensing https://dictionary.cambridge.org/us/license.html; the old Developer Hub http://dictionary-api.cambridge.org/ now redirects to https://dictionary.cambridge.org/
5. Wordnik API terms: https://developer.wordnik.com/terms
6. Lexicala / K Dictionaries:
   - [6a] Terms of use (grant, clause 8, no storing), on https://api.lexicala.com/
   - [6b] API documentation (sources `global`, `password`, `multigloss`, `random`; `morph`): https://api.lexicala.com/documentation/
   - [6] Dictionaries page (Password language chart lists Farsi; sample with Farsi): https://lexicala.com/dictionaries/
   - [6c] Kernerman English Multilingual Dictionary sheet (English core from Chambers; Farsi added in version 2.0): https://lexicala.com/wp-content/uploads/15_Kernerman_English_Multilingual_Dictionary.pdf
   - [6d] RapidAPI plans: https://rapidapi.com/kdictionaries/api/lexicala1/pricing
7. Cambridge English–Turkish pages carrying "PASSWORD English–Turkish Dictionary" content (checked for 14 test items), for example https://dictionary.cambridge.org/dictionary/english-turkish/put-off
8. Microsoft Azure Translator: [8] Dictionary Lookup https://learn.microsoft.com/en-us/azure/ai-services/translator/text-translation/reference/v3/dictionary-lookup; [8b] language support (Persian supports Dictionary) https://learn.microsoft.com/en-us/azure/ai-services/translator/language-support; [8c] pricing https://azure.microsoft.com/en-us/pricing/details/translator/

Persian dictionaries:

9. Farhang Moaser, Hezareh one-volume product page (in Persian): https://farhangmoaser.com/product/%D9%81%D8%B1%D9%87%D9%86%DA%AF-%D9%85%D8%B9%D8%A7%D8%B5%D8%B1-%D9%87%D8%B2%D8%A7%D8%B1%D9%87-%D9%85%D8%AD%D9%85%D8%AF-%D8%B9%D9%84%DB%8C-%D8%AD%D9%82-%D8%B4%D9%86%D8%A7%D8%B3/; home https://farhangmoaser.com/. [9b] Secondary source for "85,000+ entries and sub-entries": https://www.chetor.com/238159-%D8%A8%D9%87%D8%AA%D8%B1%DB%8C%D9%86-%D8%AF%DB%8C%DA%A9%D8%B4%D9%86%D8%B1%DB%8C-%D8%A7%D9%86%DA%AF%D9%84%DB%8C%D8%B3%DB%8C-%D8%A8%D9%87-%D9%81%D8%A7%D8%B1%D8%B3%DB%8C/
10. Haim, *Farhang Moaser English-Persian Dictionary* (Internet Archive record with copyright page, lending only): https://archive.org/details/farhangmoasereng00hayy
11. Aryanpour: https://aryanpour.com/ and https://aryanpour.com/about.php; Persian Wikipedia on the Aryanpour dictionaries https://fa.wikipedia.org/wiki/%D9%81%D8%B1%D9%87%D9%86%DA%AF_%D8%A2%D8%B1%DB%8C%D8%A7%D9%86%E2%80%8C%D9%BE%D9%88%D8%B1; retailer listing of the Jahan Rayaneh software https://golestaneshop.com/product/detail/1602/
12. Abadis https://abadis.ir/; Fastdic https://fastdic.com/; Vajehyab (Chrome Web Store) https://chromewebstore.google.com/detail/vajehyab/jnfhbofpfodjehahbofdnaliphmjngnf
13. VahidN/EnglishToPersianDictionaries: https://github.com/VahidN/EnglishToPersianDictionaries
14. Persian Wiktionary API (site statistics and entries checked): https://fa.wiktionary.org/w/api.php
15. Open Multilingual Wordnet, Persian Wordnet: https://omwn.org/omw1.html; data and licence https://github.com/omwn/omw-data/tree/main/wns/fas
16. US Copyright Office, Circular 38A (revised 10/2026), "Iran: None": https://copyright.gov/circs/circ38a.pdf

English open data and tools:

17. From the earlier research [33]: kaikki.org https://kaikki.org/dictionary/English/index.html and https://kaikki.org/dictionary/rawdata.html; Wiktionary copyrights https://en.wiktionary.org/wiki/Wiktionary:Copyrights; Wiktextract https://github.com/tatuylonen/wiktextract; Open English WordNet https://en-word.net/ and https://github.com/globalwordnet/english-wordnet. Per-word kaikki files re-downloaded on 2026-12-04 for: pick up, put off, turn down, come around, make out, put up with, jump the gun, sick, bail, pathetic, thin, ran.
18. spaCy `en_core_web_sm` 3.8.0 release (MIT; lemmatizer in the pipeline; parser label `prt`): https://github.com/explosion/spacy-models/releases/tag/en_core_web_sm-3.8.0
19. idiomatch (archived 4 July 2025): https://github.com/eubinean/idiomatch
20. CoAM, ACL 2025: https://aclanthology.org/2025.acl-long.1311/

Evidence on giving entries to models:

21. Ghazvininejad et al., "Dictionary-based Phrase-level Prompting of Large Language Models for Machine Translation" (DiPMT), 2023: https://arxiv.org/abs/2302.07856
22. Lu et al., "Chain-of-Dictionary Prompting Elicits Translation in Large Language Models", 2023, revised 2024: https://arxiv.org/abs/2305.06575
23. Li et al., "Translate Meanings, Not Just Words: IdiomKB's Role in Optimizing Idiomatic Translation with Language Models", AAAI 2024 (Table 6): https://arxiv.org/abs/2308.13961
24. "Memorization or Reasoning? Exploring the Idiom Understanding of LLMs" (MIDAS), 2025 (section 6, Appendix E, Table 9): https://arxiv.org/abs/2505.16216
25. Meconi et al., "Do Large Language Models Understand Word Senses?", EMNLP 2025: https://arxiv.org/abs/2509.13905
26. Rees and Lew, "The Effectiveness of OpenAI GPT-Generated Definitions Versus Definitions from an English Learners' Dictionary in a Lexically Orientated Reading Task", *International Journal of Lexicography* 37(1), 2024: https://academic.oup.com/ijl/article-abstract/37/1/50/7472045
27. Rezaeimanesh, Hosseini and Yaghoobzadeh, "Large Language Models for Persian ↔ English Idiom Translation", 2024–25: https://arxiv.org/abs/2412.09993
28. Sun et al., "Exposing the Cracks: Vulnerabilities of Retrieval-Augmented LLM-based Machine Translation", AAAI 2026: https://arxiv.org/abs/2510.00829
29. Shi et al., "Large Language Models Can Be Easily Distracted by Irrelevant Context", ICML 2023: https://arxiv.org/abs/2302.00093
30. Mi, Villavicencio and Moosavi, "Rolling the DICE on Idiomaticity: How LLMs Fail to Grasp Context", ACL 2025: https://aclanthology.org/2025.acl-long.362/
31. "Multilingual Idioms in Sentences and Conversations Across High-, Medium-, and Low-Resource Languages" (MIDI), 2026: https://arxiv.org/abs/2606.02147
32. Claude docs, Prompting best practices ("Structure prompts with XML tags"): https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/claude-prompting-best-practices

Project:

33. Earlier research: `.scratch/v1/research/meaning-engine-options.md` (sections 4, 5, 6 and 9; Wiktionary and WordNet coverage of the 32 test items; token prices; CoAM figures).
