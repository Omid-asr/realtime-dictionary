using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// The reading side's one edge to Windows itself: the low-level mouse and keyboard hooks, on a
/// thread of their own with its own message loop, and what happens to the windows, on another;
/// which window is where and what program it is; pictures of windows; and the panel window, the
/// highlight's and the notice's by the pointer, which live on the app's window thread.
/// </summary>
public sealed class WindowsDesktop : IDesktop, IDisposable
{
    private const int MouseLowLevel = 14, KeyboardLowLevel = 13;
    private const int WmQuit = 0x12;

    private readonly System.Windows.Forms.Control _windowThread;
    private Ui.PanelWindow? _panel;
    private Ui.HighlightWindow? _highlight;
    private Ui.NoticeWindow? _notice;
    private Ui.BoxWindow? _box;

    /// <summary>The threads the hooks are called on, through their message loops; null while there are no hooks.</summary>
    private LoopThread? _hooks, _windowEvents;
    private IHookListener? _listener;
    // Kept here so the collector never takes the procedures Windows calls.
    private HookProc? _mouseProc, _keyProc;
    private WinEventProc? _windowProc;

    /// <summary>The panel window's handle, which the window events leave out: it never takes the focus, and is no program of the reader's.</summary>
    private nint _panelWindow;

    /// <summary>The highlight window's handle, which the window events leave out too.</summary>
    private nint _highlightWindow;

    /// <summary>The notice window's handle, which the window events leave out too.</summary>
    private nint _noticeWindow;

    /// <summary>The box's window's handle, which the window events leave out too.</summary>
    private nint _boxWindow;

    private const uint EventForeground = 0x0003, EventMinimizeStart = 0x0016, EventDestroy = 0x8001, EventLocationChange = 0x800B;
    /// <summary>
    /// WINEVENT_OUTOFCONTEXT: told through the message loop of the thread that asked, for every
    /// program's windows, the dictionary's own among them (its window coming to the front
    /// closes the panel too).
    /// </summary>
    private const uint WinEventFlags = 0x0000;

    /// <param name="windowThread">A control of the app's window thread: the panel window is made and used there.</param>
    public WindowsDesktop(System.Windows.Forms.Control windowThread) => _windowThread = windowThread;

    /// <summary>Makes the panel window, hidden, with its page loading, the highlight's, the notice's and the box's; on the window thread, once the server listens.</summary>
    public void StartPanel(TrayServer server, string dataFolder) => OnWindowThread(() =>
    {
        _panel = new Ui.PanelWindow(server, dataFolder);
        _panel.PageMessage += message => PanelMessage?.Invoke(message);
        Volatile.Write(ref _panelWindow, _panel.Handle);
        _highlight = new Ui.HighlightWindow();
        Volatile.Write(ref _highlightWindow, _highlight.Handle);
        _notice = new Ui.NoticeWindow();
        Volatile.Write(ref _noticeWindow, _notice.Handle);
        _box = new Ui.BoxWindow();
        Volatile.Write(ref _boxWindow, _box.Handle);
        _ = _panel.StartAsync();
    });

    public event Action<string>? PanelMessage;

    /// <summary>Where the panel is to stand now; null for hidden. Only the latest counts: a drag moves it far more often than it can be drawn.</summary>
    private StrongBox<ScreenRect>? _panelWanted;
    private int _panelChangeWaiting;

    public void PutPanel(ScreenRect place) => WantPanel(new StrongBox<ScreenRect>(place));

    public void HidePanel() => WantPanel(null);

    /// <summary>Asks the window thread to put the panel where it is wanted now, unless it has been asked already and hasn't done so yet.</summary>
    private void WantPanel(StrongBox<ScreenRect>? wanted)
    {
        Volatile.Write(ref _panelWanted, wanted);
        if (Interlocked.Exchange(ref _panelChangeWaiting, 1) == 1) return;
        OnWindowThread(() =>
        {
            Interlocked.Exchange(ref _panelChangeWaiting, 0);
            if (Volatile.Read(ref _panelWanted) is { } place) _panel?.PutAt(place.Value);
            else _panel?.HidePanel();
        });
    }

    public void SendToPanel(string message) => OnWindowThread(() => _panel?.Send(message));

    // Always posted, also from the window thread itself: the reading side asks under a lock the hooks' thread waits on.
    public void ShowHighlight(IReadOnlyList<ScreenRect> places) => LaterOnWindowThread(() =>
    {
        if (_highlight is not null && _panel is not null) _highlight.LightUp(places, under: _panel.Handle);
    });

    public void HideHighlight() => LaterOnWindowThread(() => _highlight?.HideHighlight());

    public void ShowNotice(PointerNotice notice) => LaterOnWindowThread(() => _notice?.ShowNotice(notice));

    /// <summary>Where the box's outline is to stand now; null for hidden. Only the latest counts: the pointer moves it far more often than it can be drawn.</summary>
    private StrongBox<ScreenRect>? _boxWanted;
    private int _boxChangeWaiting;

    public void ShowBox(ScreenRect place) => WantBox(new StrongBox<ScreenRect>(place));

    public void HideBox() => WantBox(null);

    /// <summary>Asks the window thread to put the box's outline where it is wanted now, unless it has been asked already and hasn't done so yet.</summary>
    private void WantBox(StrongBox<ScreenRect>? wanted)
    {
        Volatile.Write(ref _boxWanted, wanted);
        if (Interlocked.Exchange(ref _boxChangeWaiting, 1) == 1) return;
        LaterOnWindowThread(() =>
        {
            Interlocked.Exchange(ref _boxChangeWaiting, 0);
            if (Volatile.Read(ref _boxWanted) is { } place) _box?.Outline(place.Value);
            else _box?.HideBox();
        });
    }

    private void OnWindowThread(Action action)
    {
        if (_windowThread.IsDisposed) return;
        if (_windowThread.InvokeRequired) _windowThread.BeginInvoke(action);
        else action();
    }

    /// <summary>Does something on the window thread after what it is doing now, in the order asked.</summary>
    private void LaterOnWindowThread(Action action)
    {
        if (!_windowThread.IsDisposed) _windowThread.BeginInvoke(action);
    }

    public void StartHooks(IHookListener listener)
    {
        if (_hooks is not null) return;
        _listener = listener;
        try
        {
            // The whole PC's mouse and keyboard wait for these hooks: their thread goes first, and
            // nothing else is called through its message loop.
            _hooks = LoopThread.Start("Reading side hooks", ThreadPriority.Highest, HookMouseAndKeys);
            _windowEvents = LoopThread.Start("Reading side window events", ThreadPriority.Normal, HookWindowEvents);
        }
        catch
        {
            StopHooks();
            throw;
        }
    }

    public void StopHooks()
    {
        _hooks?.Stop();
        _windowEvents?.Stop();
        _hooks = _windowEvents = null;
        _listener = null;
    }

    /// <summary>Sets the low-level mouse and keyboard hooks, on the thread they will be called on; gives back what takes them away.</summary>
    private Action HookMouseAndKeys()
    {
        _mouseProc = OnMouseHook;
        _keyProc = OnKeyHook;
        var module = GetModuleHandle(null);
        var mouse = SetWindowsHookEx(MouseLowLevel, _mouseProc, module, 0);
        var error = mouse == 0 ? Marshal.GetLastPInvokeError() : 0;
        var keys = SetWindowsHookEx(KeyboardLowLevel, _keyProc, module, 0);
        if (keys == 0 && error == 0) error = Marshal.GetLastPInvokeError();
        void Unhook()
        {
            if (mouse != 0) UnhookWindowsHookEx(mouse);
            if (keys != 0) UnhookWindowsHookEx(keys);
        }
        if (mouse != 0 && keys != 0) return Unhook;
        Unhook();
        throw new Win32Exception(error);
    }

    /// <summary>
    /// Asks Windows to tell of windows coming to the front, minimized, closed, and moved or
    /// sized, in every program; on the thread that will be told. Gives back what stops it.
    /// </summary>
    private Action HookWindowEvents()
    {
        _windowProc = OnWindowEvent;
        nint[] hooks =
        [
            SetWinEventHook(EventForeground, EventForeground, 0, _windowProc, 0, 0, WinEventFlags),
            SetWinEventHook(EventMinimizeStart, EventMinimizeStart, 0, _windowProc, 0, 0, WinEventFlags),
            SetWinEventHook(EventDestroy, EventDestroy, 0, _windowProc, 0, 0, WinEventFlags),
            SetWinEventHook(EventLocationChange, EventLocationChange, 0, _windowProc, 0, 0, WinEventFlags),
        ];
        void Unhook()
        {
            foreach (var hook in hooks)
                if (hook != 0) UnhookWinEvent(hook);
        }
        if (!hooks.Contains(0)) return Unhook;
        Unhook();
        throw new Win32Exception("Windows wouldn't tell of its windows' changes.");
    }

    /// <summary>A thread of its own with a message loop, through which Windows calls the hooks set on it.</summary>
    private sealed class LoopThread
    {
        private readonly Thread _thread;
        private uint _id;

        private LoopThread(Thread thread) => _thread = thread;

        /// <summary>
        /// Starts the thread, which sets its hooks (<paramref name="hook"/> gives back what takes
        /// them away once the loop ends), and waits until they are set. Throws what setting them threw.
        /// </summary>
        public static LoopThread Start(string name, ThreadPriority priority, Func<Action> hook)
        {
            var ready = new ManualResetEventSlim();
            Exception? failed = null;
            LoopThread? loop = null;
            var thread = new Thread(() =>
            {
                loop!._id = GetCurrentThreadId();
                Action unhook;
                try
                {
                    unhook = hook();
                }
                catch (Exception e)
                {
                    failed = e;
                    ready.Set();
                    return;
                }
                ready.Set();
                while (GetMessage(out _, 0, 0, 0) > 0) { }
                unhook();
            })
            {
                IsBackground = true,
                Name = name,
                Priority = priority,
            };
            loop = new LoopThread(thread);
            thread.Start();
            ready.Wait();
            if (failed is not null) throw failed;
            return loop;
        }

        /// <summary>Ends the loop, and with it the hooks.</summary>
        public void Stop()
        {
            PostThreadMessage(_id, WmQuit, 0, 0);
            _thread.Join(TimeSpan.FromSeconds(5));
        }
    }

    private nint OnMouseHook(int code, nint message, nint data)
    {
        if (code == 0 && _listener is { } listener)
        {
            try
            {
                var info = Marshal.PtrToStructure<MouseHookInfo>(data);
                MouseAction? action = (int)message switch
                {
                    0x200 => MouseAction.Move,
                    0x201 => MouseAction.LeftDown,
                    0x202 => MouseAction.LeftUp,
                    0x204 => MouseAction.RightDown,
                    0x205 => MouseAction.RightUp,
                    0x207 => MouseAction.MiddleDown,
                    0x208 => MouseAction.MiddleUp,
                    0x20A => MouseAction.Wheel,
                    0x20E => MouseAction.HorizontalWheel,
                    _ => null,
                };
                if (action is { } known && listener.OnMouse(new MouseEvent(known, new ScreenPoint(info.X, info.Y), TimeOf(info.Time))) == HookAnswer.Swallow)
                    return 1;
            }
            catch (Exception)
            {
                // Whatever went wrong, the event goes on to the program it was meant for.
            }
        }
        return CallNextHookEx(0, code, message, data);
    }

    private nint OnKeyHook(int code, nint message, nint data)
    {
        if (code == 0 && _listener is { } listener)
        {
            try
            {
                var info = Marshal.PtrToStructure<KeyHookInfo>(data);
                var down = (int)message is 0x100 or 0x104;   // WM_KEYDOWN, WM_SYSKEYDOWN
                if (listener.OnKey(new KeyEvent((int)info.VirtualKey, down, TimeOf(info.Time))) == HookAnswer.Swallow) return 1;
            }
            catch (Exception)
            {
                // Whatever went wrong, the key goes on to the program it was meant for.
            }
        }
        return CallNextHookEx(0, code, message, data);
    }

    /// <summary>
    /// When an event the hooks hear happened, from the time Windows gives it: the milliseconds
    /// since Windows started, in 32 bits, which run over every 49.7 days. Counted back from now,
    /// in 64 bits, it never does.
    /// </summary>
    private static TimeSpan TimeOf(uint eventTime)
    {
        var now = Environment.TickCount64;
        var ago = unchecked((uint)now - eventTime);
        // An event from a moment ago; a time that says otherwise is taken as now.
        return TimeSpan.FromMilliseconds(ago <= 60_000 ? now - ago : now);
    }

    /// <summary>A window came to the front, began to minimize, was destroyed, or moved or changed size; on the window events' thread.</summary>
    private void OnWindowEvent(nint hook, uint kind, nint window, int part, int child, uint thread, uint time)
    {
        // OBJID_WINDOW, CHILDID_SELF: the window itself, not a part of it (the pointer's moves are told of too, with no window).
        if (window == 0 || part != 0 || child != 0 || _listener is not { } listener) return;
        if (window == Volatile.Read(ref _panelWindow) || window == Volatile.Read(ref _highlightWindow) || window == Volatile.Read(ref _noticeWindow)
            || window == Volatile.Read(ref _boxWindow)) return;
        try
        {
            switch (kind)
            {
                case EventLocationChange:
                    // Its own windows' moves are told of too: only a top-level window's place is the reading side's (GA_ROOT).
                    if (GetAncestor(window, 2) != window) break;
                    GetWindowThreadProcessId(window, out var movedProcess);
                    listener.OnWindow(new WindowEvent(WindowChange.Moved, new DesktopWindow(window, (int)movedProcess)));
                    break;
                case EventForeground or EventMinimizeStart:
                    GetWindowThreadProcessId(window, out var processId);
                    var change = kind == EventForeground ? WindowChange.CameToFront : WindowChange.Minimized;
                    listener.OnWindow(new WindowEvent(change, new DesktopWindow(window, (int)processId)));
                    break;
                case EventDestroy:
                    // Gone: its process can't be asked any more.
                    listener.OnWindow(new WindowEvent(WindowChange.Closed, new DesktopWindow(window, 0)));
                    break;
            }
        }
        catch (Exception)
        {
            // The panel stays as it was.
        }
    }

    public DesktopWindow? WindowAt(ScreenPoint point)
    {
        // Neither call sends the window a message, so neither waits on a program that is busy.
        var under = WindowFromPoint(new NativePoint { X = point.X, Y = point.Y });
        if (under == 0) return null;
        var window = GetAncestor(under, 2);   // GA_ROOT: the top-level window, not a part of it
        if (window == 0) return null;
        GetWindowThreadProcessId(window, out var processId);
        return processId == 0 ? null : new DesktopWindow(window, (int)processId);
    }

    public DesktopWindow? WindowInFront()
    {
        var window = GetForegroundWindow();
        if (window == 0) return null;
        GetWindowThreadProcessId(window, out var processId);
        return new DesktopWindow(window, (int)processId);
    }

    public string? ProgramFileOf(int processId)
    {
        const uint QueryLimitedInformation = 0x1000;
        var process = OpenProcess(QueryLimitedInformation, false, (uint)processId);
        if (process == 0) return null;
        try
        {
            var path = new StringBuilder(1024);
            var length = path.Capacity;
            return QueryFullProcessImageName(process, 0, path, ref length) ? path.ToString(0, length) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    public bool RunsAsAdministrator(int processId)
    {
        const uint QueryLimitedInformation = 0x1000;
        var process = OpenProcess(QueryLimitedInformation, false, (uint)processId);
        // A process Windows doesn't let this app ask about gives no program file either, and is let alone anyway.
        if (process == 0) return false;
        try
        {
            // One whose rights can't be read is one this app may not act in either.
            return IntegrityOf(process) is not { } theirs || theirs > OwnIntegrity.Value;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>The integrity level this app runs at: medium for a program run as usual, high for one run as administrator.</summary>
    private static readonly Lazy<uint> OwnIntegrity = new(() => IntegrityOf(GetCurrentProcess()) ?? MediumIntegrity);

    /// <summary>The integrity level of a program run as usual.</summary>
    private const uint MediumIntegrity = 0x2000;

    /// <summary>The integrity level a process runs at (the last part of its token's label); null when it can't be read.</summary>
    private static uint? IntegrityOf(nint process)
    {
        const uint Query = 0x0008;            // TOKEN_QUERY
        const int IntegrityLevel = 25;        // TokenIntegrityLevel
        if (!OpenProcessToken(process, Query, out var token)) return null;
        try
        {
            GetTokenInformation(token, IntegrityLevel, 0, 0, out var size);
            if (size <= 0) return null;
            var label = Marshal.AllocHGlobal(size);
            try
            {
                if (!GetTokenInformation(token, IntegrityLevel, label, size, out _)) return null;
                // TOKEN_MANDATORY_LABEL: the label's SID comes first; its last sub-authority is the level.
                var sid = Marshal.ReadIntPtr(label);
                var parts = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                return parts == 0 ? null : (uint)Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(parts - 1)));
            }
            finally
            {
                Marshal.FreeHGlobal(label);
            }
        }
        finally
        {
            CloseHandle(token);
        }
    }

    public IReadOnlyList<OpenProgram> ProgramsWithWindows()
    {
        var processes = new HashSet<uint>();
        EnumWindows((window, _) =>
        {
            if (IsAppWindow(window) && GetWindowThreadProcessId(window, out var processId) != 0 && processId != 0) processes.Add(processId);
            return true;
        }, 0);
        var programs = new Dictionary<string, OpenProgram>(StringComparer.OrdinalIgnoreCase);
        foreach (var processId in processes)
        {
            // One run as administrator is never offered: the app could neither read its windows nor act in them.
            if (RunsAsAdministrator((int)processId)) continue;
            if (ProgramFileOf((int)processId) is not { } path || Path.GetFileName(path) is not { Length: > 0 } file || programs.ContainsKey(file)) continue;
            programs[file] = new OpenProgram(file, NameOf(path));
        }
        return [.. programs.Values];
    }

    /// <summary>
    /// Whether a window is one the taskbar shows as a program's: shown or minimized, not hidden
    /// by Windows (as the apps of other desktops are), owned by no other window, no tool window
    /// (a palette, a menu), and titled.
    /// </summary>
    private static bool IsAppWindow(nint window)
    {
        const int ExStyle = -20, Cloaked = 14;
        const long ToolWindow = 0x80, AppWindow = 0x40000;
        if (!IsWindowVisible(window) || InternalGetWindowText(window, new StringBuilder(2), 2) == 0) return false;
        if (DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        var style = (long)GetWindowLongPtr(window, ExStyle);
        if ((style & ToolWindow) != 0) return false;
        const uint Owner = 4;   // GW_OWNER
        return GetWindow(window, Owner) == 0 || (style & AppWindow) != 0;
    }

    /// <summary>The name a program gives itself in its file (<see cref="OpenProgram.NameFrom"/>); its file's name without ".exe" when the file can't be read.</summary>
    private static string NameOf(string path)
    {
        var file = Path.GetFileName(path);
        try
        {
            var about = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
            return OpenProgram.NameFrom(file, about.FileDescription, about.ProductName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return OpenProgram.NameFrom(file, null, null);
        }
    }

    public ScreenRect? PlaceOf(nint window)
    {
        // Where the window is seen: without the invisible edges Windows 10 and 11 add for resizing.
        const int ExtendedFrameBounds = 9;
        if (DwmGetWindowAttribute(window, ExtendedFrameBounds, out NativeRect seen, Marshal.SizeOf<NativeRect>()) == 0)
            return new ScreenRect(seen.Left, seen.Top, seen.Right, seen.Bottom);
        return GetWindowRect(window, out var rect) ? new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;
    }

    public string? WindowTitleOf(nint window)
    {
        // What Windows keeps of the title: the window's program is never asked, so a program that hangs can't hold this up.
        var title = new StringBuilder(1024);
        var length = InternalGetWindowText(window, title, title.Capacity);
        return length > 0 ? title.ToString(0, length) : null;
    }

    public string? DocumentNameOf(nint window) => DocumentNames.Of(window);

    public TextAtPoint? DocumentTextAt(nint window, ScreenPoint point) => DocumentTexts.TextAt(window, point);

    public DocumentSelection? DocumentSelectionAt(nint window, ScreenPoint point) => DocumentTexts.SelectionAt(window, point);

    public ScreenPicture? PictureOf(nint window)
    {
        if (!GetWindowRect(window, out var rect) || rect.Right <= rect.Left || rect.Bottom <= rect.Top) return null;
        var place = new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
        // A window Windows stretches draws itself at its own size, smaller than its place.
        var stretch = StretchOf(window);
        var ownSize = new Size(Math.Max(1, (int)Math.Round(place.Width / stretch)), Math.Max(1, (int)Math.Round(place.Height / stretch)));
        var pixels = new Bitmap(ownSize.Width, ownSize.Height, PixelFormat.Format32bppArgb);
        try
        {
            bool drawn;
            using (var drawing = Graphics.FromImage(pixels))
            {
                var context = drawing.GetHdc();
                const uint FullContent = 2;   // PW_RENDERFULLCONTENT: also what Chromium and WebView2 draw
                drawn = PrintWindow(window, context, FullContent);
                drawing.ReleaseHdc(context);
            }
            if (drawn && !IsBlank(pixels)) return new ScreenPicture(pixels, place);
        }
        catch
        {
            pixels.Dispose();
            throw;
        }
        pixels.Dispose();

        // A window that can't draw itself into a picture: what the screen shows of it, one to one.
        var shown = new Bitmap(place.Width, place.Height, PixelFormat.Format32bppArgb);
        try
        {
            using var drawing = Graphics.FromImage(shown);
            drawing.CopyFromScreen(place.Left, place.Top, 0, 0, new Size(place.Width, place.Height));
            return new ScreenPicture(shown, place);
        }
        catch
        {
            shown.Dispose();
            throw;
        }
    }

    /// <summary>
    /// How much Windows stretches a window on the screen it is on: the monitor's scaling over the
    /// window's own. 1 for a program aware of each monitor's scaling; 1.5 for one that knows no
    /// scaling (96 dpi) on a screen at 150%, or that knows only the 100% it started with.
    /// </summary>
    private static double StretchOf(nint window)
    {
        const uint Nearest = 2;   // MONITOR_DEFAULTTONEAREST: the monitor most of the window is on
        var own = GetDpiForWindow(window);
        var monitor = MonitorFromWindow(window, Nearest);
        if (own == 0 || monitor == 0 || GetDpiForMonitor(monitor, 0, out var dpi, out _) != 0 || dpi == 0) return 1;
        return (double)dpi / own;
    }

    /// <summary>Whether a picture came back all one colour of black or nothing, as a window that can't be drawn gives.</summary>
    private static bool IsBlank(Bitmap picture)
    {
        for (var y = picture.Height / 8; y < picture.Height; y += Math.Max(1, picture.Height / 8))
            for (var x = picture.Width / 8; x < picture.Width; x += Math.Max(1, picture.Width / 8))
                if ((picture.GetPixel(x, y).ToArgb() & 0xFFFFFF) != 0) return false;
        return true;
    }

    public IReadOnlyList<DesktopMonitor> Monitors
    {
        get
        {
            var monitors = new List<DesktopMonitor>();
            EnumDisplayMonitors(0, 0, (monitor, _, _, _) =>
            {
                var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    var dpi = GetDpiForMonitor(monitor, 0, out var x, out _) == 0 ? x : 96;
                    var work = info.Work;
                    monitors.Add(new DesktopMonitor(new ScreenRect(work.Left, work.Top, work.Right, work.Bottom), dpi / 96.0));
                }
                return true;
            }, 0);
            return monitors;
        }
    }

    public bool IsKeyDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    public uint ClipboardSequence => WindowsClipboard.Sequence;

    public ClipboardContents? ReadClipboard() => WindowsClipboard.Read(Volatile.Read(ref _panelWindow));

    /// <summary>The panel's window owns what is put back: a window of this app's that lives as long as it.</summary>
    public bool PutBackClipboard(ClipboardContents contents) =>
        Volatile.Read(ref _panelWindow) is var owner and not 0 && WindowsClipboard.PutBack(owner, contents);

    /// <summary>
    /// Windows lets a program bring another's window to the front only in some cases (the reader's
    /// last input was its own); otherwise, the thread asking shares the input of the window in
    /// front for a moment, which Windows allows.
    /// </summary>
    public bool BringToFront(nint window)
    {
        if (GetForegroundWindow() == window) return true;
        if (SetForegroundWindow(window) && GetForegroundWindow() == window) return true;
        // A thread needs a message queue to share another's input: asking for a message makes one.
        PeekMessage(out _, 0, 0, 0, 0);
        var ownThread = GetCurrentThreadId();
        var frontThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var attached = frontThread != 0 && frontThread != ownThread && AttachThreadInput(ownThread, frontThread, true);
        try
        {
            SetForegroundWindow(window);
            BringWindowToTop(window);
        }
        finally
        {
            if (attached) AttachThreadInput(ownThread, frontThread, false);
        }
        return GetForegroundWindow() == window;
    }

    public void SendCopy()
    {
        const ushort Control = 0x11, C = 0x43;
        const uint KeyUp = 0x0002;
        var keys = new (ushort Key, uint Flags)[] { (Control, 0), (C, 0), (C, KeyUp), (Control, KeyUp) }
            .Select(sent => new KeyInput
            {
                Type = 1,   // INPUT_KEYBOARD
                Key = new KeyboardInput { VirtualKey = sent.Key, ScanCode = (ushort)MapVirtualKey(sent.Key, 0), Flags = sent.Flags },
            })
            .ToArray();
        SendInput((uint)keys.Length, keys, Marshal.SizeOf<KeyInput>());
    }

    public TimeSpan DoubleClickTime => TimeSpan.FromMilliseconds(GetDoubleClickTime());

    /// <summary>Windows gives the size of the rectangle round the first click that the second must fall in: half of it either way.</summary>
    public (int X, int Y) DoubleClickDistance
    {
        get
        {
            const int SmCxDoubleClk = 36, SmCyDoubleClk = 37;
            return (GetSystemMetrics(SmCxDoubleClk) / 2, GetSystemMetrics(SmCyDoubleClk) / 2);
        }
    }

    public bool AppsAreDark
    {
        get
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is 0;
        }
    }

    public void Dispose()
    {
        StopHooks();
        OnWindowThread(() =>
        {
            _panel?.Dispose();
            _highlight?.Dispose();
            _notice?.Dispose();
            _box?.Dispose();
        });
    }

    private delegate nint HookProc(int code, nint message, nint data);

    private delegate bool MonitorProc(nint monitor, nint context, nint rect, nint data);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Whole, Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseHookInfo
    {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyHookInfo
    {
        public uint VirtualKey, ScanCode, Flags, Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public nint Window;
        public uint Message;
        public nint WParam, LParam;
        public uint Time;
        public int X, Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int hookId, HookProc procedure, nint module, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(nint hook);

    private delegate void WinEventProc(nint hook, uint kind, nint window, int part, int child, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc procedure, uint processId, uint threadId, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out NativeMessage message, nint window, uint first, uint last);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint threadId, int message, nint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    /// <summary>INPUT for a key, as SendInput takes it: as large as its largest kind, the mouse's.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyInput
    {
        public uint Type;
        public KeyboardInput Key;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey, ScanCode;
        public uint Flags, Time;
        public nint ExtraInfo;
        // MOUSEINPUT, the largest of the three kinds, is 8 bytes longer.
        private readonly long _padding;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, KeyInput[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(nint window);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool on);

    [DllImport("user32.dll")]
    private static extern bool PeekMessage(out NativeMessage message, nint window, uint first, uint last, uint remove);

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(NativePoint point);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint window, uint flags);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(nint process, uint flags, StringBuilder path, ref int length);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(nint process, uint access, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(nint token, int kind, nint information, int length, out int needed);

    [DllImport("advapi32.dll")]
    private static extern nint GetSidSubAuthorityCount(nint sid);

    [DllImport("advapi32.dll")]
    private static extern nint GetSidSubAuthority(nint sid, uint index);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRect rect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int InternalGetWindowText(nint window, StringBuilder text, int maxCount);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint window, int attribute, out NativeRect value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);

    private delegate bool WindowProc(nint window, nint data);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(WindowProc callback, nint data);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint relation);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(nint window, nint context, uint flags);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint context, nint clip, MonitorProc callback, nint data);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int type, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint window, uint flags);
}
