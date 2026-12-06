using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The small window by the clock, which a click on the tray icon opens: the page the tray
/// app serves at /app/small (see <see cref="AppPage"/>), in a window with no frame that
/// can't be moved. It closes with a click anywhere else, its own ✕, Esc, or another click
/// on the icon. Closed, it is only hidden, so that it opens at once the next time.
/// </summary>
internal sealed class SmallWindow : Form
{
    /// <summary>The width, and the height before the page says how tall it is, at 100% scale.</summary>
    private static readonly Size FirstSize = new(360, 330);

    /// <summary>The gap between the window and the edge of the screen's free area, at 100% scale.</summary>
    private const int Gap = 10;

    /// <summary>How soon after it closed a click on the icon, in the same place, is the click that closed it.</summary>
    private const int SameClickMs = 500;

    /// <summary>The edge of the screen the taskbar is on.</summary>
    private enum Edge { Bottom, Top, Left, Right }

    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly WebView2 _view;
    private CoreWebView2? _web;
    /// <summary>Where the pointer was when the window was opened: by the icon that was clicked.</summary>
    private Point _clickedAt;
    /// <summary>When the window was last closed, and where the pointer was then; null before it ever was.</summary>
    private (long At, Point Pointer)? _closed;

    public SmallWindow(TrayServer server, string dataFolder)
    {
        _server = server;
        _dataFolder = dataFolder;
        Text = AppText.In(server.Settings.Choices.Now).AppName;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.White;
        ClientSize = Scaled(FirstSize);

        _view = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.White };
        Controls.Add(_view);
        Load += async (_, _) => await OpenPageAsync();
        // A click anywhere else closes it.
        Deactivate += (_, _) => Dismiss();
    }

    /// <summary>
    /// Whether a click on the icon just now is the one that closed the window: pressing on
    /// the icon takes the focus from the window, which closes it, before the click arrives.
    /// A click elsewhere and then on the icon is two clicks, and the second opens it.
    /// </summary>
    public bool JustClosed => _closed is var (at, pointer)
        && Environment.TickCount64 - at < SameClickMs
        && Math.Abs(Cursor.Position.X - pointer.X) <= SystemInformation.DragSize.Width
        && Math.Abs(Cursor.Position.Y - pointer.Y) <= SystemInformation.DragSize.Height;

    /// <summary>Opens the window by the clock, beside the icon that was clicked, with this moment's figures.</summary>
    public void ShowByTheClock()
    {
        _clickedAt = Cursor.Position;
        PutByTheClock();
        Show();
        Activate();
        _web?.PostWebMessageAsJson("""{"show":true}""");
    }

    /// <summary>
    /// A setting was changed elsewhere (the tray menu, the main window, a page), or in this
    /// window; or what keeps Lookups from Claude changed. The page shows it all again, in the
    /// language chosen.
    /// </summary>
    public void ShowAgain()
    {
        Text = AppText.In(_server.Settings.Choices.Now).AppName;
        _web?.PostWebMessageAsJson("""{"changed":true}""");
    }

    /// <summary>Closes the window by hiding it, ready for the next click on the icon.</summary>
    public void Dismiss()
    {
        if (!Visible) return;
        _closed = (Environment.TickCount64, Cursor.Position);
        Hide();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int ToolWindow = 0x80;     // WS_EX_TOOLWINDOW: not in Alt+Tab
            const int DropShadow = 0x20000;  // CS_DROPSHADOW: a shadow, as Windows' own small windows have
            var parameters = base.CreateParams;
            parameters.ExStyle |= ToolWindow;
            parameters.ClassStyle |= DropShadow;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Rounded corners, as Windows 11's own small windows have. Older Windows ignores it.
        var round = RoundCorners;
        DwmSetWindowAttribute(Handle, WindowCornerPreference, ref round, sizeof(int));
    }

    private async Task OpenPageAsync()
    {
        _web = await AppPage.StartAsync(this, _view, _server, _dataFolder);
        if (_web is null) return;
        _web.WebMessageReceived += (_, e) => OnPageMessage(e);
        _web.Navigate(AppPage.Address(_server) + "small");
    }

    /// <summary>The page says how tall it is, or that the reader closed it.</summary>
    private void OnPageMessage(CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(AppPage.Address(_server), StringComparison.Ordinal)) return;
        using var json = JsonDocument.Parse(e.WebMessageAsJson);
        var message = json.RootElement;
        if (message.ValueKind != JsonValueKind.Object) return;
        if (message.TryGetProperty("close", out _))
            Dismiss();
        else if (message.TryGetProperty("height", out var height) && height.TryGetInt32(out var cssHeight) && cssHeight > 0)
        {
            ClientSize = new Size(ClientSize.Width, Scaled(cssHeight));
            PutByTheClock();
        }
    }

    /// <summary>
    /// Puts the window by the taskbar, in the screen's free area, as near the clicked icon as
    /// it fits: above a taskbar at the bottom, below one at the top, beside one on either side.
    /// </summary>
    private void PutByTheClock()
    {
        var screen = Screen.FromPoint(_clickedAt);
        var free = screen.WorkingArea;
        var gap = Scaled(Gap);
        var size = Size;
        if (size.Height > free.Height - 2 * gap) Height = size.Height = Math.Max(free.Height - 2 * gap, 1);

        // Along the taskbar, centred on the icon, without leaving the free area.
        int Along(int pointer, int length, int from, int to) => Math.Max(from + gap, Math.Min(pointer - length / 2, to - length - gap));

        Location = TaskbarEdge(screen) switch
        {
            Edge.Top => new Point(Along(_clickedAt.X, size.Width, free.Left, free.Right), free.Top + gap),
            Edge.Left => new Point(free.Left + gap, Along(_clickedAt.Y, size.Height, free.Top, free.Bottom)),
            Edge.Right => new Point(free.Right - size.Width - gap, Along(_clickedAt.Y, size.Height, free.Top, free.Bottom)),
            _ => new Point(Along(_clickedAt.X, size.Width, free.Left, free.Right), free.Bottom - size.Height - gap),
        };
    }

    /// <summary>
    /// The edge the taskbar takes room from. A taskbar that hides itself takes none: it is at
    /// the edge nearest the icon that was clicked.
    /// </summary>
    private Edge TaskbarEdge(Screen screen)
    {
        var (free, whole) = (screen.WorkingArea, screen.Bounds);
        if (free.Bottom < whole.Bottom) return Edge.Bottom;
        if (free.Top > whole.Top) return Edge.Top;
        if (free.Left > whole.Left) return Edge.Left;
        if (free.Right < whole.Right) return Edge.Right;
        (int Distance, Edge Edge)[] edges =
        [
            (whole.Bottom - _clickedAt.Y, Edge.Bottom), (_clickedAt.Y - whole.Top, Edge.Top),
            (_clickedAt.X - whole.Left, Edge.Left), (whole.Right - _clickedAt.X, Edge.Right),
        ];
        return edges.MinBy(edge => edge.Distance).Edge;
    }

    /// <summary>A length at 100% scale, at this screen's scale.</summary>
    private int Scaled(int length) => length * DeviceDpi / 96;

    private Size Scaled(Size size) => new(Scaled(size.Width), Scaled(size.Height));

    private const int WindowCornerPreference = 33;  // DWMWA_WINDOW_CORNER_PREFERENCE
    private const int RoundCorners = 2;             // DWMWCP_ROUND

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
