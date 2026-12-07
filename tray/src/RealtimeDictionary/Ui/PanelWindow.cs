using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The panel of the Windows reading apps: a window on top of the others that a click never
/// activates, so the reading app keeps the keyboard focus, and which is not on the taskbar or
/// in Alt+Tab. It shows the page the tray app serves at /app/panel, which runs the extension's
/// own panel script (see Pages/windows-panel.js for the messages between the two).
/// </summary>
/// <remarks>
/// Checked by hand in Milestone 2's first ticket: with these styles, clicking the page's text,
/// its links and its ✕ never took the focus from Foxit, and the arrow keys kept scrolling it.
/// Every member is used on the window's own thread.
/// </remarks>
internal sealed class PanelWindow : Form
{
    /// <summary>How far, in CSS pixels, the panel keeps from the reading app's window's edges, as the browser's panel does from the page's.</summary>
    private const int Gap = 16;

    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly WebView2 _view;
    private CoreWebView2? _web;

    /// <summary>What was sent before the page was ready, in order.</summary>
    private readonly List<string> _waiting = [];
    private bool _pageReady;

    /// <summary>The reading app's window the panel is to stand beside, until the page says how big the panel is.</summary>
    private ScreenRect? _beside;

    /// <summary>Whether the page has said how big the panel it shows now is, since the panel was last asked to show.</summary>
    private bool _sized;

    /// <summary>A message from the page that is not about the window itself: the reader clicked ✕ or a link.</summary>
    public event Action<string>? PageMessage;

    public PanelWindow(TrayServer server, string dataFolder)
    {
        _server = server;
        _dataFolder = dataFolder;
        Text = AppText.In(server.Settings.Choices.Now).AppName;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.White;
        Bounds = new Rectangle(-32000, -32000, 380, 300);
        _view = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.White };
        Controls.Add(_view);
    }

    /// <summary>Starts the page, hidden, so the first Lookup shows at once.</summary>
    public async Task StartAsync()
    {
        _ = Handle;
        _web = await AppPage.StartAsync(this, _view, _server, _dataFolder);
        if (_web is null) return;
        _web.WebMessageReceived += (_, e) => OnPageMessage(e);
        _web.NavigationCompleted += (_, e) =>
        {
            if (!e.IsSuccess) return;
            _pageReady = true;
            foreach (var message in _waiting) _web.PostWebMessageAsJson(message);
            _waiting.Clear();
        };
        _web.Navigate(AppPage.Address(_server) + "panel");
    }

    /// <summary>Sends the page a message; one sent before the page is ready waits for it.</summary>
    public void Send(string message)
    {
        if (_pageReady && _web is not null) _web.PostWebMessageAsJson(message);
        else _waiting.Add(message);
    }

    /// <summary>Shows the panel beside a reading app's window, as soon as the page says how big what it shows is.</summary>
    public void ShowBeside(ScreenRect readingWindow)
    {
        _beside = readingWindow;
        _sized = false;
    }

    public void HidePanel()
    {
        _beside = null;
        Hide();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int NoActivate = 0x08000000;   // WS_EX_NOACTIVATE: a click never makes it the active window
            const int ToolWindow = 0x80;         // WS_EX_TOOLWINDOW: not in Alt+Tab
            const int Topmost = 0x8;             // WS_EX_TOPMOST
            const int DropShadow = 0x20000;      // CS_DROPSHADOW
            var parameters = base.CreateParams;
            parameters.ExStyle |= NoActivate | ToolWindow | Topmost;
            parameters.ClassStyle |= DropShadow;
            return parameters;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int MouseActivate = 0x21, NoActivateAnswer = 3;   // WM_MOUSEACTIVATE → MA_NOACTIVATE
        if (m.Msg == MouseActivate)
        {
            m.Result = NoActivateAnswer;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var round = 2;   // DWMWCP_ROUND: rounded corners, as Windows 11's own small windows have
        DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
    }

    private void OnPageMessage(CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(AppPage.Address(_server), StringComparison.Ordinal)) return;
        var message = e.WebMessageAsJson;
        using (var json = JsonDocument.Parse(message))
        {
            var said = json.RootElement;
            if (said.ValueKind != JsonValueKind.Object) return;
            if (said.TryGetProperty("type", out var type) && type.GetString() == "size")
            {
                if (said.TryGetProperty("width", out var width) && width.TryGetInt32(out var cssWidth)
                    && said.TryGetProperty("height", out var height) && height.TryGetInt32(out var cssHeight))
                    Place(cssWidth, cssHeight);
                return;
            }
        }
        PageMessage?.Invoke(message);
    }

    /// <summary>
    /// Puts the panel at the right edge of the reading app's window, inside it, as big as the
    /// page says the panel is, or as tall as there is room for (the panel then scrolls); and
    /// shows it the first time.
    /// </summary>
    private void Place(int cssWidth, int cssHeight)
    {
        if (_beside is not { } beside || cssWidth <= 0 || cssHeight <= 0) return;
        var screen = Screen.FromRectangle(new Rectangle(beside.Left, beside.Top, beside.Width, beside.Height)).WorkingArea;
        var scale = DpiOf(beside) / 96.0;
        int Scaled(int css) => (int)Math.Round(css * scale);

        var right = Math.Min(beside.Right, screen.Right) - Scaled(Gap);
        var top = Math.Max(beside.Top, screen.Top) + Scaled(Gap);
        var bottom = Math.Min(beside.Bottom, screen.Bottom) - Scaled(Gap);
        var width = Scaled(cssWidth);
        var height = Math.Max(Scaled(80), Math.Min(Scaled(cssHeight), bottom - top));
        Bounds = new Rectangle(right - width, top, width, height);
        if (!_sized || !Visible)
        {
            _sized = true;
            Show();
        }
    }

    /// <summary>The scaling of the monitor most of a window is on, as dots per inch.</summary>
    private static int DpiOf(ScreenRect window)
    {
        var rect = new Rect { Left = window.Left, Top = window.Top, Right = window.Right, Bottom = window.Bottom };
        var monitor = MonitorFromRect(ref rect, 2);   // MONITOR_DEFAULTTONEAREST
        return GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? (int)dpi : 96;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref Rect rect, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
}
