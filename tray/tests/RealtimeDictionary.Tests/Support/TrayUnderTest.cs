using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// The tray app's server, started in this process exactly as the app starts it, with only
/// the call to Claude replaced by <see cref="FakeClaude"/>, and the calls to other companies
/// by <see cref="FakeOtherCompanies"/>.
/// </summary>
public sealed class TrayUnderTest : IAsyncDisposable
{
    /// <summary>The extension's fixed id, as set by the key in its manifest.</summary>
    public const string ExtensionOrigin = "chrome-extension://kloojoojffigcbojihlednpkajhpodkk";
    public const string TestApiKey = "not-a-real-key-for-the-fake-claude-9Zx1";

    /// <summary>What the app under test asks Windows to run at sign-in.</summary>
    public const string TestStartCommand = "\"C:\\Programs\\Realtime Dictionary\\RealtimeDictionary.exe\" --background";

    public FakeClaude Claude { get; } = new();
    public FakeOtherCompanies Others { get; } = new();

    /// <summary>The Windows desktop the reading side works on: null unless the test asked for one.</summary>
    public FakeDesktop? Desktop { get; private set; }
    public TrayServer Server { get; private set; } = null!;
    private TrayServerOptions _options = null!;

    public string DataFolder { get; } = Directory.CreateTempSubdirectory("rtd-test-").FullName;

    /// <summary>
    /// Where the app under test lists itself to start with Windows: a registry key of its
    /// own under the current user, in place of Windows' real list.
    /// </summary>
    public string StartWithWindowsKey { get; } = $@"Software\RealtimeDictionary.Tests\{Guid.NewGuid():N}\Run";

    /// <summary>Completed when the reader asks the app to exit from the main window.</summary>
    public TaskCompletionSource ExitAsked { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The sections the small window asked the main window to open on, in order; null for "where it was".</summary>
    public ConcurrentQueue<string?> MainWindowAsked { get; } = new();

    /// <summary>The files the app asked the reader where to save, in order.</summary>
    public ConcurrentQueue<FileToSave> FilesAsked { get; } = new();

    /// <summary>
    /// How the reader answers the app's "Save as" window: by default, the name offered in a
    /// folder of the test's own; null for cancelled.
    /// </summary>
    public Func<FileToSave, string?> ChooseFile { get; set; }

    /// <summary>The test's folder of saved files.</summary>
    public string SavedFolder => Path.Combine(DataFolder, "saved");

    /// <summary>A client that calls the way the app's own main window does.</summary>
    public HttpClient Window { get; private set; } = null!;

    private TrayUnderTest()
    {
        ChooseFile = file => Path.Combine(SavedFolder, file.SuggestedName);
    }

    /// <summary>The time the app sees. A test moves it by setting <see cref="TestClock.Now"/>.</summary>
    public TestClock Clock { get; } = new();

    /// <summary>The Notebook's file, as the app wrote it.</summary>
    public NotebookFile Notebook => new(DataFolder);

    /// <summary>A client that calls the way the extension's background script does.</summary>
    public HttpClient Extension { get; private set; } = null!;

    /// <param name="startCommand">What the app asks Windows to run at sign-in; null for a copy that can't start on its own.</param>
    public static async Task<TrayUnderTest> StartAsync(
        string? apiKey = TestApiKey, IReadOnlyList<int>? ports = null, bool realClaude = false,
        string? startCommand = TestStartCommand, bool desktop = false, bool englishText = true)
    {
        var tray = new TrayUnderTest();
        if (desktop) tray.Desktop = new FakeDesktop(tray.Clock);
        if (apiKey is not null) new ApiKeyStore(tray.DataFolder).Save(apiKey);
        tray._options = new TrayServerOptions
        {
            DataFolder = tray.DataFolder,
            Ports = ports ?? [FreePort()],
            ClaudeHttp = realClaude ? null : tray.Claude,
            OtherCompaniesHttp = tray.Others,
            Clock = tray.Clock,
            StartWithWindowsKey = tray.StartWithWindowsKey,
            StartCommand = startCommand,
            OnExitAsked = () => tray.ExitAsked.TrySetResult(),
            OnOpenMainWindow = section => tray.MainWindowAsked.Enqueue(section),
            ChooseFileToSave = file =>
            {
                tray.FilesAsked.Enqueue(file);
                Directory.CreateDirectory(tray.SavedFolder);
                return Task.FromResult(tray.ChooseFile(file));
            },
            Desktop = tray.Desktop,
        };
        // A PC whose Windows has no English text recognition installed.
        if (!englishText) tray._options = tray._options with { EnglishTextRecognition = () => null };
        try
        {
            for (var tries = 1; ; tries++)
            {
                try
                {
                    tray.Server = await TrayServer.StartAsync(tray._options);
                    break;
                }
                catch (IOException) when (ports is null && tries < 5)
                {
                    // A test running beside this one took the free port first: another one is found.
                    tray._options = tray._options with { Ports = [FreePort()] };
                }
            }
        }
        catch
        {
            // An app that didn't start leaves nothing behind either.
            tray.RemoveTraces();
            throw;
        }
        tray.Extension = tray.CallerFrom(ExtensionOrigin);
        tray.Window = tray.WindowCaller();
        return tray;
    }

    /// <summary>
    /// A client that calls the way the main window does: with the secret of this start, and
    /// as a page of the app's own address.
    /// </summary>
    public HttpClient WindowCaller(string? secret = null)
    {
        var client = CallerFrom($"http://127.0.0.1:{Server.Port}");
        client.DefaultRequestHeaders.Add(TrayServer.WindowSecretHeader, secret ?? Server.WindowSecret);
        return client;
    }

    /// <summary>The command listed for the app in <see cref="StartWithWindowsKey"/>, or null when there is none.</summary>
    public string? StartWithWindowsEntry
    {
        get
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(StartWithWindowsKey);
            return key?.GetValue(TrayServer.AppName) as string;
        }
    }

    /// <summary>
    /// Makes <see cref="StartWithWindowsKey"/> one this user can read but not change, as a
    /// policy or another program may. Disposing unlocks it.
    /// </summary>
    public IDisposable LockStartWithWindowsList()
    {
        var user = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
        var deny = new System.Security.AccessControl.RegistryAccessRule(user,
            System.Security.AccessControl.RegistryRights.SetValue | System.Security.AccessControl.RegistryRights.CreateSubKey,
            System.Security.AccessControl.AccessControlType.Deny);
        ChangeAccess(security => security.AddAccessRule(deny));
        return new Unlock(() => ChangeAccess(security => security.RemoveAccessRule(deny)));
    }

    /// <summary>Changes who may do what with <see cref="StartWithWindowsKey"/>, which the app made at its start.</summary>
    private void ChangeAccess(Action<System.Security.AccessControl.RegistrySecurity> change)
    {
        using var forAccess = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(StartWithWindowsKey,
            Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree,
            System.Security.AccessControl.RegistryRights.ReadPermissions | System.Security.AccessControl.RegistryRights.ChangePermissions)!;
        var security = forAccess.GetAccessControl();
        change(security);
        forAccess.SetAccessControl(security);
    }

    private sealed class Unlock(Action unlock) : IDisposable
    {
        public void Dispose() => unlock();
    }

    /// <summary>This month's Overview, as the windows read it.</summary>
    public async Task<JsonElement> OverviewAsync()
    {
        using var reply = await Window.GetAsync("/app/api/overview");
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A page of the Notebook's list, as the main window reads it.</summary>
    /// <param name="query">The order, filter, search and where the page starts, as in "?order=az&amp;from=50".</param>
    public async Task<JsonElement> NotebookAsync(string query = "")
    {
        using var reply = await Window.GetAsync($"/app/api/notebook{query}");
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>One Lookup in full, as the main window reads it when its row is clicked.</summary>
    public async Task<JsonElement> LookupInFullAsync(string lookupId)
    {
        using var reply = await Window.GetAsync($"/app/api/notebook/{lookupId}");
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A change the main window's Notebook asks for, as in ("known", new { lookupId, known = true }).</summary>
    public Task<HttpResponseMessage> NotebookChangeAsync(string change, object request) =>
        Window.PostAsync($"/app/api/notebook/{change}", JsonContent.Create(request));

    /// <summary>Marks a Lookup's Expression Known («بلدم»), or takes the mark off, as the Notebook's button does.</summary>
    public async Task MarkKnownAsync(string lookupId, bool known = true)
    {
        using var reply = await NotebookChangeAsync("known", new { lookupId, known });
        reply.EnsureSuccessStatusCode();
    }

    /// <summary>Flags a Lookup's answer («جواب خوب نبود»), or takes the Flag off, as the Notebook's button does.</summary>
    public async Task FlagAsync(string lookupId, string? note = null, bool flagged = true)
    {
        using var reply = await NotebookChangeAsync("flag", new { lookupId, flagged, note });
        reply.EnsureSuccessStatusCode();
    }

    /// <summary>Moves Lookups to a Reading Source, as the Notebook does.</summary>
    public async Task MoveAsync(IEnumerable<string> lookupIds, string sourceId)
    {
        using var reply = await NotebookChangeAsync("move", new { lookupIds, sourceId });
        reply.EnsureSuccessStatusCode();
    }

    /// <summary>Deletes some Lookups or a whole Reading Source, as the Notebook does after its one confirmation; gives back how many were deleted.</summary>
    public async Task<int> DeleteAsync(object request)
    {
        using var reply = await NotebookChangeAsync("delete", request);
        reply.EnsureSuccessStatusCode();
        return (await reply.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deleted").GetInt32();
    }

    /// <summary>The Reading Sources Lookups can be moved to, as the Notebook reads them.</summary>
    public async Task<List<JsonElement>> SourcesAsync()
    {
        using var reply = await Window.GetAsync("/app/api/notebook/sources");
        reply.EnsureSuccessStatusCode();
        return [.. (await reply.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sources").EnumerateArray()];
    }

    /// <summary>«خروجی برای Anki», as the Notebook asks for it; gives back the reply.</summary>
    public async Task<JsonElement> AnkiFileAsync()
    {
        using var reply = await Window.PostAsJsonAsync("/app/api/notebook/anki", new { });
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>«پشتیبان کامل», as the Notebook asks for it; gives back the reply.</summary>
    public async Task<JsonElement> BackupAsync()
    {
        using var reply = await Window.PostAsJsonAsync("/app/api/notebook/backup", new { });
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>The settings as the main window reads them.</summary>
    public async Task<JsonElement> WindowSettingsAsync()
    {
        using var reply = await Window.GetAsync("/app/api/settings");
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Exits the app and starts it again on the same data folder.</summary>
    public async Task RestartAsync()
    {
        await StopAsync();
        await StartAgainAsync();
    }

    /// <summary>Exits the app; its data folder stays.</summary>
    public async Task StopAsync()
    {
        Extension.Dispose();
        Window.Dispose();
        await Server.DisposeAsync();
    }

    /// <summary>Starts the app again after <see cref="StopAsync"/>, on the same data folder.</summary>
    public async Task StartAgainAsync()
    {
        Server = await TrayServer.StartAsync(_options);
        Extension = CallerFrom(ExtensionOrigin);
        Window = WindowCaller();
    }

    public HttpClient CallerFrom(string? origin)
    {
        var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{Server.Port}") };
        if (origin is not null) client.DefaultRequestHeaders.Add("Origin", origin);
        return client;
    }

    /// <summary>Sends Explain and returns the reply's events as they arrive.</summary>
    public IAsyncEnumerable<JsonElement> ExplainAsync(object request, CancellationToken cancel = default) =>
        StreamAsync("/explain", request, cancel);

    /// <summary>Sends Translate and returns the reply's events as they arrive.</summary>
    public IAsyncEnumerable<JsonElement> TranslateAsync(object request, CancellationToken cancel = default) =>
        StreamAsync("/translate", request, cancel);

    /// <summary>
    /// Sends More for a saved Lookup, from a panel on a page of this host, and returns the
    /// reply's events as they arrive.
    /// </summary>
    public IAsyncEnumerable<JsonElement> MoreAsync(string lookupId, string site = "example.com", CancellationToken cancel = default) =>
        StreamAsync("/more", new { lookupId, site }, cancel);

    /// <summary>
    /// Sends Another meaning for a saved Lookup, from a panel on a page of this host, and
    /// returns the reply's events as they arrive.
    /// </summary>
    public IAsyncEnumerable<JsonElement> AnotherMeaningAsync(string lookupId, string site = "example.com", CancellationToken cancel = default) =>
        StreamAsync("/another-meaning", new { lookupId, site }, cancel);

    private async IAsyncEnumerable<JsonElement> StreamAsync(
        string path, object request, [EnumeratorCancellation] CancellationToken cancel)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(request) };
        using var response = await Extension.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(cancel));
        while (await reader.ReadLineAsync(cancel) is { } line)
            if (line.Length > 0) yield return JsonDocument.Parse(line).RootElement;
    }

    /// <summary>The health check, as the extension sends it.</summary>
    public async Task<JsonElement> HealthAsync()
    {
        using var reply = await Extension.PostAsync("/health", null);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static string Recording(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Recordings", name));

    public static int FreePort()
    {
        using var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        return ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
    }

    public async ValueTask DisposeAsync()
    {
        Extension?.Dispose();
        Window?.Dispose();
        if (Server is not null) await Server.DisposeAsync();
        RemoveTraces();
    }

    /// <summary>Deletes the data folder and the test's own registry key.</summary>
    private void RemoveTraces()
    {
        try { Directory.Delete(DataFolder, recursive: true); } catch (IOException) { }
        // The test's own key goes, and the key that holds every test's key once it is empty.
        var ownKey = StartWithWindowsKey[..StartWithWindowsKey.LastIndexOf('\\')];
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(ownKey, throwOnMissingSubKey: false);
        try
        {
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(ownKey[..ownKey.LastIndexOf('\\')], throwOnMissingSubKey: false);
        }
        catch (InvalidOperationException)
        {
            // Another test's key is still in it.
        }
    }
}
