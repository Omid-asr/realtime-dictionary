using System.Text;

namespace RealtimeDictionary.Storage;

/// <summary>
/// How the Notebook's search box finds a Lookup: every word typed must be in its Expression,
/// its sentence or the Persian of its answer, whatever the case, the kind of quote, or the
/// way the Persian was typed (a half-space or a space, an Arabic ye or kaf, the short vowel marks).
/// </summary>
public static class NotebookSearch
{
    /// <summary>
    /// The words of the last search, as they are compared: a page asks the same of thousands
    /// of Lookups. Replaced whole, so a list asked for at the same time never reads one
    /// search's text with another's words.
    /// </summary>
    private static SearchWords _last = new("", []);

    private sealed record SearchWords(string Search, string[] Words);

    /// <summary>Whether the search has anything to look for.</summary>
    public static bool IsEmpty(string? search) => WordsOf(search ?? "").Length == 0;

    /// <summary>Whether a saved Lookup holds every word of the search.</summary>
    /// <param name="answerLines">The answer on show, as the Notebook stores it: its meaning and equivalents are searched.</param>
    public static bool Finds(string search, string expression, string dictionaryForm, string sentence, string answerLines)
    {
        var within = Comparable($"{expression} {dictionaryForm} {sentence} {LineOf(answerLines, "MEANING")} {LineOf(answerLines, "EQUIVALENTS")}");
        return WordsOf(search).All(word => within.Contains(word, StringComparison.Ordinal));
    }

    private static string[] WordsOf(string search)
    {
        var last = _last;
        if (last.Search == search) return last.Words;
        var words = Comparable(search).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _last = new(search, words);
        return words;
    }

    /// <summary>The text of one labelled line of an answer as the Notebook stores it ("LABEL: text" per line), or "".</summary>
    private static string LineOf(string lines, string label)
    {
        var start = lines.StartsWith(label + ": ", StringComparison.Ordinal) ? 0
            : lines.IndexOf($"\n{label}: ", StringComparison.Ordinal) is var at and >= 0 ? at + 1 : -1;
        if (start < 0) return "";
        start += label.Length + 2;
        var end = lines.IndexOf('\n', start);
        return lines[start..(end < 0 ? lines.Length : end)];
    }

    /// <summary>The text as the search compares it.</summary>
    private static string Comparable(string text)
    {
        var comparable = new StringBuilder(text.Length);
        foreach (var c in SentenceText.UniformQuotes(text).ToLowerInvariant())
        {
            switch (c)
            {
                case '‌' or '‍':                                      // the half-space
                case var space when char.IsWhiteSpace(space):
                    comparable.Append(' ');
                    break;
                case 'ي' or 'ى':                                                // the Arabic ye
                    comparable.Append('ی');
                    break;
                case 'ك':                                                       // the Arabic kaf
                    comparable.Append('ک');
                    break;
                case (>= 'ً' and <= 'ٟ') or 'ٰ' or 'ـ':     // short vowel marks, and the stretch
                    break;
                default:
                    comparable.Append(c);
                    break;
            }
        }
        return comparable.ToString();
    }
}
