# The Explanation shows only the essentials; the rest waits for a click

The answer the user rated 42/54 native in Persian also carried a DIFFERENCE line (how the closest Persian idiom differs), a WATCH OUT line and a register note on every Persian equivalent. The model wrote these "optional" lines almost every time, and they were about 42% of each answer. The user chose a minimal panel instead. The first view holds the British IPA pronunciation, the Expression and its kind, the sentence, the meaning, one to three Persian equivalents without register notes, and the sentence in natural Persian. One Example, plus Details (the difference, a warning, a second reading) only when they really matter, comes from a second call, and only when the reader clicks «مثال و توضیح بیشتر». This gives a cleaner panel, about $3 a month instead of ~$5, and a faster answer.

## Consequences

- A reader who doesn't click never sees a literal-trap warning or a second reading. The kind "literal" and the meaning line must carry that on their own.
- The 42/54 baseline was for the fuller answer, so this shape has to be re-tested on the 54 sentences before it becomes the baseline.
- Saved Lookups follow this shape. Each saved Explanation records the contract version that produced it.
- **Changed on 2026-12-05** by [0004](0004-a-lookup-explains-the-expression-only.md): the first view no longer holds the sentence or the sentence in Persian.
- **Re-tested on 2026-12-05** ([Re-test the minimal Explanation](../../.scratch/v1/issues/17-retest-minimal-explanation.md)): the Persian quality holds and this shape is now the baseline. The cost is about $5.40 a month, not $3: each first view is cheaper, but the longer prompt it needs costs more to keep cached.
