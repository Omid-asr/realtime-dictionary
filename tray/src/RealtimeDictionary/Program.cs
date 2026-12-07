using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using RealtimeDictionary.Ui;

namespace RealtimeDictionary;

internal static class Program
{
    /// <summary>How Windows starts the app at sign-in: by the clock, with no window.</summary>
    private const string Background = "--background";

    /// <summary>
    /// Asks the running copy to exit, as its own Exit does, waits until it has, and starts
    /// nothing. The install step uses it. Ends with 0 when no copy runs any more, and with 1 when
    /// the running copy is still there after <see cref="ExitWait"/> (a build from before this
    /// option doesn't hear the request).
    /// </summary>
    private const string ExitRunningCopy = "--exit";

    private static readonly TimeSpan ExitWait = TimeSpan.FromSeconds(20);

    [STAThread]
    private static void Main(string[] args)
    {
        var copy = AppCopy.From(args);
        if (copy is null)
        {
            MessageBox.Show($"{AppCopy.TrialOption} needs a folder after it.", "Realtime Dictionary", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 2;
            return;
        }
        var background = args.Contains(Background);

        // One copy per Windows user. Starting the app again shows the running copy's main
        // window; a start by Windows at sign-in, when the app already runs, does nothing.
        using var oneCopy = new Mutex(initiallyOwned: true, $@"Local\{copy.Name}.TrayApp", out var isFirst);
        using var showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{copy.Name}.ShowMainWindow");
        using var exit = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{copy.Name}.Exit");
        if (args.Contains(ExitRunningCopy))
        {
            Environment.ExitCode = isFirst || AskToExit(exit, oneCopy) ? 0 : 1;
            return;
        }
        if (!isFirst)
        {
            if (!background)
            {
                // This start came from the reader, so it may hand the front of the screen to the running copy.
                AllowSetForegroundWindow(AnyProcess);
                showWindow.Set();
            }
            return;
        }

        ApplicationConfiguration.Initialize();

        TrayApp? trayApp = null;
        TrayServer server;
        // The window thread's own control: the reading side's panel window is made and used on this thread.
        using var windowThread = new Control();
        windowThread.CreateControl();
        using var desktop = new ReadingSide.WindowsDesktop(windowThread);
        try
        {
            // Started off the window thread, so it never waits on the window's message loop.
            server = Task.Run(() => TrayServer.StartAsync(new TrayServerOptions
            {
                DataFolder = copy.DataFolder,
                Ports = copy.IsTrial ? AppCopy.TrialPorts : TrayServer.DefaultPorts,
                StartCommand = !copy.IsTrial && CanStartOnItsOwn() ? $"\"{Environment.ProcessPath}\" {Background}" : null,
                OnExitAsked = () => trayApp?.ExitFromAnyThread(),
                OnOpenMainWindow = section => trayApp?.OpenMainWindowFromAnyThread(section),
                ChooseFileToSave = file => trayApp?.ChooseFileFromAnyThread(file) ?? Task.FromResult<string?>(null),
                Desktop = desktop,
            })).GetAwaiter().GetResult();
        }
        catch (IOException e)
        {
            MessageBox.Show(e.Message, "Realtime Dictionary", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (server.ReadingApps is not null) desktop.StartPanel(server, copy.DataFolder);

        using (trayApp = new TrayApp(server, copy.DataFolder, showWindow, exit))
        {
            // Started by the reader, the app opens its main window: on the first start, on the page that asks for the key.
            if (!background) trayApp.ShowMainWindow();
            Application.Run(trayApp);
        }

        Task.Run(async () => await server.DisposeAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Asks the running copy to exit, and waits until it is gone: its hold on the one-copy
    /// lock ends with it. False when it still runs after <see cref="ExitWait"/>.
    /// </summary>
    private static bool AskToExit(EventWaitHandle exit, Mutex oneCopy)
    {
        exit.Set();
        try
        {
            return oneCopy.WaitOne(ExitWait);
        }
        catch (AbandonedMutexException)
        {
            // It ended without letting go of the lock, as a program does when it ends: it is gone all the same.
            return true;
        }
    }

    /// <summary>
    /// Whether this copy carries its own .NET, so that Windows can start it at sign-in. A copy
    /// built for development runs only under the .NET tools of this user, which Windows'
    /// start doesn't find: such a copy never adds itself to Windows' list.
    /// </summary>
    private static bool CanStartOnItsOwn()
    {
        // .NET's core library sits beside the app only when the app carries its own .NET; in a
        // single-file app it is inside the app and has no file of its own, which is what the
        // empty location says (the build's warning about it is the point here).
#pragma warning disable IL3000
        var coreLibrary = typeof(object).Assembly.Location;
#pragma warning restore IL3000
        return coreLibrary.Length == 0
            || string.Equals(Path.GetDirectoryName(coreLibrary), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
                StringComparison.OrdinalIgnoreCase);
    }

    private const int AnyProcess = -1;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}

/// <summary>
/// Which copy of the app a start is about: the reader's own, or a trial copy. A trial copy keeps
/// its data in a folder of its own, for trying a build without touching the reader's Notebook.
/// It runs beside the reader's own copy, as a copy of its own; it listens on ports the extension
/// doesn't look at, so the reader's browser never reaches it; and it never adds itself to
/// Windows' start list.
/// </summary>
/// <param name="Name">What the copy's signals to its other starts are named after.</param>
/// <param name="DataFolder">Where the copy keeps the Notebook, the settings and the API key.</param>
/// <param name="IsTrial">Whether this is a trial copy.</param>
public sealed record AppCopy(string Name, string DataFolder, bool IsTrial)
{
    /// <summary>Followed by a folder: a trial copy, with its data in that folder.</summary>
    public const string TrialOption = "--trial-data-folder";

    /// <summary>
    /// The ports a trial copy tries. None is in <see cref="TrayServer.DefaultPorts"/>, which the
    /// extension carries.
    /// </summary>
    public static readonly IReadOnlyList<int> TrialPorts = [49613, 49631, 49659];

    /// <summary>The copy a start's arguments ask for; null when they ask for a trial copy but name no folder.</summary>
    public static AppCopy? From(string[] args)
    {
        var at = Array.IndexOf(args, TrialOption);
        if (at < 0)
        {
            var readersFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), TrayServer.AppName);
            return new AppCopy(TrayServer.AppName, readersFolder, IsTrial: false);
        }
        if (at + 1 == args.Length || args[at + 1].StartsWith("--", StringComparison.Ordinal)) return null;

        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[at + 1]));
        var folderHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder.ToUpperInvariant())));
        return new AppCopy($"{TrayServer.AppName}.Trial.{folderHash[..16]}", folder, IsTrial: true);
    }
}
