using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// The tray app's server, started in this process exactly as the app starts it,
/// with only the call to Claude replaced by <see cref="FakeClaude"/>.
/// </summary>
public sealed class TrayUnderTest : IAsyncDisposable
{
    /// <summary>The extension's fixed id, as set by the key in its manifest.</summary>
    public const string ExtensionOrigin = "chrome-extension://kloojoojffigcbojihlednpkajhpodkk";
    public const string TestApiKey = "not-a-real-key-for-the-fake-claude-9Zx1";

    public FakeClaude Claude { get; } = new();
    public TrayServer Server { get; private set; } = null!;
    private TrayServerOptions _options = null!;

    public string DataFolder { get; } = Directory.CreateTempSubdirectory("rtd-test-").FullName;

    /// <summary>The time the app sees. A test moves it by setting <see cref="TestClock.Now"/>.</summary>
    public TestClock Clock { get; } = new();

    /// <summary>The Notebook's file, as the app wrote it.</summary>
    public NotebookFile Notebook => new(DataFolder);

    /// <summary>A client that calls the way the extension's background script does.</summary>
    public HttpClient Extension { get; private set; } = null!;

    public static async Task<TrayUnderTest> StartAsync(
        string? apiKey = TestApiKey, IReadOnlyList<int>? ports = null, bool realClaude = false)
    {
        var tray = new TrayUnderTest();
        if (apiKey is not null) new ApiKeyStore(tray.DataFolder).Save(apiKey);
        tray._options = new TrayServerOptions
        {
            DataFolder = tray.DataFolder,
            Ports = ports ?? [FreePort()],
            ClaudeHttp = realClaude ? null : tray.Claude,
            Clock = tray.Clock,
        };
        tray.Server = await TrayServer.StartAsync(tray._options);
        tray.Extension = tray.CallerFrom(ExtensionOrigin);
        return tray;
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
        await Server.DisposeAsync();
    }

    /// <summary>Starts the app again after <see cref="StopAsync"/>, on the same data folder.</summary>
    public async Task StartAgainAsync()
    {
        Server = await TrayServer.StartAsync(_options);
        Extension = CallerFrom(ExtensionOrigin);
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

    /// <summary>Sends More for a saved Lookup and returns the reply's events as they arrive.</summary>
    public IAsyncEnumerable<JsonElement> MoreAsync(string lookupId, CancellationToken cancel = default) =>
        StreamAsync("/more", new { lookupId }, cancel);

    /// <summary>Sends Another meaning for a saved Lookup and returns the reply's events as they arrive.</summary>
    public IAsyncEnumerable<JsonElement> AnotherMeaningAsync(string lookupId, CancellationToken cancel = default) =>
        StreamAsync("/another-meaning", new { lookupId }, cancel);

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
        if (Server is not null) await Server.DisposeAsync();
        try { Directory.Delete(DataFolder, recursive: true); } catch (IOException) { }
    }
}
