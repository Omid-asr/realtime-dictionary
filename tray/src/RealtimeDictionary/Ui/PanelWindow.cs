using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The panel of the Windows reading apps: a window on top of the others that a click never
/// activates, so the reading app keeps the keyboard focus, and which is not on the taskbar or
/// in Alt+Tab. It shows the page the tray app serves at /app/panel, which runs the extension's
/// own panel script (see Pages/windows-panel.js for the messages between the two). It stands
/// where the reading side puts it (<see cref="ReadingSide.ReadingPanel"/>).
/// </summary>
/// <remarks>
/// Checked by hand in Milestone 2's first ticket: with these styles, clicking the page's text,
/// its links and its ✕ never took the focus from Foxit, and the arrow keys kept scrolling it.
/// Every member is used on the window's own thread.
/// </remarks>
internal sealed class PanelWindow : Form
{
    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly WebView2 _view;
    private CoreWebView2? _web;

    /// <summary>What was sent before the page was ready, in order.</summary>
    private readonly List<string> _waiting = [];
    private bool _pageReady;

    /// <summary>Where the panel was last put; null while it is hidden.</summary>
    private ScreenRect? _at;

    /// <summary>A message from the page: how big the panel is, or what the reader did in it.</summary>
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

    /// <summary>Puts the panel at a place on the screen, and shows it there if it was hidden, without activating it.</summary>
    public void PutAt(ScreenRect place)
    {
        _at = place;
        Bounds = new Rectangle(place.Left, place.Top, place.Width, place.Height);
        if (!Visible) Show();
    }

    public void HidePanel()
    {
        _at = null;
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
        const int DpiChanged = 0x02E0;                           // WM_DPICHANGED
        if (m.Msg == MouseActivate)
        {
            m.Result = NoActivateAnswer;
            return;
        }
        base.WndProc(ref m);
        // Put on a monitor of another scaling, Windows sizes the window for it: the reading side
        // already sized it for the monitor it is put on.
        if (m.Msg == DpiChanged && _at is { } at) Bounds = new Rectangle(at.Left, at.Top, at.Width, at.Height);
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
        PageMessage?.Invoke(e.WebMessageAsJson);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
