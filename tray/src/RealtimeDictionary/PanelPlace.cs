using System.Text.Json;
using System.Text.Json.Serialization;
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
/// Where the panel opens on the pages: where the reader last left it, or, when it was never
/// dragged, its own place by the paragraph clicked (the extension finds that one). Kept in the
/// Notebook as a setting of this PC, whose screen it belongs to. "Put the panel back" forgets
/// it, and the panel finds its own place again.
/// </summary>
/// <remarks>Read from the Notebook once and then kept here, as the switches are.</remarks>
public sealed class PanelPlace
{
    private const string Setting = "panel-position";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Notebook _notebook;
    private readonly Lock _oneAtATime = new();
    private volatile PanelPosition? _now;

    public PanelPlace(Notebook notebook)
    {
        _notebook = notebook;
        _now = Read(notebook.Setting(Setting));
    }

    /// <summary>Where the reader left the panel; null when the panel finds its own place.</summary>
    public PanelPosition? Now => _now;

    /// <summary>Raised after the place changed, on the thread that changed it.</summary>
    public event Action? Changed;

    /// <summary>
    /// Keeps where the reader left the panel. What is no place in a window is let go, so that a
    /// change waiting in the extension with it is never stuck.
    /// </summary>
    public void Keep(PanelPosition? position)
    {
        if (position is { IsPlace: true }) Change(position);
    }

    /// <summary>"Put the panel back": the next panel finds its own place again.</summary>
    public void PutBack() => Change(null);

    private void Change(PanelPosition? after)
    {
        bool changed;
        lock (_oneAtATime)
        {
            changed = after != _now;
            if (changed)
            {
                if (after is null) _notebook.ForgetSetting(Setting);
                else _notebook.SaveSetting(Setting, JsonSerializer.Serialize(after, Json));
                _now = after;
            }
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>The place the Notebook has; null when it has none, or none that reads as a place.</summary>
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
}
