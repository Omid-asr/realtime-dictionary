using System.Net;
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

    /// <summary>What time it is. The tests put a clock here that they set themselves.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;
}

/// <summary>
/// The tray app's local API: what the browser extension talks to. It listens on this
/// PC only, and answers only the extension.
/// </summary>
public sealed class TrayServer : IAsyncDisposable
{
    public const string AppName = "RealtimeDictionary";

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

    private readonly WebApplication _app;
    private readonly HttpClient _claudeHttp;
    private readonly Notebook _notebook;
    private readonly LookupRunner _lookups;

    private TrayServer(WebApplication app, HttpClient claudeHttp, Notebook notebook, LookupRunner lookups, int port)
    {
        _app = app;
        _claudeHttp = claudeHttp;
        _notebook = notebook;
        _lookups = lookups;
        Port = port;
    }

    public int Port { get; }

    /// <summary>Starts listening on the first free port. Throws when every port is taken.</summary>
    public static async Task<TrayServer> StartAsync(TrayServerOptions options)
    {
        var claudeHttp = options.ClaudeHttp is null ? new HttpClient() : new HttpClient(options.ClaudeHttp, disposeHandler: false);
        Notebook? notebook = null;
        LookupRunner? lookups = null;
        try
        {
            notebook = Notebook.Open(options.DataFolder, options.Clock);
            lookups = new LookupRunner(new Engine(new ApiKeyStore(options.DataFolder), claudeHttp, options.Clock), notebook);
            foreach (var port in options.Ports)
            {
                var app = Build(port, notebook, lookups);
                try
                {
                    await app.StartAsync();
                    return new TrayServer(app, claudeHttp, notebook, lookups, port);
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
            notebook?.Dispose();
            claudeHttp.Dispose();
            throw;
        }
    }

    private static WebApplication Build(int port, Notebook notebook, LookupRunner lookups)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port));
        var app = builder.Build();

        var host = $"127.0.0.1:{port}";

        // Who may call: only the extension's background script, and only by this address.
        // The Host check stops a web name that was pointed at 127.0.0.1; the Origin check
        // stops web pages. No "allow other sites" header is ever sent.
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if (request.Host.Value != host || !AllowedOrigins.Contains(request.Headers.Origin.ToString()))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            await next(context);
        });

        // A POST, because the browser sends no Origin with a background script's GET.
        app.MapPost("/health", () => Results.Json(new { app = AppName }, Json));

        app.MapPost("/explain", async (HttpContext context) =>
        {
            if (await ReadAsync<ExplainRequest>(context) is not { IsValid: true } request)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await StreamAsync(context, lookups.ExplainAsync(request, context.RequestAborted));
        });

        app.MapPost("/more", context => AnswerForSavedLookupAsync(context, lookups.MoreAsync));
        app.MapPost("/another-meaning", context => AnswerForSavedLookupAsync(context, lookups.AnotherMeaningAsync));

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
    /// Answers a request about one saved Lookup: 400 when it names no Lookup, 404 when no
    /// such Lookup is saved, and otherwise the reply as it is written.
    /// </summary>
    private static async Task AnswerForSavedLookupAsync(
        HttpContext context, Func<Guid, CancellationToken, IAsyncEnumerable<ExplainEvent>?> answer)
    {
        if (await ReadAsync<SavedLookupRequest>(context) is not { LookupId: { } lookupId })
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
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
            // The panel was closed before the answer finished. The work itself goes on and is saved.
        }
    }

    /// <summary>The request's JSON body, or null when it isn't JSON that fits.</summary>
    private static async Task<T?> ReadAsync<T>(HttpContext context) where T : class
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
        await _app.DisposeAsync();
        await _lookups.DisposeAsync();
        _notebook.Dispose();
        _claudeHttp.Dispose();
    }
}
