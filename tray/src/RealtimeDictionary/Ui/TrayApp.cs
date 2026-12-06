using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The app as the reader sees it by the clock: the tray icon, its right-click menu, the
/// small window a click on the icon opens, and the main window, of which there is only ever
/// one. The app runs until Exit, with or without its windows. The icon is grey while the
/// reader has paused the app. The menu speaks the Explanation Language the reader chose.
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
    private readonly Icon _pausedIcon;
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
        var switches = server.Switches;

        // The approved prototype's menu: the two extra ways in, then Pause, each with a tick when
        // on. Its words are put on it, in the reader's language, by ShowSettings.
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
        _pausedIcon = GreyCopy(_readyIcon);
        _icon = new NotifyIcon
        {
            Icon = _readyIcon,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        // Listening first, so that a change made in between (on a page: Ctrl twice) is not missed.
        switches.Changed += OnSettingsChanged;
        server.Choices.Changed += OnSettingsChanged;
        server.SitesOff.Changed += OnSettingsChanged;
        ShowSettings();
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

    /// <summary>
    /// A switch, a choice or the sites turned off were changed: in the menu, in a window, or
    /// on a page (Ctrl twice, "Turn off on this site"), on whatever thread did it.
    /// </summary>
    private void OnSettingsChanged() => FromAnyThread(() =>
    {
        ShowSettings();
        // The windows show the switches too, Pause in their status, the language in every word,
        // and the main window the sites turned off.
        if (_smallWindow is { IsDisposed: false }) _smallWindow.SettingsChanged();
        if (_mainWindow is { IsDisposed: false }) _mainWindow.SettingsChanged();
    });

    /// <summary>
    /// Puts the menu's words in the reader's language and the switches' state on its ticks,
    /// and Pause on the icon: grey, and saying so when pointed at.
    /// </summary>
    private void ShowSettings()
    {
        var now = _server.Switches.Now;
        var text = AppText.In(_server.Choices.Now);
        _menu.RightToLeft = text.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
        _open.Text = text.OpenMainWindow;
        _dictionaryMode.Text = text.DictionaryMode;
        _doubleClick.Text = text.DoubleClick;
        _paused.Text = text.Pause;
        _exit.Text = text.Exit;
        _dictionaryMode.Checked = now.DictionaryMode;
        _doubleClick.Checked = now.DoubleClick;
        _paused.Checked = now.Paused;
        _icon.Icon = now.Paused ? _pausedIcon : _readyIcon;
        _icon.Text = now.Paused ? text.WhilePaused : text.AppName;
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
        _server.Switches.Changed -= OnSettingsChanged;
        _server.Choices.Changed -= OnSettingsChanged;
        _server.SitesOff.Changed -= OnSettingsChanged;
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
            _server.Switches.Changed -= OnSettingsChanged;
            _server.Choices.Changed -= OnSettingsChanged;
            _server.SitesOff.Changed -= OnSettingsChanged;
            _mainWindow?.Dispose();
            _smallWindow?.Dispose();
            _icon.Dispose();
            _menu.Dispose();
            _readyIcon.Dispose();
            _pausedIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
