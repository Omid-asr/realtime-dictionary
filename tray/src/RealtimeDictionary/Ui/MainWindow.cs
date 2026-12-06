using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The main window: an ordinary window frame around the page the tray app serves at /app/
/// (see <see cref="AppPage"/>). It opens at about 900 × 620 the first time and then where
/// and as it was left; it closes only with its own ✕ or Exit.
/// </summary>
internal sealed class MainWindow : Form
{
    private static readonly Size FirstSize = new(900, 620);

    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly WebView2 _view;
    private CoreWebView2? _web;
    /// <summary>The section to open the page on, when one was asked for before the page was there.</summary>
    private string? _firstSection;
    private bool _wasMaximized;

    public MainWindow(TrayServer server, string dataFolder)
    {
        _server = server;
        _dataFolder = dataFolder;
        Text = AppText.In(server.Settings.Choices.Now).AppName;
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

    /// <summary>
    /// Shows the window, restored if it was minimized, in front of the others: on a section
    /// of its page, or as it was left when the section is null.
    /// </summary>
    public void ShowInFront(string? section = null)
    {
        if (section is not null) OpenSection(section);
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = _wasMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
        Activate();
    }

    /// <summary>
    /// A setting was changed elsewhere (the tray menu, the small window, a page), or in this
    /// window; or what keeps Lookups from Claude changed. The page shows it all again, in the
    /// language chosen, and so does the title.
    /// </summary>
    public void ShowAgain()
    {
        Text = AppText.In(_server.Settings.Choices.Now).AppName;
        _web?.PostWebMessageAsJson("""{"changed":true}""");
    }

    private async Task OpenPageAsync()
    {
        _web = await AppPage.StartAsync(this, _view, _server, _dataFolder);
        _web?.Navigate(AppPage.Address(_server) + (_firstSection is null ? "" : $"#{_firstSection}"));
    }

    /// <summary>Puts the page on a section; the page follows the part of its address after "#".</summary>
    private void OpenSection(string section)
    {
        if (_web is null) _firstSection = section;
        else _web.Navigate($"{AppPage.Address(_server)}#{section}");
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
