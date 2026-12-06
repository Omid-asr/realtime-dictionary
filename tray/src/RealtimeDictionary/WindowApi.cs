using System.Globalization;
using System.Text.Json;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What the main window sends to enter or replace the API key.</summary>
public sealed record KeyEntry(string? Key);

/// <summary>What the main window sends to change settings; a setting left out stays as it is.</summary>
public sealed record SettingsChange(bool? StartWithWindows);

/// <summary>What the small window sends to open the main window; a null section is where it was.</summary>
public sealed record MainWindowRequest(string? Section);

/// <summary>
/// The pages and operations of the app's own windows (the main window and the small window
/// by the clock), under <c>/app/</c>. Only those windows reach them (see <see cref="TrayServer"/>).
/// The API key goes in and never comes out: the windows get only its <see cref="KeyStatus"/>.
/// </summary>
/// <param name="onExitAsked">Called when the reader exits the app from the main window.</param>
/// <param name="onOpenMainWindow">Called when the small window asks for the main window, on a section or null.</param>
internal sealed class WindowApi(
    ApiKeyStore keys, StartWithWindows startWithWindows, Notebook notebook, TimeProvider clock,
    Action? onExitAsked, Action<string?>? onOpenMainWindow)
{
    /// <summary>The pages' files, by the address under /app/ they are served at.</summary>
    private static readonly IReadOnlyDictionary<string, (string Name, string ContentType)> Files =
        new Dictionary<string, (string, string)>
        {
            [""] = ("main-window.html", "text/html; charset=utf-8"),
            ["main-window.js"] = ("main-window.js", "text/javascript; charset=utf-8"),
            ["small"] = ("small-window.html", "text/html; charset=utf-8"),
            ["small-window.js"] = ("small-window.js", "text/javascript; charset=utf-8"),
            // What both windows share: the look, and the month's figures with the cost bar.
            ["windows.css"] = ("windows.css", "text/css; charset=utf-8"),
            ["windows.js"] = ("windows.js", "text/javascript; charset=utf-8"),
            // The panel's own font file, built into the app from the extension's folder.
            ["fonts/Vazirmatn-Variable.woff2"] = ("fonts.Vazirmatn-Variable.woff2", "font/woff2"),
        };

    /// <summary>The main window's sections, as its page names them.</summary>
    private static readonly HashSet<string> Sections = ["overview", "notebook", "lookup", "panel", "sites", "app", "key"];

    /// <summary>
    /// The pages run only their own files and talk only to this app; nothing from the web is
    /// loaded, and no other page may show them in a frame.
    /// </summary>
    private const string PagePolicy =
        "default-src 'none'; script-src 'self'; style-src 'self'; font-src 'self'; connect-src 'self'; img-src 'self' data:; " +
        "frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    public void Map(WebApplication app, JsonSerializerOptions json)
    {
        app.MapGet("/app/{**file}", (string? file, HttpContext context) =>
        {
            if (!Files.TryGetValue(file ?? "", out var served)) return Results.NotFound();
            context.Response.Headers.ContentSecurityPolicy = PagePolicy;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.Bytes(BuiltInFile.Bytes($"RealtimeDictionary.Pages.{served.Name}"), served.ContentType);
        });

        app.MapGet("/app/api/settings", () => Results.Json(Settings(), json));

        app.MapPost("/app/api/settings", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<SettingsChange>(context) is not { } change) return Results.BadRequest();
            // Windows' list may be locked by a policy or another program: then the choice stays as it was.
            if (change.StartWithWindows is { } on && !startWithWindows.Set(on))
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            return Results.Json(Settings(), json);
        });

        app.MapPost("/app/api/key", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<KeyEntry>(context) is not { Key: { } key } || !keys.Save(key))
                return Results.BadRequest();
            return Results.Json(Settings(), json);
        });

        app.MapGet("/app/api/overview", () => Results.Json(Overview(), json));

        app.MapPost("/app/api/open-main-window", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<MainWindowRequest>(context) is not { } request
                || (request.Section is { } section && !Sections.Contains(section)))
                return Results.BadRequest();
            onOpenMainWindow?.Invoke(request.Section);
            return Results.NoContent();
        });

        app.MapPost("/app/api/exit", () =>
        {
            onExitAsked?.Invoke();
            return Results.NoContent();
        });
    }

    private object Settings() => new
    {
        key = keys.Status(),
        startWithWindows = new { on = startWithWindows.On, available = startWithWindows.Available },
    };

    /// <summary>
    /// This month's figures (a calendar month in UTC, named "yyyy-MM"), and what stops new
    /// Lookups now, by the name the panel also gets for it, or "none".
    /// </summary>
    private object Overview()
    {
        var today = clock.GetUtcNow().UtcDateTime;
        var figures = notebook.FiguresOfMonth(new DateOnly(today.Year, today.Month, 1));
        var key = keys.Status();
        return new
        {
            month = today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            lookups = figures.Lookups,
            rejected = figures.Rejected,
            flagged = figures.Flagged,
            costNanoUsd = figures.CostNanoUsd,
            badAnswersOneIn = figures.BadAnswersOneIn,
            averageFirstViewMs = figures.AverageFirstViewMs,
            notice = !key.Entered ? ExplainEvent.KeyMissing : key.Rejected ? ExplainEvent.KeyRejected : "none",
        };
    }
}
