using RealtimeDictionary.Storage;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// What the extension sends for a Translation: the text the reader selected, and where it
/// was read. Nothing of it is saved; the page's address says only whether anything may start
/// there. The tray app's own reading side asks for one too, for text selected in a Windows
/// reading app.
/// </summary>
public sealed record TranslateRequest
{
    /// <summary>The most words one Translation takes: a few pages.</summary>
    public const int MaxWords = 1500;

    /// <summary>
    /// The most characters one Translation takes: 1,500 long English words. It keeps a text
    /// with few spaces (a long address, code) from making a call as long as a book.
    /// </summary>
    public const int MaxCharacters = 15_000;

    /// <summary>The longest page title the model is given.</summary>
    private const int MaxTitleLength = 300;

    /// <summary>The selected text, as the page gave it.</summary>
    public string Text { get; init => field = value ?? ""; } = "";

    public string PageTitle { get; init => field = value ?? ""; } = "";

    /// <summary>The page's address: a web address, as for a Lookup.</summary>
    public string PageUrl { get; init => field = value ?? ""; } = "";

    public string Site { get; init => field = value ?? ""; } = "";

    /// <summary>The browser the page was read in: Chrome or Edge.</summary>
    public string Browser { get; init => field = value ?? ""; } = "";

    /// <summary>
    /// Where it was read when that was a Windows reading app, not a web page: then the page's
    /// fields are empty but its title, which is the book's or the document's. Only the tray
    /// app's own reading side sets it; the extension's door never reads it, as for a Lookup
    /// (<see cref="ExplainRequest.ReadingApp"/>).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public InReadingApp? ReadingApp { get; init; }

    /// <summary>The page around the extension isn't trusted, so nothing is acted on unchecked.</summary>
    public bool IsValid =>
        Text.Trim().Length > 0
        && (ReadingApp is { } app
            ? app.Name.Length > 0
            : ExplainRequest.Browsers.Contains(Browser) && ReadingSourceAddress.Of(PageUrl) is not null);

    /// <summary>Whether the text is more than one Translation takes: it gets a notice, and no call.</summary>
    public bool IsTooLong =>
        Text.Length > MaxCharacters
        || Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > MaxWords;

    /// <summary>The text as the model gets it: without the spaces around it, its line ends as "\n".</summary>
    public string TextToTranslate => Text.Trim().ReplaceLineEndings("\n");

    /// <summary>The page's title as the model gets it: trimmed, and cut short when it is long.</summary>
    public string ShortTitle => PageTitle.Trim() is { Length: > MaxTitleLength } title ? title[..MaxTitleLength] : PageTitle.Trim();
}
