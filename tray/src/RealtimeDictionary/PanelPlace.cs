using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// Where the reader left the panel by dragging it, in a browser window: by the side edge it
/// was nearer to, how far from that edge and how far from the top, in the page's pixels.
/// </summary>
/// <param name="Side">"left" or "right".</param>
/// <param name="Inset">Null when it wasn't given, which makes this no place; never 0 by default.</param>
/// <param name="Top">Null when it wasn't given, as <paramref name="Inset"/>.</param>
public sealed record PanelPosition(string? Side, double? Inset, double? Top)
{
    /// <summary>Farther than any screen reaches.</summary>
    private const double Farthest = 100_000;

    /// <summary>
    /// Whether this names a place in a window: a side, and two distances a window can have.
    /// The extension checks it the same way (asPanelPosition, in tray-client.js and on the pages).
    /// </summary>
    [JsonIgnore]
    public bool IsPlace => Side is "left" or "right" && IsDistance(Inset) && IsDistance(Top);

    private static bool IsDistance(double? pixels) => pixels is { } given && double.IsFinite(given) && given is >= 0 and <= Farthest;
}

/// <summary>
/// Where the panel opens: where the reader last left it, or, when it was never dragged, its own
/// place by the paragraph clicked (the extension finds that one, and the panel's page does in
/// the reading apps). Kept apart for the pages and for the Windows reading apps, as a reader
/// may want it by the side of a browser window and elsewhere on the screen by a PDF: a drag in
/// one never moves the other. Both are kept in the Notebook as settings of this PC, whose
/// screen they belong to. "Put the panel back" forgets both, and the panel finds its own place
/// again.
/// </summary>
/// <remarks>Read from the Notebook once and then kept here, as the switches are.</remarks>
public sealed class PanelPlace
{
    private const string Setting = "panel-position";
    private const string ReadingAppsSetting = "reading-apps-panel-place";

    /// <summary>Farther than any screen reaches, either way from the main monitor's top left.</summary>
    private const int FarthestOnScreen = 100_000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Notebook _notebook;
    private readonly Lock _oneAtATime = new();
    private volatile PanelPosition? _now;
    private volatile StrongBox<ScreenPoint>? _inReadingApps;

    public PanelPlace(Notebook notebook)
    {
        _notebook = notebook;
        _now = Read(notebook.Setting(Setting));
        _inReadingApps = ReadOnScreen(notebook.Setting(ReadingAppsSetting)) is { } place ? new(place) : null;
    }

    /// <summary>Where the reader left the panel on the pages; null when the panel finds its own place.</summary>
    public PanelPosition? Now => _now;

    /// <summary>Where the reader left the panel in the reading apps: its top left, in the screen's pixels; null when it finds its own place.</summary>
    public ScreenPoint? InReadingApps => _inReadingApps?.Value;

    /// <summary>Whether the reader has left the panel anywhere, which "Put the panel back" would forget.</summary>
    public bool IsMoved => _now is not null || _inReadingApps is not null;

    /// <summary>Raised after either place changed, on the thread that changed it.</summary>
    public event Action? Changed;

    /// <summary>
    /// Keeps where the reader left the panel on a page. What is no place in a window is let go,
    /// so that a change waiting in the extension with it is never stuck.
    /// </summary>
    public void Keep(PanelPosition? position)
    {
        if (position is { IsPlace: true }) Change(() => ChangeOnPages(position));
    }

    /// <summary>Keeps where the reader left the panel in a reading app: its top left on the screen.</summary>
    public void KeepInReadingApps(ScreenPoint topLeft)
    {
        if (IsOnScreen(topLeft)) Change(() => ChangeInReadingApps(topLeft));
    }

    /// <summary>"Put the panel back": the next panel, on a page or in a reading app, finds its own place again.</summary>
    public void PutBack() => Change(() => ChangeOnPages(null) | ChangeInReadingApps(null));

    /// <summary>Makes a change, one at a time, and tells of it once it is made; the change says whether it changed anything.</summary>
    private void Change(Func<bool> change)
    {
        bool changed;
        lock (_oneAtATime) changed = change();
        if (changed) Changed?.Invoke();
    }

    private bool ChangeOnPages(PanelPosition? after)
    {
        if (after == _now) return false;
        if (after is null) _notebook.ForgetSetting(Setting);
        else _notebook.SaveSetting(Setting, JsonSerializer.Serialize(after, Json));
        _now = after;
        return true;
    }

    private bool ChangeInReadingApps(ScreenPoint? after)
    {
        if (after == InReadingApps) return false;
        if (after is not { } place) _notebook.ForgetSetting(ReadingAppsSetting);
        else _notebook.SaveSetting(ReadingAppsSetting, JsonSerializer.Serialize(new OnScreen(place.X, place.Y), Json));
        _inReadingApps = after is { } kept ? new(kept) : null;
        return true;
    }

    /// <summary>The place on the pages the Notebook has; null when it has none, or none that reads as a place.</summary>
    private static PanelPosition? Read(string? saved)
    {
        if (saved is null) return null;
        try
        {
            return JsonSerializer.Deserialize<PanelPosition>(saved, Json) is { IsPlace: true } position ? position : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The place in the reading apps the Notebook has; null when it has none, or none on any screen.</summary>
    private static ScreenPoint? ReadOnScreen(string? saved)
    {
        if (saved is null) return null;
        try
        {
            return JsonSerializer.Deserialize<OnScreen>(saved, Json) is { Left: { } left, Top: { } top } && new ScreenPoint(left, top) is var place && IsOnScreen(place)
                ? place
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsOnScreen(ScreenPoint place) => Math.Abs(place.X) <= FarthestOnScreen && Math.Abs(place.Y) <= FarthestOnScreen;

    /// <summary>The panel's top left in the reading apps as the Notebook keeps it, in the screen's pixels.</summary>
    private sealed record OnScreen(int? Left, int? Top);
}
