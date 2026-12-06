using System.Drawing;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The app as the reader sees it by the clock: the tray icon, its right-click menu, the
/// small window a click on the icon opens, and the main window, of which there is only ever
/// one. The app runs until Exit, with or without its windows.
/// </summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _icon;
    private readonly SynchronizationContext _ui;
    private readonly RegisteredWaitHandle _secondStart;
    private MainWindow? _mainWindow;
    private SmallWindow? _smallWindow;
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
        // A click opens or closes the small window. A double-click is not special: it leaves
        // the small window open, as a click on a closed one does (the approved prototype).
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ClickedIcon();
        };
        _icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) ShowSmallWindow();
        };

        _secondStart = ThreadPool.RegisterWaitForSingleObject(
            showWindowSignal, (_, _) => _ui.Post(_ => ShowMainWindow(), null), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// Shows the main window, opening it if it is closed, and brings it to the front: on a
    /// section, or as it was left when the section is null.
    /// </summary>
    public void ShowMainWindow(string? section = null)
    {
        if (_exiting) return;
        if (_mainWindow is null || _mainWindow.IsDisposed) _mainWindow = new MainWindow(_server, _dataFolder);
        _mainWindow.ShowInFront(section);
    }

    /// <summary>The small window's buttons, which ask from the server's thread: it closes, and the main window opens.</summary>
    public void OpenMainWindowFromAnyThread(string? section) => FromAnyThread(() =>
    {
        if (_smallWindow is { IsDisposed: false }) _smallWindow.Dismiss();
        ShowMainWindow(section);
    });

    /// <summary>Exit from the main window's own button, which asks from the server's thread.</summary>
    public void ExitFromAnyThread() => FromAnyThread(Exit);

    /// <summary>
    /// Asks the reader where to save a file, in Windows' own "Save as" window over the main
    /// window, and gives back the path chosen; null when the reader cancelled or the app is ending.
    /// </summary>
    public Task<string?> ChooseFileFromAnyThread(FileToSave file)
    {
        var chosen = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (_exiting) return Task.FromResult<string?>(null);
        try
        {
            _ui.Post(_ =>
            {
                try
                {
                    chosen.TrySetResult(_exiting ? null : ChooseFile(file));
                }
                catch (Exception e)
                {
                    chosen.TrySetException(e);
                }
            }, null);
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException)
        {
            // The window thread has already ended: the app is exiting anyway.
            chosen.TrySetResult(null);
        }
        return chosen.Task;
    }

    private string? ChooseFile(FileToSave file)
    {
        using var window = new SaveFileDialog
        {
            Title = file.Title,
            FileName = file.SuggestedName,
            Filter = file.Filter,
            AddExtension = true,
            OverwritePrompt = true,
        };
        // Over the main window, which waits for it, as any program's "Save as" does.
        var answer = _mainWindow is { IsDisposed: false, Visible: true } main ? window.ShowDialog(main) : window.ShowDialog();
        return answer == DialogResult.OK ? window.FileName : null;
    }

    /// <summary>Does this on the windows' thread. Asked once the app is ending, it does nothing.</summary>
    private void FromAnyThread(Action action)
    {
        if (_exiting) return;
        try
        {
            _ui.Post(_ => action(), null);
        }
        catch (Exception e) when (e is InvalidOperationException or ObjectDisposedException)
        {
            // The window thread has already ended: the app is exiting anyway.
        }
    }

    /// <summary>
    /// Opens the small window, or closes it when it is open. Pressing on the icon takes the
    /// focus from an open small window, which closes it, before the click arrives: that
    /// click then leaves it closed.
    /// </summary>
    private void ClickedIcon()
    {
        if (_exiting) return;
        if (_smallWindow is { IsDisposed: false } small && (small.Visible || small.JustClosed))
            small.Dismiss();
        else
            ShowSmallWindow();
    }

    private void ShowSmallWindow()
    {
        if (_exiting) return;
        if (_smallWindow is null || _smallWindow.IsDisposed) _smallWindow = new SmallWindow(_server, _dataFolder);
        _smallWindow.ShowByTheClock();
    }

    /// <summary>Closes the window and removes the icon. The app ends once its server has stopped.</summary>
    public void Exit()
    {
        if (_exiting) return;
        _exiting = true;
        _secondStart.Unregister(null);
        _smallWindow?.Dispose();
        _mainWindow?.Close();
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
            _mainWindow?.Dispose();
            _smallWindow?.Dispose();
            _icon.Dispose();
            _menu.Dispose();
        }
        base.Dispose(disposing);
    }
}
