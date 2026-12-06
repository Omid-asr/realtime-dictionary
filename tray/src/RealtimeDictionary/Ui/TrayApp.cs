using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The app as the reader sees it by the clock: the tray icon, its right-click menu, the
/// small window a click on the icon opens, the main window, of which there is only ever
/// one, and the app's Windows notifications. The app runs until Exit, with or without its
/// windows. The icon is grey while the reader paused the app, Lookups stopped for the month,
/// or there is no internet; a key missing or refused is said in the windows instead. The menu and the notifications
/// speak the Explanation Language the reader chose.
/// </summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly TrayServer _server;
    private readonly string _dataFolder;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripItem _open;
    private readonly ToolStripMenuItem _dictionaryMode;
    private readonly ToolStripMenuItem _doubleClick;
    private readonly ToolStripMenuItem _paused;
    private readonly ToolStripItem _exit;
    private readonly NotifyIcon _icon;
    private readonly Icon _readyIcon;
    private readonly Icon _greyIcon;
    private readonly SynchronizationContext _ui;
    private readonly RegisteredWaitHandle _secondStart;
    private readonly RegisteredWaitHandle _exitAsked;
    private MainWindow? _mainWindow;
    private SmallWindow? _smallWindow;
    private volatile bool _exiting;

    /// <param name="showWindowSignal">Set by a second start of the app, to show this copy's main window.</param>
    /// <param name="exitSignal">Set by a start that asks the running copy to exit: the install step's, before it puts a new build in place.</param>
    public TrayApp(TrayServer server, string dataFolder, WaitHandle showWindowSignal, WaitHandle exitSignal)
    {
        _server = server;
        _dataFolder = dataFolder;
        var switches = server.Settings.Switches;

        // The approved prototype's menu: the two extra ways in, then Pause, each with a tick when
        // on. Its words are put on it, in the reader's language, by ShowState.
        _menu = new ContextMenuStrip();
        _open = _menu.Items.Add("", null, (_, _) => ShowMainWindow());
        _open.Font = new Font(_open.Font, FontStyle.Bold);
        _menu.Items.Add(new ToolStripSeparator());
        _dictionaryMode = new ToolStripMenuItem("", null, (_, _) => switches.Set(dictionaryMode: !switches.DictionaryMode));
        _doubleClick = new ToolStripMenuItem("", null, (_, _) => switches.Set(doubleClick: !switches.DoubleClick));
        _paused = new ToolStripMenuItem("", null, (_, _) => switches.Set(paused: !switches.Paused));
        _menu.Items.AddRange([_dictionaryMode, _doubleClick, new ToolStripSeparator(), _paused, new ToolStripSeparator()]);
        _exit = _menu.Items.Add("", null, (_, _) => Exit());
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _readyIcon = AppIcon(SystemInformation.SmallIconSize);
        _greyIcon = GreyCopy(_readyIcon);
        _icon = new NotifyIcon
        {
            Icon = _readyIcon,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        // Listening first, so that a change made in between (on a page: Ctrl twice) is not missed.
        server.Settings.Changed += OnChanged;
        server.Access.Changed += OnChanged;
        server.Access.Announced += OnAnnounced;
        ShowState();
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
        _exitAsked = ThreadPool.RegisterWaitForSingleObject(
            exitSignal, (_, _) => ExitFromAnyThread(), null, Timeout.Infinite, executeOnlyOnce: true);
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

    /// <summary>Exit asked from another thread: by the main window's own button, from the server's thread, or by the install step's signal.</summary>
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

    /// <summary>
    /// A setting for reading was changed (a switch, a choice, the sites turned off or the panel's
    /// place): in the menu, in a window, or on a page (Ctrl twice, "Turn off on this site", a drag
    /// of the panel). Or what keeps Lookups from Claude changed: the month's stop, no internet,
    /// the cost reminder. On whatever thread did it.
    /// </summary>
    private void OnChanged() => FromAnyThread(() =>
    {
        ShowState();
        // The windows show the switches too, Pause and the stops in their status, the language in
        // every word, and the main window the sites turned off and whether the panel can be put back.
        if (_smallWindow is { IsDisposed: false }) _smallWindow.ShowAgain();
        if (_mainWindow is { IsDisposed: false }) _mainWindow.ShowAgain();
    });

    /// <summary>The reminder or a stop is due its Windows notification, once a month: shown from the icon, in the reader's language.</summary>
    private void OnAnnounced(Announcement announced) => FromAnyThread(() =>
    {
        var (title, line) = AppText.In(_server.Settings.Choices.Now).Notification(announced);
        _icon.ShowBalloonTip(10_000, title, line, announced == Announcement.CostReminder ? ToolTipIcon.Info : ToolTipIcon.Warning);
    });

    /// <summary>
    /// Puts the menu's words in the reader's language and the switches' state on its ticks;
    /// and on the icon, whether a new Lookup can be made: grey when not, and why when pointed
    /// at. A stop comes before Pause, and Pause before no internet, as in the windows' status.
    /// </summary>
    private void ShowState()
    {
        var now = _server.Settings.Switches.Now;
        var access = _server.Access.Now;
        var text = AppText.In(_server.Settings.Choices.Now);
        _menu.RightToLeft = text.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
        _open.Text = text.OpenMainWindow;
        _dictionaryMode.Text = text.DictionaryMode;
        _doubleClick.Text = text.DoubleClick;
        _paused.Text = text.Pause;
        _exit.Text = text.Exit;
        _dictionaryMode.Checked = now.DictionaryMode;
        _doubleClick.Checked = now.DoubleClick;
        _paused.Checked = now.Paused;
        var why = access.Stop is not null ? text.WhileStopped
            : now.Paused ? text.WhilePaused
            : access.Offline ? text.WhileOffline
            : null;
        _icon.Icon = why is null ? _readyIcon : _greyIcon;
        _icon.Text = why ?? text.AppName;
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
        StopListening();
        _secondStart.Unregister(null);
        _exitAsked.Unregister(null);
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

    /// <summary>A grey copy of an icon, a little faded, as Windows shows a program that is switched off.</summary>
    private static Icon GreyCopy(Icon icon)
    {
        using var colour = icon.ToBitmap();
        using var grey = new Bitmap(colour.Width, colour.Height, PixelFormat.Format32bppArgb);
        using (var canvas = Graphics.FromImage(grey))
        using (var greying = new ImageAttributes())
        {
            // Each colour to its brightness; the see-through parts stay as they were, the rest a little fainter.
            greying.SetColorMatrix(new ColorMatrix(
            [
                [0.299f, 0.299f, 0.299f, 0, 0],
                [0.587f, 0.587f, 0.587f, 0, 0],
                [0.114f, 0.114f, 0.114f, 0, 0],
                [0, 0, 0, 0.7f, 0],
                [0, 0, 0, 0, 1],
            ]));
            canvas.DrawImage(colour, new Rectangle(0, 0, grey.Width, grey.Height), 0, 0, colour.Width, colour.Height,
                GraphicsUnit.Pixel, greying);
        }

        // Windows gives the bitmap's icon a handle that nobody owns; the copy owns its own.
        var handle = grey.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopListening();
            _mainWindow?.Dispose();
            _smallWindow?.Dispose();
            _icon.Dispose();
            _menu.Dispose();
            _readyIcon.Dispose();
            _greyIcon.Dispose();
        }
        base.Dispose(disposing);
    }

    private void StopListening()
    {
        _server.Settings.Changed -= OnChanged;
        _server.Access.Changed -= OnChanged;
        _server.Access.Announced -= OnAnnounced;
    }
}
