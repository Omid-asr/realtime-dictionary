using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

public sealed record TrayServerOptions
{
    /// <summary>The folder that holds the app's data for this Windows user.</summary>
    public required string DataFolder { get; init; }

    /// <summary>The ports to try, in order. The server listens on the first free one.</summary>
    public IReadOnlyList<int> Ports { get; init; } = TrayServer.DefaultPorts;

    /// <summary>
    /// How Claude is reached. Left empty, the app calls Anthropic's servers; the tests
    /// put a stand-in here, and nothing else in the app is replaced.
    /// </summary>
    public HttpMessageHandler? ClaudeHttp { get; init; }

    /// <summary>
    /// How the other companies whose models the reader adds are reached. Left empty, the app
    /// calls their servers; the tests put a stand-in here.
    /// </summary>
    public HttpMessageHandler? OtherCompaniesHttp { get; init; }

    /// <summary>What time it is. The tests put a clock here that they set themselves.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>
    /// The registry key, under the current Windows user, that lists the programs Windows
    /// starts at sign-in. The tests put a key of their own here.
    /// </summary>
    public string StartWithWindowsKey { get; init; } = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// What Windows runs at sign-in to start the app with no window. Null when this copy of
    /// the app can't start on its own (a build that runs only under the .NET tools): then
    /// nothing is added to Windows' list.
    /// </summary>
    public string? StartCommand { get; init; }

    /// <summary>Called when the reader exits the app from the main window.</summary>
    public Action? OnExitAsked { get; init; }

    /// <summary>
    /// Called when the small window asks for the main window, on the section it names
    /// (null for the section the main window was last on).
    /// </summary>
    public Action<string?>? OnOpenMainWindow { get; init; }

    /// <summary>
    /// Asks the reader where to save a file the Notebook makes (Windows' own "Save as" window),
    /// and gives back the path chosen, or null when the reader cancelled. The tests answer it
    /// themselves.
    /// </summary>
    public Func<FileToSave, Task<string?>>? ChooseFileToSave { get; init; }

    /// <summary>
    /// The Windows desktop the reading side hooks into, reads windows from and shows its panel
    /// on. Null for no reading side: Lookups come only from the extension. The app puts
    /// Windows' own here; the tests put a fake desktop.
    /// </summary>
    public ReadingSide.IDesktop? Desktop { get; init; }

    /// <summary>
    /// Windows' text recognition in English, which the reading apps need; null when Windows has
    /// none installed. The tests may put a PC without it.
    /// </summary>
    public Func<ReadingSide.TextRecognition?> EnglishTextRecognition { get; init; } = ReadingSide.TextRecognition.InEnglish;
}

/// <summary>A file the app is about to save, as the reader is asked where.</summary>
/// <param name="Title">What the window asking says it is for.</param>
/// <param name="SuggestedName">The file name offered.</param>
/// <param name="Filter">The kind of file, as Windows' window lists it: "description|*.ext".</param>
public sealed record FileToSave(string Title, string SuggestedName, string Filter);

/// <summary>
/// The tray app's local API: what the browser extension and the app's own windows talk to.
/// It listens on this PC only, and answers only the extension and those windows.
/// </summary>
public sealed class TrayServer : IAsyncDisposable
{
    public const string AppName = "RealtimeDictionary";

    /// <summary>The header in which the app's own windows send <see cref="WindowSecret"/>.</summary>
    public const string WindowSecretHeader = "X-Window-Secret";

    /// <summary>
    /// The secret the app's own windows send with every request, made fresh at each start.
    /// It lets them in; nothing else knows it.
    /// </summary>
    public string WindowSecret { get; }

    /// <summary>
    /// A short list of unusual ports. The extension carries the same list and finds the
    /// app with a health check, so a port taken by another program is no problem.
    /// </summary>
    public static readonly IReadOnlyList<int> DefaultPorts = [47613, 47631, 47659, 48213, 48227];

    /// <summary>
    /// The extension's id, fixed by the key in its manifest. Chrome and Edge both send it
    /// as the origin of the background script's requests.
    /// </summary>
    public static readonly IReadOnlyList<string> AllowedOrigins = ["chrome-extension://kloojoojffigcbojihlednpkajhpodkk"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // Persian goes out as it is, not as escape codes. The extension reads it as JSON, never as HTML.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private const string MainWindowPlacementSetting = "main-window-placement";

    private readonly WebApplication _app;
    private readonly HttpClient _claudeHttp;
    private readonly HttpClient _othersHttp;
    private readonly Notebook _notebook;
    private readonly LookupRunner _lookups;

    private TrayServer(WebApplication app, HttpClient claudeHttp, HttpClient othersHttp, Notebook notebook, LookupRunner lookups,
        ReaderSettings settings, ModelAccess access, int port, string windowSecret, ReadingSide.ReadingAppLookups? readingApps)
    {
        _app = app;
        _claudeHttp = claudeHttp;
        _othersHttp = othersHttp;
        _notebook = notebook;
        _lookups = lookups;
        Settings = settings;
        Access = access;
        Port = port;
        WindowSecret = windowSecret;
        ReadingApps = readingApps;
    }

    public int Port { get; }

    /// <summary>
    /// Lookups in the Windows reading apps; null without a desktop to hook into, or when
    /// Windows has no English text recognition.
    /// </summary>
    public ReadingSide.ReadingAppLookups? ReadingApps { get; }

    /// <summary>
    /// The reader's settings for reading: what the tray menu and the windows show and change, and
    /// what the pages follow.
    /// </summary>
    public ReaderSettings Settings { get; }

    /// <summary>What keeps new calls from the model (the month's cost, Anthropic's spend limit, no internet), and the cost reminder.</summary>
    public ModelAccess Access { get; }

    /// <summary>Where the main window was and how big, as the window wrote it; null before it was ever closed.</summary>
    public string? MainWindowPlacement => _notebook.Setting(MainWindowPlacementSetting);

    public void SaveMainWindowPlacement(string placement) => _notebook.SaveSetting(MainWindowPlacementSetting, placement);

    /// <summary>Starts listening on the first free port. Throws when every port is taken.</summary>
    public static async Task<TrayServer> StartAsync(TrayServerOptions options)
    {
        var claudeHttp = options.ClaudeHttp is null ? new HttpClient() : new HttpClient(options.ClaudeHttp, disposeHandler: false);
        var othersHttp = options.OtherCompaniesHttp is null ? new HttpClient() : new HttpClient(options.OtherCompaniesHttp, disposeHandler: false);
        Notebook? notebook = null;
        ModelAccess? access = null;
        LookupRunner? lookups = null;
        try
        {
            notebook = Notebook.Open(options.DataFolder, options.Clock);
            var keys = new ApiKeyStore(options.DataFolder);
            var others = new OtherModels(notebook, options.DataFolder);
            var settings = ReaderSettings.Read(notebook, others);
            access = new ModelAccess(notebook, claudeHttp, settings.Choices, options.Clock);
            var engine = new Engine(keys, others, claudeHttp, othersHttp, options.Clock);
            lookups = new LookupRunner(engine, notebook, settings.Choices, access);
            var startWithWindows = new StartWithWindows(notebook, options.StartWithWindowsKey, options.StartCommand);
            startWithWindows.Apply();
            var models = new ModelsApi(others, engine, othersHttp, settings.Choices, access, notebook);
            var englishText = EnglishTextRecognition(options);
            var windowApi = new WindowApi(keys, models, startWithWindows, settings, access, notebook, options.Clock,
                options.OnExitAsked, options.OnOpenMainWindow, options.ChooseFileToSave, options.Desktop, englishText is not null);
            var windowSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            foreach (var port in options.Ports)
            {
                var app = Build(port, notebook, lookups, settings, windowApi, windowSecret);
                try
                {
                    await app.StartAsync();
                    return new TrayServer(app, claudeHttp, othersHttp, notebook, lookups, settings, access, port, windowSecret,
                        StartReadingSide(options, englishText, notebook, lookups, settings));
                }
                catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException)
                {
                    // Taken by another program, or set aside by Windows: the next one may be free.
                    await app.DisposeAsync();
                }
            }
            throw new IOException($"None of the ports {string.Join(", ", options.Ports)} is free.");
        }
        catch
        {
            // The app didn't start: nothing it opened stays open.
            if (lookups is not null) await lookups.DisposeAsync();
            if (access is not null) await access.DisposeAsync();
            notebook?.Dispose();
            claudeHttp.Dispose();
            othersHttp.Dispose();
            throw;
        }
    }

    /// <summary>Windows' text recognition in English; null when it has none, or refuses it.</summary>
    private static ReadingSide.TextRecognition? EnglishTextRecognition(TrayServerOptions options)
    {
        try
        {
            return options.EnglishTextRecognition();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Starts Lookups in the Windows reading apps, when there is a desktop to hook into and
    /// Windows can read English text: without it, the mouse and the keyboard are left alone
    /// altogether. Its log of times, for the hands-on test, is kept only when RTD_READING_LOG is 1.
    /// </summary>
    private static ReadingSide.ReadingAppLookups? StartReadingSide(
        TrayServerOptions options, ReadingSide.TextRecognition? englishText, Notebook notebook, LookupRunner lookups,
        ReaderSettings settings)
    {
        if (options.Desktop is not { } desktop || englishText is not { } text) return null;
        try
        {
            var log = Environment.GetEnvironmentVariable("RTD_READING_LOG") == "1"
                ? Path.Combine(options.DataFolder, "reading-side.log")
                : null;
            return new ReadingSide.ReadingAppLookups(
                desktop, new ReadingSide.ReadingAppProcesses(desktop, settings.ReadingApps, options.Clock), text, ReadingSide.Spelling.InEnglish(),
                lookups, settings, notebook, options.Clock, log);
        }
        catch (Exception)
        {
            // Windows refused the hooks: the reading apps go without, the web pages don't.
            return null;
        }
    }

    private static WebApplication Build(
        int port, Notebook notebook, LookupRunner lookups, ReaderSettings settings, WindowApi windowApi, string windowSecret)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port));
        var app = builder.Build();

        var host = $"127.0.0.1:{port}";
        var ownOrigin = $"http://{host}";

        // Who may call, and only by this address: the extension's background script, and the
        // app's own windows. The Host check stops a web name that was pointed at 127.0.0.1;
        // the Origin check stops web pages. The windows' pages have this app's own origin (or
        // none, when the window opens its page) and send the secret of this start, which no
        // web page can know; only they reach /app/. No "allow other sites" header is ever sent.
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            var origin = request.Headers.Origin.ToString();
            var fromWindow = (origin.Length == 0 || origin == ownOrigin)
                && IsSecret(request.Headers[WindowSecretHeader].ToString(), windowSecret);
            var allowed = request.Host.Value == host
                && (request.Path.StartsWithSegments("/app") ? fromWindow : fromWindow || AllowedOrigins.Contains(origin));
            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            await next(context);
        });

        windowApi.Map(app, Json);

        // A POST, because the browser sends no Origin with a background script's GET.
        app.MapPost("/health", () => Results.Json(new { app = AppName }, Json));

        // The extension's copy of the settings: Pause and the two extra ways in, which change
        // how a Lookup starts, the panel's language and text size, the sites turned off, and
        // where the reader left the panel. It asks again whenever its tab gains focus, so a
        // change made in the app reaches the page then.
        app.MapPost("/settings", () => Results.Json(settings.ForPages, Json));

        // A change made on the page: Ctrl twice turns Dictionary Mode on or off, "Turn off on
        // this site" turns the page's website off, and a drag leaves the panel somewhere.
        app.MapPost("/settings/change", async (HttpContext context) =>
        {
            if (await ReadAsync<PageSettingsChange>(context) is not { } change
                || (change.DictionaryMode is null && change.TurnOffSites is not { Count: > 0 } && change.PanelPosition is null))
                return Results.BadRequest();
            if (change.DictionaryMode is { } on) settings.Switches.Set(dictionaryMode: on);
            // What a page sends of its own site or of where its panel was left is always good;
            // anything else is let go, so that a change waiting in the extension is never stuck.
            foreach (var site in change.TurnOffSites ?? []) settings.SitesOff.TurnOff(site);
            settings.PanelPlace.Keep(change.PanelPosition);
            return Results.Json(settings.ForPages, Json);
        });

        app.MapPost("/explain", async (HttpContext context) =>
        {
            if (await ReadAsync<ExplainRequest>(context) is not { IsValid: true } request)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            // A page whose copy of the settings is older than the reader's Pause, or than the site's turning off.
            await StreamAsync(context, settings.WhyNothingStarts(request.PageUrl) is { } why
                ? ExplainEvent.NoticeReply(why)
                : lookups.ExplainAsync(request, context.RequestAborted));
        });

        app.MapPost("/translate", async (HttpContext context) =>
        {
            if (await ReadAsync<TranslateRequest>(context) is not { IsValid: true } request)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await StreamAsync(context, settings.WhyNothingStarts(request.PageUrl) is { } why
                ? ExplainEvent.NoticeReply(why)
                : lookups.TranslateAsync(request, context.RequestAborted));
        });

        app.MapPost("/more", context => AnswerForSavedLookupAsync(context, settings, lookups.MoreAsync));
        app.MapPost("/another-meaning", context => AnswerForSavedLookupAsync(context, settings, lookups.AnotherMeaningAsync));

        app.MapPost("/timing", async (HttpContext context) =>
        {
            if (await ReadAsync<TimingReport>(context) is not { IsValid: true } report) return Results.BadRequest();
            return notebook.RecordTiming(report.LookupId!.Value, report.FirstWordsMs!.Value, report.FirstViewMs!.Value)
                ? Results.NoContent()
                : Results.NotFound();
        });

        return app;
    }

    /// <summary>
    /// Answers a request about one saved Lookup: 400 when it names no Lookup, one notice
    /// while the app is paused or the page's site is off, 404 when no such Lookup is saved,
    /// and otherwise the reply as it is written.
    /// </summary>
    private static async Task AnswerForSavedLookupAsync(
        HttpContext context, ReaderSettings settings, Func<Guid, CancellationToken, IAsyncEnumerable<ExplainEvent>?> answer)
    {
        if (await ReadAsync<SavedLookupRequest>(context) is not { LookupId: { } lookupId } request)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        if (settings.WhyNothingStarts(request.Site) is { } why)
        {
            await StreamAsync(context, ExplainEvent.NoticeReply(why));
            return;
        }
        if (answer(lookupId, context.RequestAborted) is not { } reply)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        await StreamAsync(context, reply);
    }

    /// <summary>Sends a reply as it is written: one event per line, the moment it exists.</summary>
    private static async Task StreamAsync(HttpContext context, IAsyncEnumerable<ExplainEvent> reply)
    {
        context.Response.ContentType = "application/x-ndjson; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        try
        {
            await foreach (var e in reply)
            {
                await context.Response.WriteAsync(JsonSerializer.Serialize(e, Json) + "\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The panel was closed before the answer finished. The work itself goes on: a Lookup is saved, and any call is written down.
        }
    }

    /// <summary>Whether a request's secret is this start's, compared in a time that doesn't tell how much of it was right.</summary>
    private static bool IsSecret(string sent, string windowSecret) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(sent), Encoding.ASCII.GetBytes(windowSecret));

    /// <summary>The request's JSON body, or null when it isn't JSON that fits.</summary>
    internal static async Task<T?> ReadAsync<T>(HttpContext context) where T : class
    {
        try
        {
            return context.Request.HasJsonContentType()
                ? await context.Request.ReadFromJsonAsync<T>(Json, context.RequestAborted)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        // The hooks go first: from then on, the mouse and the keyboard go straight to the programs.
        if (ReadingApps is not null) await ReadingApps.DisposeAsync();
        await _app.DisposeAsync();
        await _lookups.DisposeAsync();
        await Access.DisposeAsync();
        _notebook.Dispose();
        _claudeHttp.Dispose();
        _othersHttp.Dispose();
    }
}
