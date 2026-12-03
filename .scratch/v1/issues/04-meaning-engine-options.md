# Meaning Engine options: model, speed and cost

Type: research
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

The Meaning Engine takes (sentence, selected text, Explanation Language) and returns an Explanation of the Expression in that sentence. A second, separate call returns Examples of the same Sense, only when the user clicks "Examples". What setup gives native-speaker-level explanations, in English and in Persian, fast enough to feel instant and within a **$20/month** budget (assume about 30 lookups a day)?

Cover:

- Current Claude models (Opus 5.5, Sonnet 5.5, Haiku 5.5): price per token, speed (time to first token), streaming, prompt caching, structured output, effort settings. Estimate the cost per lookup and per month for each.
- Ways to detect multi-word expressions (idioms, phrasal verbs split by other words such as "turn it down"): model-only versus helped by dictionary data.
- Open dictionary data (Wiktionary via kaikki.org, WordNet, idiom and phrasal-verb lists): what exists, licences, and whether it helps grounding now or an offline fallback later.
- Anything known about Claude's Persian quality and Persian-specific pitfalls.

Deliver 2 or 3 candidate setups (model + settings + prompt approach) for the Meaning quality test to compare, with expected cost and speed for each.
