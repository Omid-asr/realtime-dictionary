# Meaning Engine options: models, cost, speed, Expressions, dictionary data, Persian

Research for ticket `.scratch/v1/issues/04-meaning-engine-options.md`. Researched on 2026-12-03. Prices and model facts come from the live Claude docs on that date. Every claim has a source; the numbered sources are listed at the end. Items marked **(estimate)** are my own calculations or judgement. Items marked **(anecdotal)** are not backed by a published measurement.

## 1. Answer in brief

- **All three current models fit the $20 a month budget at 30 Lookups a day** if the system prompt is cached. With typical token counts, Opus 5.5 costs about $12 to $17 a month, Sonnet 5.5 about $6 to $8, and Haiku 5.5 well under $1. Opus is the only one that can go over budget, if Persian Explanations or thinking run long (section 4).
- **Speed:** a model's own thinking is the biggest delay before the first words appear. Opus 5.5 always thinks, so it can't be made as fast as the others. Sonnet 5.5 can turn up-front thinking off, and Haiku 5.5 can turn thinking off completely. Expected time to first words is about 1 to 4 seconds on Opus at `low` effort, 1 to 3 seconds on Sonnet, and 0.5 to 1.5 seconds on Haiku with thinking off **(estimate; must be measured)** (section 3).
- **Expressions:** for v1, let the model find them, including split phrasal verbs, using clear instructions and worked examples. Don't add a dictionary matcher yet (section 5).
- **Dictionary data:** Wiktionary (via kaikki.org) had the right Sense for almost all 32 test items. But it has almost no Persian, and Persian is the hard part. It isn't worth wiring in now. It is a good offline fallback for English later, and Open English WordNet is a smaller, simpler-licensed option (section 6).
- **Persian:** no public benchmark tests the 5.5 models in Persian. The closest evidence (an LREC 2026 Persian benchmark) ranked Claude Opus 4.1 the best closed model overall. Every model tested was weak on Iranian social and cultural norms (section 7). The user's own review stays the bar.
- **Candidates for the Meaning quality test:** (A) Opus 5.5 at `low` effort, (B) Sonnet 5.5 at `low` effort, (C) Haiku 5.5 with thinking off. All three use the same cached prompt and find Expressions without dictionary data (section 9).

## 2. The models (Claude API, as of 2026-12-03)

### Prices per million tokens (MTok) [1]

| Model (API ID) | Input | Cache write, 5 min | Cache write, 1 hour | Cache read | Output |
|---|---|---|---|---|---|
| Opus 5.5 (`claude-opus-5-5`) | $4 | $5 | $8 | $0.20 | $20 |
| Sonnet 5.5 (`claude-sonnet-5-5`) | $2 | $2.50 | $4 | $0.10 | $10 |
| Haiku 5.5 (`claude-haiku-5-5`), prompts up to 100K tokens | $0.10 | $0.125 | $0.20 | $0.01 | $0.50 |

- Haiku 5.5 costs more for prompts over 100K tokens ($0.50 in, $2.50 out). That doesn't affect a ~3K-token Lookup [1].
- **Fast mode** (Opus 5.5 only) costs $8 in and $40 out for up to 2.5× faster output [1][10]. It doesn't make the first token arrive sooner [10], and it doubles the price. Not useful here.
- The Batch API halves prices but isn't interactive [1]. Not useful for Lookups.
- All three models have a 1M-token context window, up to 128K output tokens, and a June 2026 knowledge cutoff. None retires before late September 2027 [2][3].
- The models overview lists latency as "Moderate" for Opus 5.5, "Fast" for Sonnet 5.5 and "Fastest" for Haiku 5.5 [2].

### Thinking and effort (what slows the first words) [3][4][5][6]

| | Opus 5.5 | Sonnet 5.5 | Haiku 5.5 |
|---|---|---|---|
| Default effort | `medium` | `high` | `medium` |
| Can thinking be switched off? | **No.** `thinking: {type: "disabled"}` returns an error. | Up-front thinking can be. `thinking: {type: "between_tools"}` (at `high` effort or below) answers without thinking first when the request has no tools. | **Yes.** `thinking: {type: "disabled"}` works at `low`, `medium` or `high`. |
| Advice for speed | "Start at `low` effort and measure." If the first token is still slow, the line "Answer directly without deliberating." can cut thinking further, but measure quality. | `low` or `medium` effort for chat and speed-sensitive work. For JSON answers that need some reasoning, it often skips thinking at `low` and `medium`. The line "Think the problem through before you answer." raises accuracy. | Lower effort means less thinking. Telling it in the prompt to answer directly "didn't stop it from thinking." With thinking off or at `low` effort it sometimes writes reasoning-like text into the visible reply. The fix is adaptive thinking at `medium`. |

Rules that apply to all three [4][5][6][13]:

- **Thinking is billed as output.** It counts toward `max_tokens` even when the thinking text isn't returned (the default, `display: "omitted"`). Leave room in `max_tokens` for thinking.
- **Read the response by block type.** It may begin with an empty `thinking` block.
- **Not supported on these models:** temperature, top_p, top_k and assistant prefill. Forcing a specific tool (`tool_choice`) returns an error on Opus 5.5 and Sonnet 5.5.
- **Refusals:** a request the model declines comes back with `stop_reason: "refusal"`. Opus 5.5 and Sonnet 5.5 can retry automatically on another model (server-side fallback, beta). Haiku 5.5 can't, and resending to Haiku "usually returns another refusal" [6]. Slang test items such as "no shit, Sherlock" make refusal handling worth having **(estimate)**.
- **Prompts that ask the model to write out its reasoning** can be declined, under the `reasoning_extraction` refusal category on Opus 5.5 [5]. A short "why this meaning" note is allowed [5]. Don't ask for step-by-step reasoning in the visible reply.

### Prompt caching [7]

- **Minimum size:** 512 tokens on all three models. A shorter system prompt is not cached at all.
- **Lifetime:** 5 minutes (writing costs 1.25× normal input) or 1 hour (writing costs 2×). Reading costs 0.05× on Opus and Sonnet (0.1× on Haiku), and every read restarts the timer.
- **What breaks it:**
  - Each model has its own cache.
  - Changing `effort` or the output format (`output_config.format`) invalidates the cache [4][7]. Keep both fixed across Lookups and Examples calls.
- **Language switch without losing the cache (estimate):** put the long fixed instructions in one system block with the cache marker. Put the Explanation Language in a short second system block after it. The docs say to state the target language in the system prompt [11], and only the part up to the cache marker is cached [7]. So switching between English and Persian keeps the cache.
- **1 hour beats 5 minutes for this app (estimate).** Lookups come in bursts while reading, often more than 5 minutes apart. Working is in section 4.
- **Separate from the API cache:** keep an app-side cache of results, so the same Expression in the same sentence never costs twice (BUILD-GUIDE step 3.3).

### Streaming and structured output [8][9]

- **Streaming** works on all three models and with structured outputs [8][9].
- **Structured outputs** (a JSON Schema in `output_config.format`) have three trade-offs [8]:
  - The first request with a new schema is slower while the schema compiles. Compiled schemas are kept for 24 hours after last use, so a schema used daily stays fast.
  - The answer streams as fragments of JSON, so the app needs a parser that can read incomplete JSON to show words early.
  - They can't be combined with citations or prefill.
- **Sonnet 5.5 with structured outputs at `low` or `medium` effort** "occasionally keeps thinking until it reaches `max_tokens`." The docs say to treat `stop_reason: "max_tokens"` as a failure and retry [4].
- **Recommendation for the test (estimate):** plain text with one labelled line per part, for example `EXPRESSION:`, `TYPE:`, `MEANING:`, `PERSIAN:`, `EQUIVALENTS:`, `NOTE:`. Put the Expression and the short meaning first. This streams naturally, shows useful words first, and is easy to parse for the Notebook. Structured outputs can replace it later if parsing turns out to be fragile.

## 3. Speed: time to first words

The docs' latency guide names the levers: model choice, effort level, prompt shape and streaming [12].

**What decides it (estimate):**

time to first words ≈ fixed delay (network + reading the prompt) + thinking tokens ÷ output speed + any tokens written before the first useful line.

For a ~2.8K-token prompt that is mostly cached, the fixed part should be short (well under a second, **(anecdotal)**). Thinking is the part that varies.

**Published third-party figures.** These come from Artificial Analysis [14]. Their "time to first answer token" includes thinking, and their default prompts are about 10K tokens [15], so a Lookup should be somewhat faster.

| Model | Time to first answer token: `low` | `medium` | `high` | Output speed |
|---|---|---|---|---|
| Opus 5.5 | 4.29 s | 14.20 s | 22.93 s | ~107 tokens/s |
| Sonnet 5.5 | 3.68 s | 4.55 s | 9.92 s | ~136 tokens/s |
| Haiku 5.5 | 5.92 s | 10.02 s | 19.27 s | ~208 tokens/s |

How to read these figures:

- **Effort decides latency.** Opus at `medium` takes over 14 seconds before answering, so `low` is the only Opus setting that can feel instant.
- **Haiku with thinking on is not the fast option.** At the same effort it waits longer than Sonnet. Its speed advantage only shows with thinking off, which Artificial Analysis does not measure.
- **Output speed is a lower bound.** Artificial Analysis counts the waiting time in its output-speed figure [15], so real streaming is faster.

**Estimated time to first words for a Lookup (estimate; measure in the quality test):**

| Setup | Thinking before the answer | Estimated time to first words | Time to finish a ~500-token Persian Explanation after that |
|---|---|---|---|
| Opus 5.5, `low` | 0–300 tokens (can't turn off) | ~1–4 s | ~4–5 s |
| Sonnet 5.5, `low`, adaptive thinking | 0–300 tokens | ~1–3 s | ~3–4 s |
| Sonnet 5.5, `between_tools` (no up-front thinking) | none | ~0.5–1.5 s | ~3–4 s |
| Haiku 5.5, thinking off | none | ~0.5–1.5 s | ~2–2.5 s |

Because the Expression and a one-line meaning come first, the reader has something useful at "first words", even while the Persian part is still streaming.

## 4. Cost working

### Assumptions (estimate; to be replaced with measured `usage` numbers)

- **Cached system prompt: 2,500 tokens.** This holds the role, the five Persian rules from `notes/hard-sentences.md`, the output format, and 3 or 4 worked examples.
- **Uncached input per Lookup: 250 tokens.** This is the sentence with a little context, the selection and the Explanation Language.
- **Output per Lookup** (billed; includes thinking):
  - English Explanation: 250 visible + 150 thinking = **400**.
  - Persian Explanation: 500 visible + 150 thinking = **650**.
  - Heavy case (long Persian, long thinking): 800 + 400 = **1,200**.
  - Haiku with thinking off has no thinking tokens.
- **Persian token counts are a guess.** The docs give 1M tokens ≈ 555K English words or 2.5M Unicode characters [2]. They give no figure for Persian, and Persian likely costs more tokens per word **(estimate)**. This is the biggest unknown in the budget.
- **Volume:** 30 Lookups a day = **900 a month**.
- **Cache use:** about 3 reading sessions a day with a 1-hour cache gives **90 cache writes and 810 cache reads** a month.
- **Examples:** 1 Examples call per 5 Lookups (180 a month). Each reuses the cached prompt and adds about 300 input and 400 output tokens.

### Cost per Lookup when the system prompt is already cached

Formula: 2,500 × cache-read price + 250 × input price + output tokens × output price.

| Model | Cached prompt | New input | Output, English (400) | Output, Persian (650) | **Per Lookup, English** | **Per Lookup, Persian** | Per Lookup, heavy (1,200) |
|---|---|---|---|---|---|---|---|
| Opus 5.5 | 2,500 × $0.20/M = $0.0005 | 250 × $4/M = $0.0010 | 400 × $20/M = $0.0080 | 650 × $20/M = $0.0130 | **$0.0095** | **$0.0145** | $0.0255 |
| Sonnet 5.5 | $0.00025 | $0.0005 | $0.0040 | $0.0065 | **$0.0048** | **$0.0073** | $0.0128 |
| Haiku 5.5, thinking off (250 / 500 out) | $0.000025 | $0.000025 | $0.000125 | $0.00025 | **$0.00018** | **$0.00030** | $0.00065 |

The first Lookup of a session writes the cache instead of reading it. With the 1-hour cache that costs 2,500 × $8/M = **$0.020** on Opus, $0.010 on Sonnet and $0.0005 on Haiku.

### Cost per month (900 Lookups + 180 Examples calls)

The monthly figure is: 900 × (new input + output) + 810 cache reads + 90 cache writes + Examples.

| Model | All English | All Persian | Heavy Persian |
|---|---|---|---|
| Opus 5.5 | $8.10 + $0.41 + $1.80 + Examples $1.75 = **≈ $12.1** | $12.60 + $0.41 + $1.80 + $1.75 = **≈ $16.6** | $22.50 + $2.21 + $1.75 = **≈ $26.5 (over budget)** |
| Sonnet 5.5 | $4.05 + $0.20 + $0.90 + $0.87 = **≈ $6.0** | $6.30 + $0.20 + $0.90 + $0.87 = **≈ $8.3** | **≈ $13.2** |
| Haiku 5.5 | **≈ $0.25** | **≈ $0.36** | **≈ $0.70** (with thinking on at `medium`) |

How sensitive the budget is:

- **Output length:** every extra 100 output tokens per Lookup adds **$1.80 a month on Opus**, $0.90 on Sonnet and $0.05 on Haiku. On Opus, output dominates the bill, so Persian length and thinking length decide whether it fits.
- **Dictionary hints:** adding ~300 tokens of dictionary candidates to each Lookup adds $1.08 a month on Opus, $0.54 on Sonnet and $0.03 on Haiku.

### Why the 1-hour cache, on Opus (estimate)

The cost of the 2,500-token system prompt alone, for 900 Lookups a month:

| Caching | Calculation | Per month |
|---|---|---|
| None | 900 × 2,500 × $4/M | **$9.00** |
| 5 minutes, assuming half of Lookups come more than 5 minutes apart | 450 writes × $0.0125 + 450 reads × $0.0005 | **$5.85** |
| 1 hour, 3 sessions a day | 90 writes × $0.020 + 810 reads × $0.0005 | **$2.21** |

### Cost of the Meaning quality test itself

32 sentences × 2 Explanation Languages = 64 Lookups per candidate. That costs about $0.80 on Opus, $0.40 on Sonnet and $0.02 on Haiku, so **under $1.50 for all three**, and under $5 even if each is run three times **(estimate)**.

### Guarding the budget (estimate)

- Set `max_tokens` around 2,000 to 3,000. That leaves room for thinking and caps a runaway Opus Lookup at about $0.06.
- Log `usage` for every call.
- Keep a monthly running total in the app that switches to a cheaper model, or stops, near $20.

## 5. Finding multi-word Expressions (including split phrasal verbs)

### What the evidence says

The best recent benchmark for finding multi-word expressions is CoAM (ACL 2025) [20]. It asks systems to find *every* multi-word expression in a sentence, with strict exact matching. It tested open models from 2024, not Claude.

- **Even the best system misses about half.** A fine-tuned 72B open model was best, with F1 57.8 and recall 52.8%.
- **Split expressions are the hardest case.** That model found 57.3% of continuous expressions but only **17.1% of split ones**. A dictionary-matching (rule-based) system found 14.0% of split ones.
- **Dictionary matching is excellent only for what is in its dictionary.** The rule-based system found **91.3% of expressions that are in WordNet**, and none that are not.
- **Untrained models did badly in that strict format.** The same open model scored F1 1.4 with no examples and 12.9 with 5 examples.
- **Even people disagree.** Agreement between two human annotators was only 37.3% exact-match F1. Where a multi-word expression begins and ends is genuinely disputed.

How this applies here **(estimate)**:

- **Our task is easier.** The reader has already pointed at a word, and the question is only whether that word belongs to a larger Expression and what it means here.
- **Frontier models are much stronger** than the 2024 open models in CoAM.
- **The two hard cases match the evidence:** split phrasal verbs (test sentences 6–8; in sentence 6 the reader taps the particle "down", separated from "turned" by "it") and literal traps (29–30). No public benchmark tests Claude 5.5 on this targeted task. The quality test is the measurement.

### Options

1. **Model only (recommended for v1).** The system prompt tells the model to:
   - first decide the smallest complete Expression in the sentence that includes the tapped word: a phrasal verb (including split ones), idiom, fixed phrase, sarcastic or slang use, or a single word;
   - prefer the literal reading when the context is literal;
   - write the Expression first, both as it appears ("turned it down") and in its base form ("turn (something) down"), with its type.

   Showing the detected Expression first lets the reader notice a wrong guess at once.

   The worked examples should cover one split phrasal verb, one literal trap, one sarcasm case and one Persian false friend. **Don't reuse the 32 test sentences as prompt examples**, or the test stops measuring anything.
2. **Model plus dictionary hints (not now).** The app would:
   - reduce the sentence's words to their base forms;
   - search Wiktionary headwords for phrasal verbs, phrases and idioms near the tapped word, allowing a few words in between (so "turned it down" matches "turn down");
   - send any matches to the model as "possible Expressions, which may be literal".

   This is the same design as the dictionary-plus-filter systems in CoAM [20]: the dictionary finds candidates, and the model rejects wrong ones. It would help with rare idioms the model might miss. The costs:
   - it needs a base-form tool, a gap-tolerant matcher and a local copy of the data;
   - it adds about 300 tokens per Lookup (about $1 a month on Opus);
   - hints can push the model toward false idioms on literal traps such as sentence 29.

**When to revisit (estimate):** add dictionary hints only if the chosen model, in the quality test, misses any of the split phrasal verbs (6–8) or idioms (9–13), or invents an Expression on 29–30. Measure a hints-on run against a hints-off run on the same model.

## 6. Open dictionary data

### What exists

**Wiktionary via kaikki.org / Wiktextract [16][17][18]**

- **Size:** the English dictionary was built from the English Wiktionary dump dated 2026-10-01 (extracted 2026-10-30) and has **1,396,111 distinct words** [16].
- **Senses by part of speech:** Phrase 5,958, Proverb 1,662, Prepositional phrase 4,016, Verb 263,983. **12,762** senses are tagged "idiomatic" [16].
- **Category sizes on Wiktionary** (live API): English idioms 10,801 pages, English phrasal verbs 5,178, English proverbs 1,616. Persian has only 54 idiom pages and 20 proverb pages [19].
- **Downloads:** a processed English JSONL file of 3.2 GB (marked deprecated), or the raw Wiktextract output for all languages, 24.8 GB (2.9 GB compressed). Updated weekly [16][17].
- **Per-word files** are also online at `https://kaikki.org/dictionary/English/meaning/<c>/<cc>/<word>.jsonl` [16].
- **Licences:**
  - Wiktionary text is dual-licensed under **CC BY-SA 4.0 and GFDL** [18].
  - The Wiktextract extraction code is **MIT** [17]. Its reference paper is at LREC 2022 [17].

**Open English WordNet 2025 [21]**

- **Release and formats:** released 2025-12-31 in LMF, JSON, RDF and WNDB formats. The JSON download is 9.6 MB zipped.
- **Size** (counted from the JSON download): **128,009 lemmas, of which 52,913 are multi-word**.
- **Licence:** **CC BY 4.0**, plus the original Princeton WordNet licence, which is permissive and requires attribution and the copyright notice [21].

### Coverage of the test items (checked 2026-12-03)

| # | Test item | Wiktionary (kaikki): right Sense present? | Open English WordNet 2025 |
|---|---|---|---|
| 1 | come around | Yes: "change one's mind", tagged idiomatic | Yes: "change one's position or opinion" |
| 2 | pick up (improve) | Yes | Yes: "improve significantly" (one of 16 senses) |
| 3 | make out (discern) | Yes | Yes (10 senses) |
| 4 | put up with | Yes | **No** (only "put up") |
| 5 | fall through | Yes: "be unsuccessful" | Yes |
| 6 | turn (it) down | Yes: "refuse" | Partly: "reject with contempt", "refuse entrance or membership" |
| 7 | look (it) over | Yes: "check quickly" | **No** |
| 8 | put (him) off | Yes: "discourage" | Yes: "take away the enthusiasm of" |
| 9 | let the cat out of the bag | Yes, with "often inadvertently" | Yes |
| 10 | jump the gun | Yes | **No** |
| 11 | a piece of cake | Yes ("piece of cake") | Yes |
| 12 | bite the bullet | Yes | **No** |
| 13 | cut corners | Yes | Yes |
| 14–16 | thin / charged / dry humour | Yes: "flimsy, inadequate"; "accusation"; dry humour | Single words present (senses not checked) |
| 18–19 | pathetic / quite | Yes: "arousing scorn"; "to a moderate degree" | Single words present (senses not checked) |
| 20, 22 | Oh great / Sherlock (sarcastic) | Yes: sarcastic "great"; "Sherlock" and "no shit, Sherlock" | "sherlock" = detective only; no sarcastic sense |
| 23, 31 | Waterloo | Yes: "meet one's Waterloo" | Yes: "a final crushing defeat" |
| 24 | catch-22 | Yes | **No** |
| 25 | count your chickens | Yes ("count one's chickens", "don't count your chickens before they're hatched") | **No** |
| 26–27 | sick / bail (slang) | Yes: "excellent" (slang); "leave abruptly" (slang) | **No** slang senses |
| 28, 32 | with a pinch of salt | Yes ("pinch of salt", "with a grain of salt") | **No** |

Gaps found:

- **Headwords are in canonical form** ("one's", "with a grain of salt"), and the listed word forms don't cover split patterns such as "turned it down". Matching needs base forms and gap-tolerant search. Several first guesses at headwords returned nothing and had to be looked up by hand [16].
- **Persian translations in Wiktionary are sparse.** Senses with none include come around, jump the gun, let the cat out of the bag, put up with, turn down, pick up, make out, look over and piece of cake. Some exist for put off, bail, thin, dry, pathetic, charge and great [16]. Wiktionary has only 54 Persian idiom pages [19].

### Verdict

- **Grounding now: not worth it.**
  - The models almost certainly know these English Senses already; Wiktionary covering them is a sign of how common they are.
  - The hard parts are choosing the Sense in context and writing natural Persian (rules 1–5 in `notes/hard-sentences.md`). Dictionary data helps with neither, because it has almost no Persian equivalents.
  - It adds build work and a literal-trap risk (section 5).
- **Offline fallback later: yes, for English.**
  - A filtered copy of the kaikki English data (phrases, idioms, phrasal verbs, plus common words) in a local database could give English definitions when the API is down or over budget.
  - Open English WordNet is a smaller, simpler-licensed alternative. It is weaker on idioms and slang (the table above).
  - Neither gives Persian.
- **Licence note (estimate, not legal advice):** personal, unshared use raises no practical issue. If the app or its data is ever shared, CC BY-SA requires attribution and that the derived Wiktionary data is shared under the same licence. Open English WordNet only needs attribution and its notices.

## 7. Persian quality

### Evidence

No published benchmark covers Opus 5.5, Sonnet 5.5 or Haiku 5.5 in Persian.

- **Anthropic's multilingual table** [11] uses Global-MMLU, which includes Persian [22], but the Persian row is not published. The nearest languages listed, as a share of each model's English score:

  | Language | Opus 5.5 | Sonnet 5.5 | Haiku 5.5 |
  |---|---|---|---|
  | Arabic | 99.3% | 98.3% | 96.6% |
  | Hindi | 99.2% | 98.5% | 96.6% |

- **TARAZ (LREC 2026)** [23] is a Persian benchmark that tested GPT-5, Claude Opus 4.1, Claude Sonnet 4.5, Gemini 2.5 Flash-Lite and open models.
  - Claude Opus 4.1 was the best closed model overall, and closed models led everywhere.
  - On a Persian cultural question set (BLEnD), exact-match scores were Opus 4.1 79.4, Sonnet 4.5 74.6 and GPT-5 73.2.
  - **All models struggled with Iranian social norms**, scoring about 47.
- **EPT (2025)** [24]: Claude 3.7 led the models tested on most aspects of Persian trustworthiness.
- **PerCul (NAACL 2025)** [25]: the best closed model was 11.3% behind ordinary Persian speakers on culturally sensitive Persian text.
- **TaarofBench (2025)** [26]: frontier models were 40–48% below native speakers on scenarios where taarof is expected. Prompting in Persian helped a lot (+25.2 points for Claude 3.5, as reported in [23]).
- **Persian idioms and similes (COLING 2025)** [27]: interpreting Persian idioms is "nearing saturation" for strong models. Claude was not tested. That study is Persian-to-meaning; our task is English to Persian equivalents, which it doesn't measure.
- **WMT24++ (2025)** [28]: for English into 55 languages including Persian, LLMs were the best translation systems in every language. This is by automatic metrics only.

What this suggests **(estimate)**:

- Understanding the English side is not the risk.
- The Persian risks are naturalness (stiff "translated" Persian), picking Persian idioms that are only close (rule 2), tone and pragmatics (sarcasm, understatement, taarof), and spelling.
- Opus probably leads on this. Whether Sonnet or Haiku is good enough is exactly what the user's review must decide (BUILD-GUIDE step 3.3).
- Following TaarofBench, Persian worked examples written or approved by the user may help more than English instructions alone.

### Persian-specific pitfalls to check in the review

- **Half-space (ZWNJ, U+200C, نیم‌فاصله)** in forms such as «می‌خواهم» and «کتاب‌ها». Missing ones look sloppy, and wrong ones break words [29].
- **Arabic letters instead of Persian ones:** Arabic Yeh ي (U+064A) instead of Farsi Yeh ی (U+06CC), and Arabic Kaf ك (U+0643) instead of Keheh ک (U+06A9) [29]. These are safe to normalize automatically in Persian text **(estimate)**.
- **Digits:** Persian digits ۰–۹ (U+06F0–06F9) versus Arabic-Indic digits ٠–٩ (U+0660–0669) [29]. Pick one style.
- **Right-to-left with English inside:** an English Expression quoted inside Persian needs bidirectional isolation, such as `<bdi>`, `dir="auto"` or `unicode-bidi: isolate`, or punctuation jumps around [29].
- **Register:** written formal Persian versus colloquial Tehrani. Label which is which, especially in the neutral-to-slangy list (rule 4).
- **False friends:** for example "sympathetic" versus سمپاتیک, and "pathetic" (sentences 17–18).
- **Over-literal idiom renderings,** and Persian idioms that add colour the English lacks (rule 2; sentence 10).

How common these spelling slips are in current Claude output is **not measured (anecdotal)**. The app can apply a light normalizer (yeh and kaf, digits) after the text arrives. Half-spaces should be checked in the review rather than fixed blindly.

## 8. Risks

1. **Opus 5.5 may not fit the budget.** Long Persian Explanations or long thinking push it past $20 (heavy case ≈ $26.50). Mitigation: cap `max_tokens`, log `usage`, and keep a running total that falls back to Sonnet.
2. **Opus 5.5 can't switch thinking off,** so its first words may not feel instant. Mitigation: `low` effort, optionally the "Answer directly without deliberating." line, and measure quality with it.
3. **Persian quality on the 5.5 models is unmeasured** by any public benchmark. The user's review is the only bar, and the test set has 32 sentences.
4. **Split phrasal verbs and literal traps** are the weakest point of every published approach [20]. Model-only detection may miss some, and dictionary hints may invent idioms.
5. **Haiku 5.5 behaviour:** reasoning-like text can leak into the visible reply with thinking off [6]. Refusals can't fall back to another model automatically [6].
6. **The cache can silently stop working,** and costs rise without any error. Causes: a change to effort, output format, system prompt text or model; or a system prompt under 512 tokens [7].
7. **The latency figures are third-party** [14] and use ~10K-token prompts [15]. All token counts in section 4 are estimates. Persian token counts especially must be measured.

## 9. Candidate setups for the Meaning quality test

**Common to all three:**

- **Prompt:** one cached system block (1-hour cache, ~2,500 tokens) with:
  - the role ("bilingual lexicographer for an advanced English reader whose first language is Persian");
  - the instruction to find the smallest complete Expression and prefer the literal reading when the context is literal;
  - the five Persian rules;
  - "idiomatic speech as if it were a native speaker" [11];
  - 3 or 4 worked examples, not from the test set.

  A short second system block names the Explanation Language.
- **Output:** streaming, plain labelled lines, Expression and short meaning first.
- **The same prompt serves the Examples call,** so it reuses the cache.
- **App-side result cache.**
- **Requests:** `max_tokens` about 2,500. Treat `stop_reason` `max_tokens` or `refusal` as failures.
- **No dictionary data** in any candidate (section 6).
- **Measure for each run:** time to first text, total time, and `usage` (cache read, input, output).

| | **A. Opus, low effort** | **B. Sonnet, low effort** | **C. Haiku, thinking off** |
|---|---|---|---|
| Model ID | `claude-opus-5-5` | `claude-sonnet-5-5` | `claude-haiku-5-5` |
| Settings | `output_config.effort: "low"`; thinking is adaptive and always on | `output_config.effort: "low"`; adaptive thinking | `thinking: {type: "disabled"}`, `output_config.effort: "medium"` |
| Speed knob if too slow | Add "Answer directly without deliberating." | Switch to `thinking: {type: "between_tools"}` (no up-front thinking) | (already fastest) |
| Quality knob if weak | Effort `medium` (much slower: ~14 s [14]) | Effort `medium`, or add "Think the problem through before you answer." | Adaptive thinking at `medium` (slower: ~10 s [14]) |
| Dictionary data | No | No | No |
| Cost per Lookup (cached) | **~$0.010 English, ~$0.015 Persian** | **~$0.005 English, ~$0.007 Persian** | **~$0.0002 English, ~$0.0003 Persian** |
| Per month, 30 Lookups a day + Examples | **~$12–17** (heavy case ~$26) | **~$6–8** (heavy case ~$13) | **< $0.40** (heavy case ~$0.70) |
| Expected time to first words (estimate) | **~1–4 s** (third-party reference 4.3 s [14]) | **~1–3 s** (reference 3.7 s [14]; ~0.5–1.5 s with `between_tools`) | **~0.5–1.5 s** |
| Role in the comparison | Quality ceiling within budget; the BUILD-GUIDE starting point | Likely best balance of cost, speed and quality | Cost and speed floor: is the cheapest model good enough? |

**Decision rule (estimate):** pick the cheapest candidate whose Explanations pass the user's review on all 32 sentences in both languages, and whose first words arrive in about 2 seconds or less. If only Opus passes, check its measured monthly cost against the $20 budget before choosing it.

## Sources

Claude docs, fetched 2026-12-03:

1. Pricing. https://platform.claude.com/docs/en/about-claude/pricing
2. Models overview. https://platform.claude.com/docs/en/about-claude/models/overview
3. Model pages: https://platform.claude.com/docs/en/models/opus-5-5/overview, https://platform.claude.com/docs/en/models/sonnet-5-5/overview, https://platform.claude.com/docs/en/models/haiku-5-5/overview. Effort: https://platform.claude.com/docs/en/build-with-claude/effort. Thinking: https://platform.claude.com/docs/en/build-with-claude/thinking
4. Prompting Claude Sonnet 5.5. https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-sonnet-5-5
5. Prompting Claude Opus 5.5. https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-opus-5-5
6. Prompting Claude Haiku 5.5. https://platform.claude.com/docs/en/build-with-claude/prompt-engineering/prompting-claude-haiku-5-5
7. Prompt caching. https://platform.claude.com/docs/en/build-with-claude/prompt-caching
8. Structured outputs. https://platform.claude.com/docs/en/build-with-claude/structured-outputs
9. Streaming. https://platform.claude.com/docs/en/build-with-claude/streaming
10. Fast mode. https://platform.claude.com/docs/en/build-with-claude/fast-mode
11. Multilingual support. https://platform.claude.com/docs/en/build-with-claude/multilingual-support
12. Reduce latency. https://platform.claude.com/docs/en/test-and-evaluate/strengthen-guardrails/reduce-latency
13. Refusals and fallback. https://platform.claude.com/docs/en/build-with-claude/refusals-and-fallback

Third-party latency:

14. Artificial Analysis model pages. https://artificialanalysis.ai/models/claude-opus-5-5, https://artificialanalysis.ai/models/claude-sonnet-5-5, https://artificialanalysis.ai/models/claude-haiku-5-5
15. Artificial Analysis performance methodology (definitions; default figures use 10K-token prompts). https://artificialanalysis.ai/methodology/performance-benchmarking

Dictionary data:

16. kaikki.org English dictionary, raw data page and per-word files. https://kaikki.org/dictionary/English/index.html, https://kaikki.org/dictionary/rawdata.html
17. Wiktextract (README, MIT licence). https://github.com/tatuylonen/wiktextract. Paper: LREC 2022, https://aclanthology.org/2022.lrec-1.140/
18. Wiktionary copyrights (CC BY-SA 4.0 and GFDL). https://en.wiktionary.org/wiki/Wiktionary:Copyrights
19. Wiktionary categories (page counts via the MediaWiki API): Category:English_idioms, Category:English_phrasal_verbs, Category:English_proverbs, Category:Persian_idioms, Category:Persian_proverbs, under https://en.wiktionary.org/wiki/
20. CoAM: Corpus of All-Type Multiword Expressions (ACL 2025). https://aclanthology.org/2025.acl-long.1311/ (arXiv 2412.18151)
21. Open English WordNet: https://en-word.net/. Releases, LICENSE.md (CC BY 4.0) and the WordNet licence: https://github.com/globalwordnet/english-wordnet. Data: https://en-word.net/static/english-wordnet-2025-json.zip

Persian:

22. Global-MMLU. https://arxiv.org/abs/2412.03304
23. TARAZ, a Persian benchmark (LREC 2026). https://aclanthology.org/2026.lrec-1.411.pdf
24. EPT, Persian trustworthiness benchmark. https://arxiv.org/abs/2509.06838
25. PerCul (NAACL 2025). https://arxiv.org/abs/2502.07459
26. TaarofBench. https://arxiv.org/abs/2509.01035
27. Comparative study of LLMs on Persian and English idioms and similes (COLING 2025). https://arxiv.org/abs/2410.16461
28. WMT24++. https://arxiv.org/abs/2502.12404
29. W3C, Arabic and Persian Layout Requirements (alreq). https://www.w3.org/TR/alreq/
