using System.Runtime.InteropServices;
using System.Windows.Forms;
using RealtimeDictionary.Ui;

namespace RealtimeDictionary;

internal static class Program
{
    /// <summary>How Windows starts the app at sign-in: by the clock, with no window.</summary>
    private const string Background = "--background";

    [STAThread]
    private static void Main(string[] args)
    {
        var background = args.Contains(Background);

        // One copy per Windows user. Starting the app again shows the running copy's main
        // window; a start by Windows at sign-in, when the app already runs, does nothing.
        using var oneCopy = new Mutex(initiallyOwned: true, @"Local\RealtimeDictionary.TrayApp", out var isFirst);
        using var showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\RealtimeDictionary.ShowMainWindow");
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

        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RealtimeDictionary");

        TrayApp? trayApp = null;
        TrayServer server;
        try
        {
            // Started off the window thread, so it never waits on the window's message loop.
            server = Task.Run(() => TrayServer.StartAsync(new TrayServerOptions
            {
                DataFolder = dataFolder,
                StartCommand = CanStartOnItsOwn() ? $"\"{Environment.ProcessPath}\" {Background}" : null,
                OnExitAsked = () => trayApp?.ExitFromAnyThread(),
                OnOpenMainWindow = section => trayApp?.OpenMainWindowFromAnyThread(section),
                ChooseFileToSave = file => trayApp?.ChooseFileFromAnyThread(file) ?? Task.FromResult<string?>(null),
            })).GetAwaiter().GetResult();
        }
        catch (IOException e)
        {
            MessageBox.Show(e.Message, "Realtime Dictionary", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (trayApp = new TrayApp(server, dataFolder, showWindow))
        {
            // Started by the reader, the app opens its main window: on the first start, on the page that asks for the key.
            if (!background) trayApp.ShowMainWindow();
            Application.Run(trayApp);
        }

        Task.Run(async () => await server.DisposeAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Whether this copy carries its own .NET, so that Windows can start it at sign-in. A copy
    /// built for development runs only under the .NET tools of this user, which Windows'
    /// start doesn't find: such a copy never adds itself to Windows' list.
    /// </summary>
    private static bool CanStartOnItsOwn()
    {
        // .NET's core library sits beside the app only when the app carries its own .NET; in a
        // single-file app it is inside the app and has no file of its own.
        var coreLibrary = typeof(object).Assembly.Location;
        return coreLibrary.Length == 0
            || string.Equals(Path.GetDirectoryName(coreLibrary), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
                StringComparison.OrdinalIgnoreCase);
    }

    private const int AnyProcess = -1;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
