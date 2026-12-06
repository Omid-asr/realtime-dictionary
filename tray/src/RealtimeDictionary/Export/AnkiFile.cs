using System.Text;
using System.Text.RegularExpressions;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary.Export;

/// <summary>
/// The file Anki imports directly: tab-separated text with Anki's header lines (Anki 2.1.54
/// and later), one note of Anki's basic kind per Lookup, in a deck of its own. Each note's id
/// in Anki is the Lookup's id, so a file imported twice makes no second card: Anki finds the
/// note it already has and updates it in place.
/// </summary>
public static partial class AnkiFile
{
    /// <summary>The deck the cards go in; Anki makes it on the first import.</summary>
    public const string Deck = "دیکشنری";

    /// <summary>The name General goes by in what the reader takes out, as in the app's windows.</summary>
    public const string GeneralName = "عمومی";

    /// <summary>
    /// Anki's header lines: tabs between the columns, HTML in the fields, the basic kind of
    /// note (Anki takes its usual kind when its basic one has another name), and which columns
    /// hold the note's id and its deck. The two other columns are the card's two sides.
    /// </summary>
    private const string Header = "#separator:tab\n#html:true\n#notetype:Basic\n#guid column:1\n#deck column:2\n";

    /// <summary>
    /// The file's text. Front: the sentence with the Expression in bold. Back: the
    /// pronunciation, the Expression, the meaning, the Persian equivalents and the Reading Source.
    /// </summary>
    public static string Text(IEnumerable<AnkiCard> cards)
    {
        var text = new StringBuilder(Header);
        foreach (var card in cards)
            text.Append(card.Row.LookupId.ToString("D")).Append('\t')
                .Append(Deck).Append('\t')
                .Append(Front(card)).Append('\t')
                .Append(Back(card)).Append('\n');
        return text.ToString();
    }

    private static string Front(AnkiCard card)
    {
        var (sentence, bold) = (card.Row.Sentence, card.Row.Bold);
        var front = new StringBuilder("<div dir=\"ltr\">");
        var from = 0;
        foreach (var (start, length) in bold.OrderBy(span => span.Start))
        {
            if (start < from) continue;   // inside the bold stretch before it
            front.Append(Html(sentence[from..start])).Append("<b>").Append(Html(sentence.Substring(start, length))).Append("</b>");
            from = start + length;
        }
        return front.Append(Html(sentence[from..])).Append("</div>").ToString();
    }

    private static string Back(AnkiCard card)
    {
        var back = new StringBuilder();
        if (card.Answer.Line("PRONUNCIATION") is { Length: > 0 } pronunciation) back.Append(Line(pronunciation, "ltr"));
        back.Append("<div dir=\"ltr\"><b>").Append(Html(card.Row.Expression)).Append("</b></div>");
        back.Append(Line(card.Answer.Line("MEANING"), Direction(card.Answer.Line("MEANING"))));
        if (card.Answer.Line("EQUIVALENTS") is { Length: > 0 } equivalents) back.Append(Line(equivalents, "rtl"));
        var source = card.Row.Source;
        var named = source.General ? GeneralName
            : source.Website is { } website && website != source.Name ? $"{source.Name} · {website}" : source.Name;
        back.Append("<div dir=\"auto\" style=\"font-size: small; color: gray\">").Append(Html(named)).Append("</div>");
        return back.ToString();
    }

    private static string Line(string text, string direction) => $"<div dir=\"{direction}\">{Html(text)}</div>";

    /// <summary>A line with Persian letters in it reads right to left.</summary>
    private static string Direction(string text) => PersianLetter().IsMatch(text) ? "rtl" : "ltr";

    [GeneratedRegex(@"\p{IsArabic}")]
    private static partial Regex PersianLetter();

    /// <summary>
    /// Text as it goes in a field: with HTML's own characters written as HTML writes them, and
    /// no tab or line break, which would end the field or the note.
    /// </summary>
    private static string Html(string text) => text
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;")
        .Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
}
