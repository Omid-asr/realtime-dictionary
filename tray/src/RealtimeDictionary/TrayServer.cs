using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using RealtimeDictionary.MeaningEngine;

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

    private TrayServer(WebApplication app, HttpClient claudeHttp, int port)
    {
        _app = app;
        _claudeHttp = claudeHttp;
        Port = port;
    }

    public int Port { get; }

    /// <summary>Starts listening on the first free port. Throws when every port is taken.</summary>
    public static async Task<TrayServer> StartAsync(TrayServerOptions options)
    {
        foreach (var port in options.Ports)
        {
            var claudeHttp = options.ClaudeHttp is null ? new HttpClient() : new HttpClient(options.ClaudeHttp, disposeHandler: false);
            var app = Build(options, port, claudeHttp);
            try
            {
                await app.StartAsync();
                return new TrayServer(app, claudeHttp, port);
            }
            catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException)
            {
                // Taken by another program, or set aside by Windows: the next one may be free.
                await app.DisposeAsync();
                claudeHttp.Dispose();
            }
        }
        throw new IOException($"None of the ports {string.Join(", ", options.Ports)} is free.");
    }

    private static WebApplication Build(TrayServerOptions options, int port, HttpClient claudeHttp)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port));
        var app = builder.Build();

        var engine = new Engine(new ApiKeyStore(options.DataFolder), claudeHttp);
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
            ExplainRequest? request;
            try
            {
                request = context.Request.HasJsonContentType()
                    ? await context.Request.ReadFromJsonAsync<ExplainRequest>(Json, context.RequestAborted)
                    : null;
            }
            catch (JsonException)
            {
                request = null;
            }
            if (request is not { IsValid: true })
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            // One event per line, sent the moment it exists.
            context.Response.ContentType = "application/x-ndjson; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            try
            {
                await foreach (var e in engine.ExplainAsync(request, context.RequestAborted))
                {
                    await context.Response.WriteAsync(JsonSerializer.Serialize(e, Json) + "\n", context.RequestAborted);
                    await context.Response.Body.FlushAsync(context.RequestAborted);
                }
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The panel was closed before the answer finished.
            }
        });

        return app;
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _claudeHttp.Dispose();
    }
}
