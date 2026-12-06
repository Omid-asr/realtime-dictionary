using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The main window: an ordinary window frame around a web view (WebView2) that shows the
/// page the tray app serves at /app/. The window adds this start's secret to every request
/// the page makes to the app, and the page goes nowhere else. It opens at about 900 × 620
/// the first time and then where and as it was left; it closes only with its own ✕ or Exit.
/// </summary>
internal sealed class MainWindow : Form
{
    private static readonly Size FirstSize = new(900, 620);

    /// <summary>The web view's own names for the items of a text box's right-click menu that are kept.</summary>
    private static readonly HashSet<string> TextMenuItems = ["undo", "redo", "cut", "copy", "paste", "selectAll"];

    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly WebView2 _view;
    private bool _wasMaximized;

    public MainWindow(TrayServer server, string dataFolder)
    {
        _server = server;
        _dataFolder = dataFolder;
        Text = "دیکشنری";
        Icon = TrayApp.AppIcon(SystemInformation.IconSize);
        BackColor = Color.White;
        MinimumSize = Scaled(new Size(560, 400));
        Size = Scaled(FirstSize);
        StartPosition = FormStartPosition.CenterScreen;
        PutWhereItWasLeft();

        _view = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.White };
        Controls.Add(_view);
        Load += async (_, _) => await OpenPageAsync();
        FormClosing += (_, _) => SavePlacement();
        Resize += (_, _) =>
        {
            if (WindowState != FormWindowState.Minimized) _wasMaximized = WindowState == FormWindowState.Maximized;
        };
    }

    /// <summary>Shows the window, restored if it was minimized, in front of the others.</summary>
    public void ShowInFront()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = _wasMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
        Activate();
    }

    private async Task OpenPageAsync()
    {
        try
        {
            // In Persian, like the page: the text box's right-click menu then offers «جای گذاری» (paste).
            var environment = await CoreWebView2Environment.CreateAsync(
                null, Path.Combine(_dataFolder, "WebView2"), new CoreWebView2EnvironmentOptions { Language = "fa" });
            if (IsDisposed) return;
            await _view.EnsureCoreWebView2Async(environment);
        }
        catch (Exception) when (IsDisposed)
        {
            // Closed with ✕ or Exit while the web view was still starting.
            return;
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or COMException or InvalidOperationException)
        {
            ShowCannotOpen();
            return;
        }
        if (IsDisposed) return;

        var web = _view.CoreWebView2;
        var app = $"http://127.0.0.1:{_server.Port}";
        // Every request the page makes to the app carries the secret; nothing else gets it.
        web.AddWebResourceRequestedFilter($"{app}/*", CoreWebView2WebResourceContext.All);
        web.WebResourceRequested += (_, e) => e.Request.Headers.SetHeader(TrayServer.WindowSecretHeader, _server.WindowSecret);
        // Only the app's own page: no other address opens here or in a new window.
        web.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith($"{app}/app/", StringComparison.Ordinal)) e.Cancel = true;
        };
        web.NewWindowRequested += (_, e) => e.Handled = true;
        // A right-click works only where text is typed, and offers only cut, copy and paste
        // (pasting the key is the first thing a reader does here); elsewhere it does nothing.
        web.ContextMenuRequested += (_, e) =>
        {
            if (!e.ContextMenuTarget.IsEditable)
            {
                e.Handled = true;
                return;
            }
            var items = e.MenuItems;
            for (var i = items.Count - 1; i >= 0; i--)
                if (!TextMenuItems.Contains(items[i].Name)) items.RemoveAt(i);
        };
        web.Settings.AreDevToolsEnabled = false;
        web.Settings.IsStatusBarEnabled = false;
        web.Settings.AreBrowserAcceleratorKeysEnabled = false;
        web.Settings.IsGeneralAutofillEnabled = false;
        web.Settings.IsPasswordAutosaveEnabled = false;
        web.Navigate($"{app}/app/");
    }

    /// <summary>Without Microsoft's web view (part of Windows 11) the page can't show; the window says so.</summary>
    private void ShowCannotOpen()
    {
        _view.Visible = false;
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            RightToLeft = RightToLeft.Yes,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11),
            Text = "این پنجره باز نشد، چون بخشِ نمایشِ صفحه‌ی ویندوز (WebView2) روی این کامپیوتر نیست. " +
                   "دیکشنری همچنان کار می‌کند.",
        });
    }

    /// <summary>
    /// Puts the window where it was left, as big as it was. A place on a screen that is no
    /// longer there is forgotten, and the window opens in the middle of this one.
    /// </summary>
    private void PutWhereItWasLeft()
    {
        if (_server.MainWindowPlacement?.Split(',') is not [var x, var y, var width, var height, var maximized]) return;
        if (!int.TryParse(x, CultureInfo.InvariantCulture, out var left) || !int.TryParse(y, CultureInfo.InvariantCulture, out var top)
            || !int.TryParse(width, CultureInfo.InvariantCulture, out var w) || !int.TryParse(height, CultureInfo.InvariantCulture, out var h))
            return;
        var bounds = new Rectangle(left, top, Math.Max(w, MinimumSize.Width), Math.Max(h, MinimumSize.Height));
        if (!Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds))) return;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        if (maximized == "max") WindowState = FormWindowState.Maximized;
    }

    private void SavePlacement()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        var maximized = WindowState == FormWindowState.Maximized || (WindowState == FormWindowState.Minimized && _wasMaximized);
        _server.SaveMainWindowPlacement(string.Join(',',
            bounds.X.ToString(CultureInfo.InvariantCulture), bounds.Y.ToString(CultureInfo.InvariantCulture),
            bounds.Width.ToString(CultureInfo.InvariantCulture), bounds.Height.ToString(CultureInfo.InvariantCulture),
            maximized ? "max" : "normal"));
    }

    private Size Scaled(Size size) => new(size.Width * DeviceDpi / 96, size.Height * DeviceDpi / 96);
}
