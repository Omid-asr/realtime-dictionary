using System.Text.RegularExpressions;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Mends the words Windows' text recognition misreads in printed text: a word the spell checker
/// doesn't know is tried with the letters text recognition is known to confuse put right ("l"
/// read for "r", "nn" for "rm", "m" for "in" …), one or two at a time, and the first try the
/// spell checker knows is taken. A word with no such try is kept as it was read: a name, a
/// foreign word, or a misread with no known cure.
/// </summary>
/// <remarks>
/// Seen on the test book: Acrobat's tightly set Times read as "Gennan" (German), "uncoulteous"
/// and "uncoufieous" (uncourteous), "palt" (part), "trom" (from), "gumeas" (guineas), "attentiom"
/// (attention), at every enlargement or all but one, so reading again at another size doesn't
/// cure them.
/// </remarks>
public static class Misreads
{
    /// <summary>What text recognition read, and what was printed, most common first.</summary>
    private static readonly (string Read, string Printed)[] Confusions =
    [
        ("l", "r"), ("nn", "rm"), ("m", "n"), ("m", "in"), ("f", "r"), ("n", "r"), ("t", "r"), ("t", "f"),
        ("rn", "m"), ("m", "rn"), ("nun", "mm"), ("m", "ru"), ("nt", "ru"), ("n", "rr"), ("n", "rt"), ("fi", "rt"),
        ("n", "ri"), ("iv", "w"), ("cl", "d"), ("n", "m"), ("ii", "u"), ("c", "e"), ("e", "c"),
    ];

    /// <summary>How many tries a word gets at most: a long word with many confusable letters has many.</summary>
    private const int MostTries = 400;

    /// <summary>A word: letters, with apostrophes and hyphens inside it.</summary>
    private static readonly Regex Word = new(@"\p{L}+(?:['’-]\p{L}+)*", RegexOptions.CultureInvariant);

    /// <summary>The text of a word as read, its misread words put right where the spell checker knows a cure.</summary>
    public static string Mend(string read, Func<string, bool> knows) =>
        Word.Replace(read, word => MendWord(word.Value, knows));

    /// <summary>Whether the spell checker knows every word of a text as read.</summary>
    public static bool AllKnown(string read, Func<string, bool> knows) =>
        Word.Matches(read).All(word => knows(word.Value));

    private static string MendWord(string word, Func<string, bool> knows)
    {
        // Too short to tell a misread from another word; capitals alone are a name or an abbreviation.
        if (word.Length < 3 || word.All(c => !char.IsLower(c)) || knows(word)) return word;

        var tries = 0;
        var once = new List<string>();
        foreach (var tried in Tries(word))
        {
            if (knows(tried)) return tried;
            once.Add(tried);
            if (++tries >= MostTries) return word;
        }
        foreach (var first in once)
        {
            foreach (var tried in Tries(first))
            {
                if (tried != word && knows(tried)) return tried;
                if (++tries >= MostTries) return word;
            }
        }
        return word;
    }

    /// <summary>The word with one confusion put right, each confusion in turn, left to right.</summary>
    private static IEnumerable<string> Tries(string word)
    {
        foreach (var (read, printed) in Confusions)
        {
            for (var at = word.IndexOf(read, StringComparison.Ordinal); at >= 0; at = word.IndexOf(read, at + 1, StringComparison.Ordinal))
                yield return string.Concat(word.AsSpan(0, at), printed, word.AsSpan(at + read.Length));
        }
    }
}
