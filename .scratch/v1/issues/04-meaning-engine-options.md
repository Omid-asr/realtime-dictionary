# Meaning Engine options: model, speed and cost

Type: research
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

The Meaning Engine takes (sentence, selected text, Explanation Language) and returns an Explanation of the Expression in that sentence. A second, separate call returns Examples of the same Sense, only when the user clicks "Examples". What setup gives native-speaker-level explanations, in English and in Persian, fast enough to feel instant and within a **$20/month** budget (assume about 30 lookups a day)?

Cover:

- Current Claude models (Opus 5.5, Sonnet 5.5, Haiku 5.5): price per token, speed (time to first token), streaming, prompt caching, structured output, effort settings. Estimate the cost per lookup and per month for each.
- Ways to detect multi-word expressions (idioms, phrasal verbs split by other words such as "turn it down"): model-only versus helped by dictionary data.
- Open dictionary data (Wiktionary via kaikki.org, WordNet, idiom and phrasal-verb lists): what exists, licences, and whether it helps grounding now or an offline fallback later.
- Anything known about Claude's Persian quality and Persian-specific pitfalls.

Deliver 2 or 3 candidate setups (model + settings + prompt approach) for the Meaning quality test to compare, with expected cost and speed for each.

## Answer

Full findings, with sources and cost working: [research/meaning-engine-options.md](../research/meaning-engine-options.md). These are estimates from live prices on 2026-12-03, not measurements. The biggest unknowns are Persian token counts and how long the model thinks.

**Candidate setups for the Meaning quality test.** Figures assume 900 Lookups a month, Examples calls included, model only (no dictionary data):

| Setup | Cost per Lookup (English / Persian) | Per month | First words |
|---|---|---|---|
| A. `claude-opus-5-5`, effort `low` (thinking can't be turned off) | ~$0.010 / ~$0.015 | ~$12–17; long Persian answers can push it to ~$26, over budget | ~1–4 s |
| B. `claude-sonnet-5-5`, effort `low` | ~$0.005 / ~$0.007 | ~$6–8 | ~1–3 s; ~0.5–1.5 s with up-front thinking off |
| C. `claude-haiku-5-5`, thinking off, effort `medium` | ~$0.0002 / ~$0.0003 | under $0.40 | ~0.5–1.5 s |

- **Shared setup:** all three use the same cached ~2,500-token prompt, holding the five Persian rules and 3–4 worked examples that are not from the test set.
- **Output:** answers stream as labelled lines, with the Expression and a short meaning first.
- **Test cost:** running all 32 sentences in both languages costs under $1.50 across the three setups.

**Multi-word Expressions:** let the model find them in v1. The prompt names the whole Expression first, including split phrasal verbs, and prefers the literal reading when the context is literal. A 2025 benchmark (CoAM) found split expressions the hardest case for both models (17% found) and dictionary matching (14%). Add dictionary hints only if the test shows misses on sentences 6–13, or a made-up idiom on 29–30.

**Dictionary data:** not worth using now. Wiktionary (via kaikki.org) covers the English meanings well but has almost no Persian equivalents. Open English WordNet lacks several of the idioms and slang meanings. Either is a good offline English fallback later.

**Top risks:**
- Opus can run over budget, so cap `max_tokens`, log usage and keep a running monthly total.
- Opus always thinks first, so its first words may not feel instant.
- No public benchmark tests these models' Persian, so the user's review is the only bar. Watch register, idiom nuance and half-space (ZWNJ) spelling.
- Split phrasal verbs and literal traps may trip the model.
- On Haiku, reasoning text can leak into the visible answer, and refusals have no automatic fallback.
- The speed figures are third-party and must be re-measured on real Lookups.
