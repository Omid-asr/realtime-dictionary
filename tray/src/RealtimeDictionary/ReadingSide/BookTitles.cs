using System.Text.RegularExpressions;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// The title of the book or document a reading app shows: the name its Lookups are saved
/// under. The tried reading apps put it in their window titles beside their own name, which
/// is taken off, except the Kindle app, whose window title is only "Kindle": there UI
/// Automation names the book. Another reading app's window title is a title only where it
/// plainly is "&lt;title&gt; - &lt;app&gt;".
/// </summary>
public static partial class BookTitles
{
    /// <summary>
    /// The title of the book or document a reading app's window shows; null when it gives none.
    /// It may take a moment (the Kindle app is asked through UI Automation): never on the hooks' thread.
    /// </summary>
    public static string? Of(IDesktop desktop, nint window, ReadingApp app) => NamedByUiAutomation(app)
        ? desktop.DocumentNameOf(window)?.Trim() is { Length: > 0 } book ? book : null
        : FromWindowTitle(app, desktop.WindowTitleOf(window));

    /// <summary>Whether a reading app names its book only to UI Automation, not in its window title: the Kindle app.</summary>
    private static bool NamedByUiAutomation(ReadingApp app) => app.ProgramFile.Equals("Kindle.exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>The title in a reading app's window title, without the app's own part; null when it holds none.</summary>
    public static string? FromWindowTitle(ReadingApp app, string? windowTitle)
    {
        if (windowTitle is null || NamedByUiAutomation(app)) return null;
        var title = app.ProgramFile.ToLowerInvariant() switch
        {
            "acrobat.exe" or "acrord32.exe" => Matched(AcrobatTitle(), windowTitle),
            "foxitpdfreader.exe" => Matched(FoxitTitle(), windowTitle),
            "thorium.exe" => Matched(ThoriumTitle(), windowTitle),
            "winword.exe" => Matched(WordTitle(), windowTitle) is { } document ? WordMarks().Replace(document, "") : null,
            _ => BeforeTheAppsName(app, windowTitle),
        };
        return title?.Trim() is { Length: > 0 } trimmed ? trimmed : null;
    }

    /// <summary>"&lt;title&gt; - &lt;app&gt;": the part after the last " - " is the program's name, or the name the reader sees.</summary>
    private static string? BeforeTheAppsName(ReadingApp app, string windowTitle)
    {
        var last = windowTitle.LastIndexOf(" - ", StringComparison.Ordinal);
        if (last < 0) return null;
        var named = windowTitle[(last + 3)..].Trim();
        return named.Equals(Path.GetFileNameWithoutExtension(app.ProgramFile), StringComparison.OrdinalIgnoreCase)
            || named.Equals(app.Name, StringComparison.OrdinalIgnoreCase)
            ? windowTitle[..last]
            : null;
    }

    private static string? Matched(Regex rule, string windowTitle) =>
        rule.Match(windowTitle) is { Success: true } found ? found.Groups["title"].Value : null;

    /// <summary>"&lt;title&gt; - Adobe Acrobat Reader (64-bit)", "&lt;title&gt; - Adobe Acrobat Pro" and the like.</summary>
    [GeneratedRegex(@"^(?<title>.+)\s+-\s+Adobe (?:Acrobat|Reader)(?:\s.*)?$")]
    private static partial Regex AcrobatTitle();

    /// <summary>"&lt;title&gt; - Foxit PDF Reader": the title of the tab on show.</summary>
    [GeneratedRegex(@"^(?<title>.+)\s+-\s+Foxit (?:PDF )?Reader$")]
    private static partial Regex FoxitTitle();

    /// <summary>"Thorium - &lt;title&gt;"; its library is only "Thorium".</summary>
    [GeneratedRegex(@"^Thorium\s+[-–]\s+(?<title>.+)$")]
    private static partial Regex ThoriumTitle();

    /// <summary>"&lt;document&gt; - Word".</summary>
    [GeneratedRegex(@"^(?<title>.+)\s+-\s+(?:Microsoft )?Word$")]
    private static partial Regex WordTitle();

    /// <summary>What Word adds after a document's name: "[Compatibility Mode]", "- Read-Only" and the like.</summary>
    [GeneratedRegex(@"(?:\s+(?:\[|\()(?:Compatibility Mode|Read-Only|Protected View|AutoRecovered|Repaired)(?:\]|\))|\s+-\s+(?:Compatibility Mode|Read-Only|Protected View|AutoRecovered|Repaired))+$",
        RegexOptions.IgnoreCase)]
    private static partial Regex WordMarks();
}
