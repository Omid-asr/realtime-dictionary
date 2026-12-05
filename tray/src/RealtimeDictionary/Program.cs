using System.Windows.Forms;
using RealtimeDictionary.Ui;

namespace RealtimeDictionary;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per Windows user: a second start does nothing.
        using var oneCopy = new Mutex(initiallyOwned: true, @"Local\RealtimeDictionary.TrayApp", out var isFirst);
        if (!isFirst) return;

        ApplicationConfiguration.Initialize();

        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RealtimeDictionary");
        var keys = new ApiKeyStore(dataFolder);

        TrayServer server;
        try
        {
            // Started off the window thread, so it never waits on the window's message loop.
            server = Task.Run(() => TrayServer.StartAsync(new TrayServerOptions { DataFolder = dataFolder }))
                .GetAwaiter().GetResult();
        }
        catch (IOException e)
        {
            MessageBox.Show(e.Message, "Realtime Dictionary", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        menu.Items.Add("وارد کردن کلید…", null, (_, _) => ApiKeyBox.AskAndSave(keys));
        menu.Items.Add("خروج", null, (_, _) => Application.Exit());
        using var icon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Realtime Dictionary",
            ContextMenuStrip = menu,
            Visible = true,
        };

        // Asked once, on the first start. Until a key is saved, Lookups answer "no key".
        if (!keys.HasKey) ApiKeyBox.AskAndSave(keys);

        Application.Run();

        icon.Visible = false;
        Task.Run(async () => await server.DisposeAsync()).GetAwaiter().GetResult();
    }
}
