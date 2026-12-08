using RealtimeDictionary.Storage;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// What the extension sends to start a Lookup: the word the reader pointed at, the
/// sentence it sits in, a little text around the sentence, and where it was read.
/// </summary>
public sealed record ExplainRequest
{
    public const int MaxSentenceLength = 4000;

    /// <summary>The browsers the extension runs in, as it names them.</summary>
    public static readonly IReadOnlyList<string> Browsers = ["Chrome", "Edge"];
    private static readonly string[] Triggers = ["ctrl-click", "double-click", "dictionary-mode"];

    /// <summary>The word pointed at, exactly as it appears in the sentence.</summary>
    public string Word { get; init; } = "";

    /// <summary>Where the word starts in the sentence, counted in characters from 0.</summary>
    public int WordStart { get; init; }

    public string Sentence { get; init; } = "";
    public string Before { get; init => field = value ?? ""; } = "";
    public string After { get; init => field = value ?? ""; } = "";
    public string PageTitle { get; init => field = value ?? ""; } = "";

    /// <summary>The page's address. It names the Lookup's Reading Source, so it must be a web address.</summary>
    public string PageUrl { get; init => field = value ?? ""; } = "";

    public string Site { get; init => field = value ?? ""; } = "";

    /// <summary>The browser the page was read in: Chrome or Edge.</summary>
    public string Browser { get; init => field = value ?? ""; } = "";

    /// <summary>What started the Lookup: ctrl-click, double-click or dictionary-mode.</summary>
    public string Trigger { get; init => field = value ?? ""; } = "";

    /// <summary>
    /// Where it was read when that was a Windows reading app, not a web page: then the page's
    /// fields above are empty. Only the tray app's own reading side sets it; the extension's
    /// door never reads it, so a request from the extension is always of a web page.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public InReadingApp? ReadingApp { get; init; }

    /// <summary>The page around the extension isn't trusted, so nothing is acted on unchecked.</summary>
    public bool IsValid =>
        Word is { Length: > 0 }
        && Sentence is { Length: <= MaxSentenceLength }
        && WordStart >= 0
        && WordStart <= Sentence.Length - Word.Length
        && string.CompareOrdinal(Sentence, WordStart, Word, 0, Word.Length) == 0
        && Triggers.Contains(Trigger)
        && (ReadingApp is { } app
            ? app.Name.Length > 0
            : Browsers.Contains(Browser) && ReadingSourceAddress.Of(PageUrl) is not null);

    /// <summary>The sentence with the pointed word marked [[like this]], as the instructions expect.</summary>
    public string MarkedSentence =>
        $"{Sentence[..WordStart]}[[{Word}]]{Sentence[(WordStart + Word.Length)..]}";
}

/// <summary>A Windows reading app as where a word was read.</summary>
/// <param name="Name">The reading app's display name, such as "Foxit": what the Lookup keeps as its reading app.</param>
/// <param name="Title">The title of the book or document it showed, which names the Lookup's Reading Source; null when it gave none.</param>
public sealed record InReadingApp(string Name, string? Title);
