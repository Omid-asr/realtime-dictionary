# Explanation contract

Type: grilling
Status: open
Blocked by: 05, 10
Map: [Realtime Dictionary v1](../map.md)

## Question

Exactly what does the popup show when it opens, and what does Examples add?

- For each Explanation Language (English, Persian): which parts appear and in what order. For example: the Expression found and its kind (idiom, phrasal verb, ...), a short definition, the Sense in this sentence, a natural Persian rendering of the user's own sentence, Persian equivalents and how their nuance differs, tone or register (slang, sarcasm, British), and warnings about literal-meaning traps.
- What Examples adds: how many examples, whether each gets a Persian translation, and whether they load only on click or ahead of time so the popup expands instantly.
- How the Explanation Language is chosen: one setting, or a switch on each popup.
- What the popup says when there is no special expression, or when it isn't sure.
- The two Meaning Engine operations: (sentence, selection, Explanation Language) → Explanation, and (the chosen Sense) → Examples.

Starting point: the labelled lines of the draft prompt from the [Meaning quality test](10-meaning-quality-test.md):
- EXPRESSION, KIND, MEANING;
- then DETAIL in English, or EQUIVALENTS and DIFFERENCE in Persian;
- then IN THIS SENTENCE and WATCH OUT.

The user rated these 42/54 native in Persian. That test also showed one model ignoring an Explanation Language given only in the system prompt.

Hard to reverse once lookups are saved: likely an ADR.
