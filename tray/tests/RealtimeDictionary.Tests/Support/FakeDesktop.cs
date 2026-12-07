using System.Collections.Concurrent;
using System.Drawing;
using System.Text.Json;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// The Windows desktop as the reading side sees it, played by the test: windows of programs
/// standing at places on the screen, the pictures they show (fixtures taken from the real
/// reading apps), the hooks' events, and the panel, which records what it is sent.
/// </summary>
public sealed class FakeDesktop : IDesktop
{
    public const int LeftCtrl = 0xA2;

    private readonly List<FakeWindow> _windows = [];
    private IHookListener? _listener;
    private int _nextProcess = 4000;

    /// <summary>Every message sent to the panel's page, in order.</summary>
    public ConcurrentQueue<JsonElement> SentToPanel { get; } = new();

    /// <summary>Where the panel was shown, each time, by the window it stands beside.</summary>
    public ConcurrentQueue<ScreenRect> PanelShownBeside { get; } = new();

    public bool PanelShown { get; private set; }

    /// <summary>How many pictures of windows were taken.</summary>
    public int PicturesTaken => _picturesTaken;
    private int _picturesTaken;

    public bool AppsAreDark { get; set; }

    /// <summary>A window of a program, at a place on the screen, showing a fixture picture (its pixels from the window's top left).</summary>
    public FakeWindow AddWindow(string programFile, ScreenRect place, string? picture = null)
    {
        var window = new FakeWindow(_windows.Count + 100, _nextProcess++, programFile, place, picture);
        _windows.Insert(0, window);   // the newest window is in front
        return window;
    }

    /// <summary>A fixture picture from the tests' Pictures folder.</summary>
    public static string Picture(string name) => Path.Combine(AppContext.BaseDirectory, "Pictures", name);

    public HookAnswer Mouse(MouseAction action, int x, int y) => Listener.OnMouse(new MouseEvent(action, new ScreenPoint(x, y)));

    public HookAnswer Key(int key, bool down) => Listener.OnKey(new KeyEvent(key, down));

    /// <summary>The pointer moves over a point, as it does before any click there.</summary>
    public HookAnswer MoveTo(int x, int y) => Mouse(MouseAction.Move, x, y);

    /// <summary>Ctrl down, the left button pressed and let go at a point, and Ctrl up; what the hooks answered to the press and to the release.</summary>
    public (HookAnswer Press, HookAnswer Release) CtrlClick(int x, int y)
    {
        Key(LeftCtrl, down: true);
        var press = Mouse(MouseAction.LeftDown, x, y);
        var release = Mouse(MouseAction.LeftUp, x, y);
        Key(LeftCtrl, down: false);
        return (press, release);
    }

    /// <summary>A plain click: the left button pressed and let go.</summary>
    public (HookAnswer Press, HookAnswer Release) Click(int x, int y) =>
        (Mouse(MouseAction.LeftDown, x, y), Mouse(MouseAction.LeftUp, x, y));

    /// <summary>The reader does something in the panel's page.</summary>
    public void FromPanel(object message) => PanelMessage?.Invoke(JsonSerializer.Serialize(message));

    /// <summary>Waits for the first message to the panel that matches, already sent or still to come.</summary>
    public async Task<JsonElement> SentAsync(Func<JsonElement, bool> matches, TimeSpan? within = null)
    {
        var until = DateTime.UtcNow + (within ?? TimeSpan.FromSeconds(10));
        while (DateTime.UtcNow < until)
        {
            foreach (var message in SentToPanel)
                if (matches(message)) return message;
            await Task.Delay(20);
        }
        throw new TimeoutException("The panel was never sent such a message.");
    }

    /// <summary>The events of the reply sent to the panel for a Lookup, up to and with its end or notice.</summary>
    public async Task<List<JsonElement>> ReplyAsync(int id)
    {
        await SentAsync(m => IsReply(m, id) && m.GetProperty("event").GetProperty("type").GetString() is "end" or "notice");
        return [.. SentToPanel.Where(m => IsReply(m, id)).Select(m => m.GetProperty("event"))];

        static bool IsReply(JsonElement m, int id) => m.GetProperty("type").GetString() == "reply" && m.GetProperty("id").GetInt32() == id;
    }

    private IHookListener Listener => _listener ?? throw new InvalidOperationException("The hooks aren't started.");

    public void StartHooks(IHookListener listener) => _listener = listener;

    public void StopHooks() => _listener = null;

    public DesktopWindow? WindowAt(ScreenPoint point) =>
        _windows.FirstOrDefault(w => w.Place.Contains(point)) is { } window ? new DesktopWindow(window.Handle, window.ProcessId) : null;

    public string? ProgramFileOf(int processId) =>
        _windows.FirstOrDefault(w => w.ProcessId == processId) is { } window ? $@"C:\Programs\{window.ProgramFile}" : null;

    public ScreenRect? PlaceOf(nint window) => _windows.FirstOrDefault(w => w.Handle == window)?.Place;

    public ScreenPicture? PictureOf(nint window)
    {
        Interlocked.Increment(ref _picturesTaken);
        return _windows.FirstOrDefault(w => w.Handle == window) is { Picture: { } file } shown
            ? new ScreenPicture(new Bitmap(file), shown.Place)
            : null;
    }

    public void ShowPanel(ScreenRect readingWindow)
    {
        PanelShown = true;
        PanelShownBeside.Enqueue(readingWindow);
    }

    public void HidePanel() => PanelShown = false;

    public void SendToPanel(string message) => SentToPanel.Enqueue(JsonDocument.Parse(message).RootElement.Clone());

    public event Action<string>? PanelMessage;
}

/// <summary>A program's window on the fake desktop.</summary>
public sealed record FakeWindow(nint Handle, int ProcessId, string ProgramFile, ScreenRect Place, string? Picture);
