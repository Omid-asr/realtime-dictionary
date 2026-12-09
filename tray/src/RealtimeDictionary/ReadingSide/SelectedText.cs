using System.Text.RegularExpressions;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Text the reader selected in a reading app, as it came (Word's selection, or a copy), made
/// ready for a Translation; whether it is more than one word, which makes it one; and whether
/// a copy holds the word clicked.
/// </summary>
public static partial class SelectedText
{
    /// <summary>
    /// Whether copied text holds a word read off the screen: its letters and digits, in order,
    /// among the copy's, case aside. What the two may differ in doesn't count: punctuation,
    /// hyphens and line ends, and a ligature the copy keeps as one character.
    /// </summary>
    public static bool Holds(string copied, string word)
    {
        var letters = LettersOf(word);
        return letters.Length == 0 || LettersOf(copied).Contains(letters, StringComparison.OrdinalIgnoreCase);
    }

    private static string LettersOf(string text) =>
        string.Concat(text.Normalize(System.Text.NormalizationForm.FormKC).Where(char.IsLetterOrDigit));

    /// <summary>
    /// Whether a selection is more than one word, as the extension counts it: pieces between
    /// spaces. One word, even with its comma, is a Lookup of that word.
    /// </summary>
    public static bool IsMoreThanOneWord(string text) =>
        text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > 1;

    /// <summary>
    /// Word's selection as plain text: Word ends a paragraph with "\r", a table's cell with "\a"
    /// and a line it breaks by hand with "\v"; each is a line end here. Its optional hyphen,
    /// shown only at a line's end, goes; its hyphen that never breaks is a hyphen.
    /// </summary>
    public static string FromWord(string selected) => selected
        .Replace('\r', '\n').Replace('\a', '\n').Replace('\v', '\n').Replace('\f', '\n')
        .Replace("\u001F", "").Replace('\u001E', '-');

    /// <summary>
    /// A copy from the Kindle app without the citation it adds to a copy: a last paragraph, after
    /// a blank line, that names the book's "Kindle Edition", as every such citation does. A page or
    /// a location alone ("(p. 12)", "Location 345") isn't enough: a reader's own last paragraph can
    /// hold one. A copy with no such paragraph is given back as it is.
    /// </summary>
    public static string WithoutKindleCitation(string copied)
    {
        var text = copied.ReplaceLineEndings("\n").TrimEnd();
        var blank = text.LastIndexOf("\n\n", StringComparison.Ordinal);
        if (blank < 0) return copied;
        return KindleCitation().IsMatch(text[(blank + 2)..]) ? text[..blank].TrimEnd() : copied;
    }

    [GeneratedRegex(@"\bKindle Edition\b", RegexOptions.IgnoreCase)]
    private static partial Regex KindleCitation();
}
