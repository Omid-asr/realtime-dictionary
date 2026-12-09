using System.Collections.Concurrent;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text.Json;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// The Windows desktop as the reading side sees it, played by the test: windows of programs
/// standing at places on the screen, the pictures they show (fixtures taken from the real
/// reading apps), the hooks' events, each at the time the test's clock says, and the panel,
/// which records what it is sent.
/// </summary>
public sealed class FakeDesktop(TimeProvider clock) : IDesktop
{
    public const int LeftCtrl = 0xA2, LeftShift = 0xA0, LeftAlt = 0xA4, LeftWindows = 0x5B, Esc = 0x1B, DownArrow = 0x28;

    private readonly List<FakeWindow> _windows = [];

    /// <summary>The keys down now, and the mouse's buttons (1, 2 and 4), as Windows counts them: only what the hooks let through.</summary>
    private readonly HashSet<int> _keysDown = [];
    private IHookListener? _listener;
    private int _nextProcess = 4000;
    private nint _nextHandle = 100;

    /// <summary>Every message sent to the panel's page, in order.</summary>
    public ConcurrentQueue<JsonElement> SentToPanel { get; } = new();

    /// <summary>Where the panel stands now; null while it is hidden.</summary>
    public ScreenRect? PanelAt => _panel?.Value;
    private volatile StrongBox<ScreenRect>? _panel;

    public bool PanelShown => _panel is not null;

    /// <summary>The monitors: by default one of 2560 by 1440 at 100%, its taskbar 40 pixels high.</summary>
    public IReadOnlyList<DesktopMonitor> Monitors { get; set; } = [new DesktopMonitor(new ScreenRect(0, 0, 2560, 1400), 1)];

    /// <summary>How many pictures of windows were taken.</summary>
    public int PicturesTaken => _picturesTaken;
    private int _picturesTaken;

    public bool AppsAreDark { get; set; }

    /// <summary>As Windows has it unless the reader changes it: half a second.</summary>
    public TimeSpan DoubleClickTime { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>As Windows has it unless changed: two pixels either way.</summary>
    public (int X, int Y) DoubleClickDistance { get; set; } = (2, 2);

    /// <summary>
    /// A window of a program, at a place on the screen, showing a fixture picture (its pixels from
    /// the window's top left). A place of another size than the picture is a window Windows
    /// stretches (or shrinks) to fill it: its picture comes back at the program's own size, as
    /// Windows gives it.
    /// </summary>
    /// <param name="processId">The process of another window, for a second window of the same program; by default a process of its own.</param>
    /// <param name="title">The window's title; null for none.</param>
    /// <param name="documentName">The name UI Automation gives the window's Document element; null when it has none.</param>
    /// <param name="asAdministrator">Whether its program runs as administrator, with more rights than the app.</param>
    /// <param name="document">The document it shows, as UI Automation's text pattern gives it (Word's); null for none.</param>
    /// <param name="copies">What a Ctrl+C in it puts on the clipboard; null when its program copies nothing (a locked PDF).</param>
    /// <param name="copiesInSteps">Whether its program writes a copy in steps, as Acrobat does: it empties the clipboard, and puts its copy there a moment later.</param>
    public FakeWindow AddWindow(
        string programFile, ScreenRect place, string? picture = null, int? processId = null, string? title = null, string? documentName = null,
        bool asAdministrator = false, FakeDocument? document = null, ClipboardContents? copies = null, bool copiesInSteps = false)
    {
        var window = new FakeWindow(_nextHandle++, processId ?? _nextProcess++, programFile, place, picture)
        {
            Title = title,
            DocumentName = documentName,
            AsAdministrator = asAdministrator,
            Document = document,
            Copies = copies,
            CopiesInSteps = copiesInSteps,
        };
        lock (_windows) _windows.Insert(0, window);   // the newest window is in front
        return window;
    }

    /// <summary>A window's title changes, as Foxit's does when the reader goes to another tab.</summary>
    public FakeWindow Retitled(FakeWindow window, string? title)
    {
        var retitled = window with { Title = title };
        lock (_windows) _windows[_windows.FindIndex(w => w.Handle == window.Handle)] = retitled;
        return retitled;
    }

    /// <summary>A window draws something else now, as a reading app does when the reader selects a word: its picture is another from now on.</summary>
    public FakeWindow Redrawn(FakeWindow window, string? picture)
    {
        var redrawn = window with { Picture = picture };
        lock (_windows) _windows[_windows.FindIndex(w => w.Handle == window.Handle)] = redrawn;
        return redrawn;
    }

    /// <summary>A window comes to the front, as when the reader clicks it or switches to it.</summary>
    public void ComesToTheFront(FakeWindow window)
    {
        lock (_windows)
        {
            _windows.Remove(window);
            _windows.Insert(0, window);
        }
        Changed(WindowChange.CameToFront, window);
    }

    public void Minimized(FakeWindow window) => Changed(WindowChange.Minimized, window);

    /// <summary>A window is moved or sized, or Windows only says it may have been: it stands at a place now, maybe where it stood.</summary>
    public FakeWindow Moved(FakeWindow window, ScreenRect to)
    {
        var moved = window with { Place = to };
        lock (_windows) _windows[_windows.FindIndex(w => w.Handle == window.Handle)] = moved;
        Changed(WindowChange.Moved, moved);
        return moved;
    }

    /// <summary>A window is closed: gone from the screen, and, as Windows tells it, of no process any more.</summary>
    public void Closed(FakeWindow window)
    {
        lock (_windows) _windows.Remove(window);
        Changed(WindowChange.Closed, window with { ProcessId = 0 });
    }

    private void Changed(WindowChange change, FakeWindow window) =>
        Listener.OnWindow(new WindowEvent(change, new DesktopWindow(window.Handle, window.ProcessId)));

    /// <summary>A fixture picture from the tests' Pictures folder.</summary>
    public static string Picture(string name) => Path.Combine(AppContext.BaseDirectory, "Pictures", name);

    /// <summary>When an event happens: now, by the test's clock.</summary>
    private TimeSpan Now => TimeSpan.FromTicks(clock.GetUtcNow().UtcTicks);

    public HookAnswer Mouse(MouseAction action, int x, int y)
    {
        var point = new ScreenPoint(x, y);
        var answer = Listener.OnMouse(new MouseEvent(action, point, Now));
        // Word gets a Ctrl+click the hooks let through: it opens a link there, and selects the sentence.
        if (answer == HookAnswer.LetThrough && action == MouseAction.LeftDown && IsKeyDown(0x11)) Find(w => w.Place.Contains(point))?.Document?.CtrlClicked(point);
        // Windows counts a button down or up, as a key, once the hooks have let it through.
        if (answer == HookAnswer.LetThrough && ButtonOf(action) is { } button)
            lock (_keysDown)
                if (action is MouseAction.LeftDown or MouseAction.RightDown or MouseAction.MiddleDown) _keysDown.Add(button);
                else _keysDown.Remove(button);
        return answer;
    }

    private static int? ButtonOf(MouseAction action) => action switch
    {
        MouseAction.LeftDown or MouseAction.LeftUp => 0x01,
        MouseAction.RightDown or MouseAction.RightUp => 0x02,
        MouseAction.MiddleDown or MouseAction.MiddleUp => 0x04,
        _ => null,
    };

    public HookAnswer Key(int key, bool down)
    {
        var answer = Listener.OnKey(new KeyEvent(key, down, Now));
        // Windows counts a key down or up once the hooks have let it through, after they heard it.
        if (answer == HookAnswer.LetThrough)
            lock (_keysDown)
                if (down) _keysDown.Add(key);
                else _keysDown.Remove(key);
        return answer;
    }

    /// <summary>A key pressed and let go; what the hooks answered to each.</summary>
    public (HookAnswer Down, HookAnswer Up) Press(int key) => (Key(key, down: true), Key(key, down: false));

    /// <summary>
    /// A key or a button (1, 2 or 4) let go where the hooks hear nothing, as on the lock screen
    /// (Win+L, Ctrl+Alt+Del): Windows knows it is up, and the hooks never heard it go.
    /// </summary>
    public void LetGoUnheard(int key)
    {
        lock (_keysDown) _keysDown.Remove(key);
    }

    public bool IsKeyDown(int key)
    {
        // Shift, Ctrl and Alt are down when either side's key is, as Windows tells.
        int[] keys = key switch
        {
            0x10 => [0x10, 0xA0, 0xA1],
            0x11 => [0x11, 0xA2, 0xA3],
            0x12 => [0x12, 0xA4, 0xA5],
            _ => [key],
        };
        lock (_keysDown) return keys.Any(_keysDown.Contains);
    }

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

    /// <summary>
    /// The reader selects text by dragging: the left button pressed at one point, the pointer
    /// moved to another, and the button let go there.
    /// </summary>
    public void Drag(int fromX, int fromY, int toX, int toY)
    {
        MoveTo(fromX, fromY);
        Mouse(MouseAction.LeftDown, fromX, fromY);
        Mouse(MouseAction.Move, (fromX + toX) / 2, (fromY + toY) / 2);
        Mouse(MouseAction.Move, toX, toY);
        Mouse(MouseAction.LeftUp, toX, toY);
    }

    /// <summary>A double-click: two plain clicks at a point, at once; what the hooks answered to each press and release.</summary>
    public HookAnswer[] DoubleClick(int x, int y)
    {
        var (firstPress, firstRelease) = Click(x, y);
        var (secondPress, secondRelease) = Click(x, y);
        return [firstPress, firstRelease, secondPress, secondRelease];
    }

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

    /// <summary>Whether the app has its hooks on the mouse and the keyboard.</summary>
    public bool Hooked => _listener is not null;

    private IHookListener Listener => _listener ?? throw new InvalidOperationException("The hooks aren't started.");

    public void StartHooks(IHookListener listener) => _listener = listener;

    public void StopHooks() => _listener = null;

    public DesktopWindow? WindowAt(ScreenPoint point) =>
        Find(w => w.Place.Contains(point)) is { } window ? new DesktopWindow(window.Handle, window.ProcessId) : null;

    public DesktopWindow? WindowInFront()
    {
        lock (_windows) return _windows.FirstOrDefault() is { } front ? new DesktopWindow(front.Handle, front.ProcessId) : null;
    }

    public string? ProgramFileOf(int processId) =>
        Find(w => w.ProcessId == processId) is { } window ? $@"C:\Programs\{window.ProgramFile}" : null;

    public bool RunsAsAdministrator(int processId) => Find(w => w.ProcessId == processId)?.AsAdministrator ?? false;

    /// <summary>The descriptions programs give themselves in their files, by their program files; each is named as <see cref="OpenProgram.NameFrom"/> says.</summary>
    public ConcurrentDictionary<string, string> ProgramNames { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<OpenProgram> ProgramsWithWindows()
    {
        lock (_windows)
            return [.. _windows.Where(w => !w.AsAdministrator).DistinctBy(w => w.ProgramFile.ToLowerInvariant())
                .Select(w => new OpenProgram(w.ProgramFile, OpenProgram.NameFrom(w.ProgramFile, ProgramNames.GetValueOrDefault(w.ProgramFile), null)))];
    }

    public ScreenRect? PlaceOf(nint window) => Find(w => w.Handle == window)?.Place;

    public string? WindowTitleOf(nint window) => Find(w => w.Handle == window)?.Title;

    public string? DocumentNameOf(nint window) => Find(w => w.Handle == window)?.DocumentName;

    /// <summary>How many times the text under a point was asked of a window's document.</summary>
    public int DocumentTextsAsked => _documentTextsAsked;
    private int _documentTextsAsked;

    public TextAtPoint? DocumentTextAt(nint window, ScreenPoint point)
    {
        Interlocked.Increment(ref _documentTextsAsked);
        return Find(w => w.Handle == window)?.Document?.TextAt(point);
    }

    public DocumentSelection? DocumentSelectionAt(nint window, ScreenPoint point) => Find(w => w.Handle == window)?.Document?.SelectionAt(point);

    public ScreenPicture? PictureOf(nint window)
    {
        Interlocked.Increment(ref _picturesTaken);
        return Find(w => w.Handle == window) is { Picture: { } file } shown
            ? new ScreenPicture(new Bitmap(file), shown.Place)
            : null;
    }

    /// <summary>The frontmost window that matches; the reading side asks from several threads.</summary>
    private FakeWindow? Find(Func<FakeWindow, bool> matches)
    {
        lock (_windows) return _windows.FirstOrDefault(matches);
    }

    private readonly Lock _clipboardLock = new();
    private ClipboardContents _clipboard = ClipboardContents.Nothing;
    private uint _clipboardSequence = 1;

    /// <summary>What the clipboard holds now.</summary>
    public ClipboardContents Clipboard
    {
        get
        {
            lock (_clipboardLock) return _clipboard;
        }
    }

    /// <summary>Every entry the clipboard history (Win+V) got, in order: each change of the clipboard but those marked to stay out of it.</summary>
    public ConcurrentQueue<ClipboardContents> ClipboardHistory { get; } = new();

    /// <summary>Every Ctrl+C the app sent, by the window in front then.</summary>
    public ConcurrentQueue<nint> CopiesSent { get; } = new();

    /// <summary>How many times the app put the clipboard back.</summary>
    public int ClipboardPutBack => _clipboardPutBack;
    private int _clipboardPutBack;

    /// <summary>Every window the app brought to the front, in order.</summary>
    public ConcurrentQueue<nint> BroughtToFront { get; } = new();

    /// <summary>The reader copies something in a program of their own: it goes on the clipboard, and into its history.</summary>
    public void CopiedByTheReader(ClipboardContents contents) => ClipboardChanges(contents, intoHistory: true);

    private void ClipboardChanges(ClipboardContents contents, bool intoHistory)
    {
        lock (_clipboardLock)
        {
            _clipboard = contents;
            _clipboardSequence++;
            if (intoHistory) ClipboardHistory.Enqueue(contents);
        }
    }

    public uint ClipboardSequence
    {
        get
        {
            lock (_clipboardLock) return _clipboardSequence;
        }
    }

    public ClipboardContents? ReadClipboard() => Clipboard;

    /// <summary>Puts the clipboard back, marked to stay out of the history: it gets no entry there.</summary>
    public bool PutBackClipboard(ClipboardContents contents)
    {
        ClipboardChanges(contents, intoHistory: false);
        Interlocked.Increment(ref _clipboardPutBack);
        return true;
    }

    public bool BringToFront(nint window)
    {
        if (Find(w => w.Handle == window) is not { } brought) return false;
        BroughtToFront.Enqueue(window);
        ComesToTheFront(brought);
        return true;
    }

    /// <summary>How long a program that writes a copy in steps takes between them: Acrobat took about 50 ms.</summary>
    public static readonly TimeSpan CopyStepGap = TimeSpan.FromMilliseconds(60);

    /// <summary>
    /// Ctrl+C reaches the window in front: its program copies, as a Ctrl+C of the reader's own
    /// would, unless a key the reader still holds makes it another shortcut (Ctrl+Shift+C). A
    /// program that copies in steps empties the clipboard first, and puts its copy there a moment later.
    /// </summary>
    public void SendCopy()
    {
        if (WindowInFront() is not { } front) return;
        CopiesSent.Enqueue(front.Window);
        if (new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(IsKeyDown)) return;
        if (Find(w => w.Handle == front.Window) is not { Copies: { } copied } window) return;
        if (!window.CopiesInSteps)
        {
            ClipboardChanges(copied, intoHistory: true);
            return;
        }
        ClipboardChanges(ClipboardContents.Nothing, intoHistory: false);
        // The program's next step on a thread of its own, as a program's own: a thread pool kept busy
        // by the tests reading pictures mustn't make it late.
        new Thread(() =>
        {
            Thread.Sleep(CopyStepGap);
            ClipboardChanges(copied, intoHistory: true);
        }) { IsBackground = true }.Start();
    }

    public void PutPanel(ScreenRect place) => _panel = new StrongBox<ScreenRect>(place);

    public void HidePanel() => _panel = null;

    public void SendToPanel(string message) => SentToPanel.Enqueue(JsonDocument.Parse(message).RootElement.Clone());

    /// <summary>The places lit up over the windows now; null while nothing is.</summary>
    public IReadOnlyList<ScreenRect>? Highlight => _highlight;
    private volatile IReadOnlyList<ScreenRect>? _highlight;

    public void ShowHighlight(IReadOnlyList<ScreenRect> places) => _highlight = [.. places];

    public void HideHighlight() => _highlight = null;

    /// <summary>Where the outline of the box the reader drags stands now; null while none is shown.</summary>
    public ScreenRect? BoxAt => _box?.Value;
    private volatile StrongBox<ScreenRect>? _box;

    public void ShowBox(ScreenRect place) => _box = new StrongBox<ScreenRect>(place);

    public void HideBox() => _box = null;

    /// <summary>Every notice shown by the pointer, in order.</summary>
    public ConcurrentQueue<PointerNotice> Notices { get; } = new();

    public void ShowNotice(PointerNotice notice) => Notices.Enqueue(notice);

    public event Action<string>? PanelMessage;
}

/// <summary>A program's window on the fake desktop.</summary>
public sealed record FakeWindow(nint Handle, int ProcessId, string ProgramFile, ScreenRect Place, string? Picture)
{
    /// <summary>The window's title, as its title bar and the taskbar show it; null for none.</summary>
    public string? Title { get; init; }

    /// <summary>The name of the first Document element UI Automation finds in the window; null when it finds none.</summary>
    public string? DocumentName { get; init; }

    /// <summary>Whether its program runs as administrator, with more rights than the app.</summary>
    public bool AsAdministrator { get; init; }

    /// <summary>The document it shows, as UI Automation's text pattern gives it (Word's); null for none.</summary>
    public FakeDocument? Document { get; init; }

    /// <summary>What a Ctrl+C in it puts on the clipboard; null when its program copies nothing (a locked PDF).</summary>
    public ClipboardContents? Copies { get; init; }

    /// <summary>Whether its program writes a copy in steps, as Acrobat does: it empties the clipboard, and puts its copy there a moment later.</summary>
    public bool CopiesInSteps { get; init; }
}
