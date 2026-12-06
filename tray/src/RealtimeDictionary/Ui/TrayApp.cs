using System.Drawing;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The app as the reader sees it by the clock: the tray icon, its right-click menu, and the
/// main window, of which there is only ever one. The app runs until Exit, with or without
/// the window.
/// </summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _icon;
    private readonly SynchronizationContext _ui;
    private readonly RegisteredWaitHandle _secondStart;
    private MainWindow? _window;
    private volatile bool _exiting;

    /// <param name="showWindowSignal">Set by a second start of the app, to show this copy's main window.</param>
    public TrayApp(TrayServer server, string dataFolder, WaitHandle showWindowSignal)
    {
        _server = server;
        _dataFolder = dataFolder;
        _menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        var open = _menu.Items.Add("باز کردن پنجره‌ی اصلی", null, (_, _) => ShowMainWindow());
        open.Font = new Font(open.Font, FontStyle.Bold);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("خروج از برنامه", null, (_, _) => Exit());
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _icon = new NotifyIcon
        {
            Icon = AppIcon(SystemInformation.SmallIconSize),
            Text = "دیکشنری",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        // Until the small window by the clock exists, a click on the icon opens the main window.
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ShowMainWindow();
        };

        _secondStart = ThreadPool.RegisterWaitForSingleObject(
            showWindowSignal, (_, _) => _ui.Post(_ => ShowMainWindow(), null), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>Shows the main window, opening it if it is closed, and brings it to the front.</summary>
    public void ShowMainWindow()
    {
        if (_exiting) return;
        if (_window is null || _window.IsDisposed) _window = new MainWindow(_server, _dataFolder);
        _window.ShowInFront();
    }

    /// <summary>
    /// Exit from the main window's own button, which asks from the server's thread. Asked
    /// again once the app is ending, it does nothing.
    /// </summary>
    public void ExitFromAnyThread()
    {
        if (_exiting) return;
        try
        {
            _ui.Post(_ => Exit(), null);
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException)
        {
            // The window thread has already ended: the app is exiting anyway.
        }
    }

    /// <summary>Closes the window and removes the icon. The app ends once its server has stopped.</summary>
    public void Exit()
    {
        if (_exiting) return;
        _exiting = true;
        _secondStart.Unregister(null);
        _window?.Close();
        _icon.Visible = false;
        ExitThread();
    }

    /// <summary>The app's icon, at the size asked for, from the icon file built into the app.</summary>
    public static Icon AppIcon(Size size)
    {
        using var file = BuiltInFile.Open("RealtimeDictionary.app.ico");
        return new Icon(file, size);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _window?.Dispose();
            _icon.Dispose();
            _menu.Dispose();
        }
        base.Dispose(disposing);
    }
}
