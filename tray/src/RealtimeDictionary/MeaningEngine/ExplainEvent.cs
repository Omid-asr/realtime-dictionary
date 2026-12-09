using System.Text.Json.Serialization;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// One event of the reply to Explain, to More, to Another meaning or to Translate, sent to the
/// extension as one line of JSON. A reply is a start event, the answer's labelled lines as they arrive, then an
/// end event; or a notice saying why no answer came. A restart event between the lines
/// says that the lines before it are void. A Translation is one line, in pieces, and its end is never saved.
/// </summary>
public sealed record ExplainEvent
{
    public const string KeyMissing = "key-missing";
    public const string KeyRejected = "key-rejected";
    public const string Failed = "failed";

    /// <summary>The reader paused the app: no Lookup starts, and nothing is asked of a saved one.</summary>
    public const string Paused = "paused";

    /// <summary>The reader turned the dictionary off on the page's website: nothing starts there, and nothing is asked.</summary>
    public const string SiteOff = "site-off";

    /// <summary>The month's cost reached the app's own stop ($20): nothing is asked of any model until the next month.</summary>
    public const string MonthLimit = "month-limit";

    /// <summary>Anthropic refused the call: the account's or the workspace's monthly spend limit is reached.</summary>
    public const string SpendLimit = "spend-limit";

    /// <summary>Anthropic's servers could not be reached: most likely this PC is not on the internet.</summary>
    public const string Offline = "offline";

    /// <summary>
    /// The selected text is more than one Translation takes: more than <see cref="TranslateRequest.MaxWords"/>
    /// words, and nothing is asked; or the Translation reached the most tokens its answer may use, and lost its end.
    /// </summary>
    public const string TooLong = "too-long";

    /// <summary>
    /// A Ctrl+click on text selected in a Windows reading app, whose copy brought no text: the
    /// reading app refused it (a locked PDF), or it brought only a picture (a scanned page). The
    /// line says to hold Ctrl and drag a box round the text. Nothing is asked.
    /// </summary>
    public const string CantBeCopied = "cant-be-copied";

    /// <summary>A box the reader dragged round text in a Windows reading app, in which no text could be read. Nothing is asked.</summary>
    public const string NoTextInBox = "no-text-in-box";

    public required string Type { get; init; }

    /// <summary>On start: whether this Lookup is a repeat, answered from the Notebook.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Repeat { get; init; }

    /// <summary>
    /// On start: the Explanation Language the answer is in. The panel speaks it, whatever
    /// its own copy of the settings says: that copy can be a moment behind a change.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; init; }

    /// <summary>On a line: its label, exactly as the model writes it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    /// <summary>On a line: the text to add to what has already arrived under this label.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    /// <summary>
    /// Where the Expression's words are, as [start, length] pairs. On the HIGHLIGHT line:
    /// in the sentence as it was sent; the extension lights these places up in the page.
    /// On the EXAMPLE line: in the line's own text; the panel lights them up there.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int[][]? Spans { get; init; }

    /// <summary>On the KIND line: the kind in the Explanation Language, as the panel shows it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Shown { get; init; }

    /// <summary>
    /// On end: whether the Notebook has what the reply was about: the Lookup, the More
    /// asked for, or the Lookup that another meaning was asked of.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Saved { get; init; }

    /// <summary>
    /// On end: the id that the links under the answer ask by. The saved Lookup's; or, for
    /// a name, which is not saved, the id it is remembered by until the tray app closes.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LookupId { get; init; }

    /// <summary>On a notice: why no answer came.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; init; }

    public static ExplainEvent Start(bool repeat, string language) => new() { Type = "start", Repeat = repeat, Language = language };
    public static ExplainEvent Line(string label, string text) => new() { Type = "line", Label = label, Text = text };
    public static ExplainEvent Restart() => new() { Type = "restart" };
    public static ExplainEvent End(Guid? savedAs) => new() { Type = "end", Saved = savedAs is not null, LookupId = savedAs };

    /// <summary>The end of an answer that is not saved; a name's is remembered by an id.</summary>
    public static ExplainEvent EndNotSaved(Guid? rememberedAs) => new() { Type = "end", Saved = false, LookupId = rememberedAs };
    public static ExplainEvent Notice(string kind) => new() { Type = "notice", Kind = kind };

    /// <summary>A reply that is one notice and nothing else: to what is asked while the app is paused, of a site turned off, or of a Lookup no longer there.</summary>
    public static async IAsyncEnumerable<ExplainEvent> NoticeReply(string kind)
    {
        yield return Notice(kind);
        await Task.CompletedTask;
    }
}
