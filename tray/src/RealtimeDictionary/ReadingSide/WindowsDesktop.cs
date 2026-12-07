using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// The reading side's one edge to Windows itself: the low-level mouse and keyboard hooks, on a
/// thread of their own with its own message loop; which window is where and what program it
/// is; pictures of windows; and the panel window, which lives on the app's window thread.
/// </summary>
public sealed class WindowsDesktop : IDesktop, IDisposable
{
    private const int MouseLowLevel = 14, KeyboardLowLevel = 13;
    private const int WmQuit = 0x12;

    private readonly System.Windows.Forms.Control _windowThread;
    private Ui.PanelWindow? _panel;

    private Thread? _hookThread;
    private uint _hookThreadId;
    private IHookListener? _listener;
    // Kept here so the collector never takes the procedures Windows calls.
    private HookProc? _mouseProc, _keyProc;

    /// <param name="windowThread">A control of the app's window thread: the panel window is made and used there.</param>
    public WindowsDesktop(System.Windows.Forms.Control windowThread) => _windowThread = windowThread;

    /// <summary>Makes the panel window, hidden, with its page loading; on the window thread, once the server listens.</summary>
    public void StartPanel(TrayServer server, string dataFolder) => OnWindowThread(() =>
    {
        _panel = new Ui.PanelWindow(server, dataFolder);
        _panel.PageMessage += message => PanelMessage?.Invoke(message);
        _ = _panel.StartAsync();
    });

    public event Action<string>? PanelMessage;

    public void ShowPanel(ScreenRect readingWindow) => OnWindowThread(() => _panel?.ShowBeside(readingWindow));

    public void HidePanel() => OnWindowThread(() => _panel?.HidePanel());

    public void SendToPanel(string message) => OnWindowThread(() => _panel?.Send(message));

    private void OnWindowThread(Action action)
    {
        if (_windowThread.IsDisposed) return;
        if (_windowThread.InvokeRequired) _windowThread.BeginInvoke(action);
        else action();
    }

    public void StartHooks(IHookListener listener)
    {
        if (_hookThread is not null) return;
        _listener = listener;
        var ready = new ManualResetEventSlim();
        Exception? failed = null;
        _hookThread = new Thread(() =>
        {
            _hookThreadId = GetCurrentThreadId();
            _mouseProc = OnMouseHook;
            _keyProc = OnKeyHook;
            var module = GetModuleHandle(null);
            var mouse = SetWindowsHookEx(MouseLowLevel, _mouseProc, module, 0);
            var keys = SetWindowsHookEx(KeyboardLowLevel, _keyProc, module, 0);
            if (mouse == 0 || keys == 0) failed = new Win32Exception(Marshal.GetLastPInvokeError());
            ready.Set();
            // The hooks are called through this thread's message loop.
            while (failed is null && GetMessage(out _, 0, 0, 0) > 0) { }
            if (mouse != 0) UnhookWindowsHookEx(mouse);
            if (keys != 0) UnhookWindowsHookEx(keys);
        })
        {
            IsBackground = true,
            Name = "Reading side hooks",
            // The whole PC's mouse waits for these hooks: their thread goes first.
            Priority = ThreadPriority.Highest,
        };
        _hookThread.Start();
        ready.Wait();
        if (failed is not null) throw failed;
    }

    public void StopHooks()
    {
        if (_hookThread is null) return;
        PostThreadMessage(_hookThreadId, WmQuit, 0, 0);
        _hookThread.Join(TimeSpan.FromSeconds(5));
        _hookThread = null;
        _listener = null;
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
                if (action is { } known && listener.OnMouse(new MouseEvent(known, new ScreenPoint(info.X, info.Y))) == HookAnswer.Swallow)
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
                if (listener.OnKey(new KeyEvent((int)info.VirtualKey, down)) == HookAnswer.Swallow) return 1;
            }
            catch (Exception)
            {
                // Whatever went wrong, the key goes on to the program it was meant for.
            }
        }
        return CallNextHookEx(0, code, message, data);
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

    public ScreenRect? PlaceOf(nint window)
    {
        // Where the window is seen: without the invisible edges Windows 10 and 11 add for resizing.
        const int ExtendedFrameBounds = 9;
        if (DwmGetWindowAttribute(window, ExtendedFrameBounds, out var seen, Marshal.SizeOf<NativeRect>()) == 0)
            return new ScreenRect(seen.Left, seen.Top, seen.Right, seen.Bottom);
        return GetWindowRect(window, out var rect) ? new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;
    }

    public ScreenPicture? PictureOf(nint window)
    {
        if (!GetWindowRect(window, out var rect) || rect.Right <= rect.Left || rect.Bottom <= rect.Top) return null;
        var place = new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
        var pixels = new Bitmap(place.Width, place.Height, PixelFormat.Format32bppArgb);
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
            if (!drawn || IsBlank(pixels))
            {
                // A window that can't draw itself into a picture: what the screen shows of it.
                using var drawing = Graphics.FromImage(pixels);
                drawing.CopyFromScreen(place.Left, place.Top, 0, 0, new Size(place.Width, place.Height));
            }
            return new ScreenPicture(pixels, place);
        }
        catch
        {
            pixels.Dispose();
            throw;
        }
    }

    /// <summary>Whether a picture came back all one colour of black or nothing, as a window that can't be drawn gives.</summary>
    private static bool IsBlank(Bitmap picture)
    {
        for (var y = picture.Height / 8; y < picture.Height; y += Math.Max(1, picture.Height / 8))
            for (var x = picture.Width / 8; x < picture.Width; x += Math.Max(1, picture.Width / 8))
                if ((picture.GetPixel(x, y).ToArgb() & 0xFFFFFF) != 0) return false;
        return true;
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
        OnWindowThread(() => _panel?.Dispose());
    }

    private delegate nint HookProc(int code, nint message, nint data);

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
    private static extern nint WindowFromPoint(NativePoint point);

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

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRect rect);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint window, int attribute, out NativeRect value, int size);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(nint window, nint context, uint flags);
}
