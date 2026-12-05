using System.Text.Json;

namespace RealtimeDictionary.Storage;

/// <summary>
/// How a sentence is compared with the sentences already in the Notebook, and where in
/// it an Expression's words are.
/// </summary>
public static class SentenceText
{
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
