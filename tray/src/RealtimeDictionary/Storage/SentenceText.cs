using System.Text.Json;

namespace RealtimeDictionary.Storage;

/// <summary>
/// How a sentence is compared with the sentences already in the Notebook, and where in
/// it an Expression's words are.
/// </summary>
public static class SentenceText
{
    /// <summary>A sentence of more words than this is shown in part in the Notebook.</summary>
    public const int ShownWholeUpToWords = 40;

    /// <summary>
    /// The sentence as it is compared: without spaces at its ends, and with one kind of
    /// quote and apostrophe. The same sentence copied from two pages is then one sentence.
    /// </summary>
    public static string KeyOf(string sentence) => UniformQuotes(sentence.Trim());

    /// <summary>Changes no positions: every quote becomes one character.</summary>
    public static string UniformQuotes(string text) => string.Create(text.Length, text, static (to, from) =>
    {
        for (var i = 0; i < from.Length; i++)
        {
            to[i] = from[i] switch
            {
                '‘' or '’' or '‚' or '‛' or 'ʼ' or '`' => '\'',
                '“' or '”' or '„' or '‟' => '"',
                var c => c,
            };
        }
    });

    /// <summary>
    /// Where the HIGHLIGHT words ("turned | down") are in the sentence, as [start, length]
    /// pairs. The model names words, not places, and a word can occur twice, so the parts
    /// are found in order around the pointed word, as close together as they come. When
    /// they can't be found that way, the pointed word alone is the Expression's place.
    /// </summary>
    public static IReadOnlyList<(int Start, int Length)> HighlightSpans(string sentence, string highlight, int wordStart, int wordLength)
    {
        var text = UniformQuotes(sentence);
        var parts = UniformQuotes(highlight).Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var places = parts.Select(part => PlacesOf(text, part)).ToList();

        (int Start, int Length)[]? best = null;
        for (var anchor = 0; anchor < parts.Length; anchor++)
        {
            foreach (var at in places[anchor].Where(at => at < wordStart + wordLength && wordStart < at + parts[anchor].Length))
            {
                var spans = new (int Start, int Length)[parts.Length];
                spans[anchor] = (at, parts[anchor].Length);
                var found = true;
                // The parts before the pointed one, each the nearest that ends before the next.
                for (var i = anchor - 1; i >= 0 && found; i--)
                {
                    var before = places[i].Where(p => p + parts[i].Length <= spans[i + 1].Start).DefaultIfEmpty(-1).Max();
                    found = before >= 0;
                    spans[i] = (before, parts[i].Length);
                }
                // The parts after it, each the nearest that starts after the one before.
                for (var i = anchor + 1; i < parts.Length && found; i++)
                {
                    var after = places[i].Where(p => p >= spans[i - 1].Start + spans[i - 1].Length).DefaultIfEmpty(-1).Min();
                    found = after >= 0;
                    spans[i] = (after, parts[i].Length);
                }
                if (found && (best is null || Reach(spans) < Reach(best))) best = spans;
            }
        }
        return best ?? [(wordStart, wordLength)];

        static int Reach((int Start, int Length)[] spans) => spans[^1].Start + spans[^1].Length - spans[0].Start;
    }

    /// <summary>
    /// The part of a long sentence that the Notebook shows: the clauses that hold the pointed
    /// word and every HIGHLIGHT word, and the clauses beside them, one at a time on each side,
    /// while the part stays within 40 words; "…" stands where it was cut. A clause ends at a
    /// comma, a semicolon or a colon before a space, or at a dash. Null when the sentence has
    /// no more than 40 words, or nothing of it can be left out: it is shown whole.
    /// </summary>
    /// <param name="spans">Where the HIGHLIGHT words are in the sentence.</param>
    public static string? ShownPart(string sentence, IReadOnlyList<(int Start, int Length)> spans, int wordStart, int wordLength)
    {
        if (WordsIn(sentence) <= ShownWholeUpToWords) return null;

        var clauses = ClausesOf(sentence);
        int ClauseAt(int at) => clauses.FindIndex(clause => at < clause.End);
        var first = ClauseAt(spans.Select(span => span.Start).Append(wordStart).Min());
        var last = ClauseAt(spans.Select(span => span.Start + span.Length).Append(wordStart + wordLength).Max() - 1);
        int WordsFrom(int from, int to) => WordsIn(sentence[clauses[from].Start..clauses[to].End]);

        for (var grew = true; grew;)
        {
            grew = false;
            if (first > 0 && WordsFrom(first - 1, last) <= ShownWholeUpToWords) (first, grew) = (first - 1, true);
            if (last < clauses.Count - 1 && WordsFrom(first, last + 1) <= ShownWholeUpToWords) (last, grew) = (last + 1, true);
        }

        if (first == 0 && last == clauses.Count - 1) return null;
        var part = sentence[clauses[first].Start..clauses[last].End].Trim();
        if (last < clauses.Count - 1) part = part.TrimEnd(',', ';', ':', '—', '–', '-', ' ') + "…";
        if (first > 0) part = "…" + part;
        return part;
    }

    /// <summary>
    /// The sentence as the Notebook shows it, and where the Expression's words are in that:
    /// the whole sentence, or for a long one its <see cref="ShownPart"/>.
    /// </summary>
    /// <param name="shownPart">The part kept for a long sentence, or null.</param>
    /// <param name="spans">Where the HIGHLIGHT words are in the whole sentence.</param>
    public static (string Text, IReadOnlyList<(int Start, int Length)> Spans) Shown(
        string sentence, string? shownPart, IReadOnlyList<(int Start, int Length)> spans)
    {
        if (shownPart is null) return (sentence, spans);
        // The part is a piece of the sentence, with "…" where it was cut: find the piece that holds the words.
        foreach (var lead in shownPart.StartsWith('…') ? new[] { 1, 0 } : [0])
        foreach (var tail in shownPart.EndsWith('…') ? new[] { 1, 0 } : [0])
        {
            if (lead + tail > shownPart.Length) continue;
            var piece = shownPart[lead..^tail];
            for (var at = sentence.IndexOf(piece, StringComparison.Ordinal); at >= 0; at = sentence.IndexOf(piece, at + 1, StringComparison.Ordinal))
            {
                if (spans.All(span => span.Start >= at && span.Start + span.Length <= at + piece.Length))
                    return (shownPart, [.. spans.Select(span => (span.Start - at + lead, span.Length))]);
            }
        }
        // Not a piece of this sentence (it never happens): the sentence is shown whole.
        return (sentence, spans);
    }

    /// <summary>The clauses of a sentence, as [start, end) places that follow one another and cover it.</summary>
    private static List<(int Start, int End)> ClausesOf(string sentence)
    {
        var clauses = new List<(int Start, int End)>();
        var start = 0;
        for (var i = 0; i < sentence.Length - 1; i++)
        {
            var c = sentence[i];
            var spaceAfter = char.IsWhiteSpace(sentence[i + 1]);
            var endsClause = c is ',' or ';' or ':' ? spaceAfter
                : c is '—' or '–' || (c == '-' && spaceAfter && i > 0 && char.IsWhiteSpace(sentence[i - 1]));
            if (!endsClause) continue;
            clauses.Add((start, i + 1));
            start = i + 1;
        }
        clauses.Add((start, sentence.Length));
        return clauses;
    }

    /// <summary>How many words a text has: the pieces between spaces.</summary>
    private static int WordsIn(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>Whether any of these places in a sentence shares a character with any of those.</summary>
    public static bool Overlap(IEnumerable<(int Start, int Length)> these, IReadOnlyList<(int Start, int Length)> those) =>
        these.Any(a => those.Any(b => a.Start < b.Start + b.Length && b.Start < a.Start + a.Length));

    /// <summary>The spans as the Notebook stores them: "[[33,6],[43,4]]".</summary>
    public static string SpansAsText(IEnumerable<(int Start, int Length)> spans) =>
        JsonSerializer.Serialize(spans.Select(span => new[] { span.Start, span.Length }));

    public static IReadOnlyList<(int Start, int Length)> SpansFromText(string text) =>
        [.. JsonSerializer.Deserialize<int[][]>(text)!.Select(span => (span[0], span[1]))];

    /// <summary>Every place where these words stand in the text as whole words, whatever their case.</summary>
    private static List<int> PlacesOf(string text, string words)
    {
        var places = new List<int>();
        for (var at = text.IndexOf(words, StringComparison.OrdinalIgnoreCase);
             at >= 0;
             at = text.IndexOf(words, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            var end = at + words.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end])))
                places.Add(at);
        }
        return places;
    }
}
