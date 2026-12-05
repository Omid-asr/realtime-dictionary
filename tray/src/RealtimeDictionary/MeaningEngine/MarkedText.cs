using System.Text;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>Text in which the model marked words [[like this]].</summary>
public static class MarkedText
{
    private const string Open = "[[";
    private const string Close = "]]";

    /// <summary>
    /// The text without its marks, and where the marked words are in it as [start, length]
    /// pairs: "The bank [[turned]] her [[down]]." gives "The bank turned her down." with
    /// the places of "turned" and "down". A mark without its other half is taken out.
    /// </summary>
    public static (string Text, IReadOnlyList<(int Start, int Length)> Spans) Read(string marked)
    {
        var text = new StringBuilder();
        var spans = new List<(int Start, int Length)>();
        var at = 0;
        while (at < marked.Length)
        {
            var open = marked.IndexOf(Open, at, StringComparison.Ordinal);
            var close = open < 0 ? -1 : marked.IndexOf(Close, open + Open.Length, StringComparison.Ordinal);
            if (close < 0) break;
            text.Append(WithoutMarks(marked[at..open]));
            var words = WithoutMarks(marked[(open + Open.Length)..close]);
            if (words.Length > 0) spans.Add((text.Length, words.Length));
            text.Append(words);
            at = close + Close.Length;
        }
        text.Append(WithoutMarks(marked[at..]));
        return (text.ToString(), spans);
    }

    private static string WithoutMarks(string text) => text.Replace(Open, "").Replace(Close, "");
}
