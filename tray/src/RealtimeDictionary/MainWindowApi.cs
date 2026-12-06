using System.Text.Json;

namespace RealtimeDictionary;

/// <summary>What the main window sends to enter or replace the API key.</summary>
public sealed record KeyEntry(string? Key);

/// <summary>What the main window sends to change settings; a setting left out stays as it is.</summary>
public sealed record SettingsChange(bool? StartWithWindows);

/// <summary>
/// The main window's page and operations, under <c>/app/</c>. Only the app's own window
/// reaches them (see <see cref="TrayServer"/>). The API key goes in and never comes out:
/// the window gets only its <see cref="KeyStatus"/>.
/// </summary>
/// <param name="onExitAsked">Called when the reader exits the app from the window.</param>
internal sealed class MainWindowApi(ApiKeyStore keys, StartWithWindows startWithWindows, Action? onExitAsked)
{
    /// <summary>The page's files, by the address under /app/ they are served at.</summary>
    private static readonly IReadOnlyDictionary<string, (string Name, string ContentType)> Files =
        new Dictionary<string, (string, string)>
        {
            [""] = ("main-window.html", "text/html; charset=utf-8"),
            ["main-window.css"] = ("main-window.css", "text/css; charset=utf-8"),
            ["main-window.js"] = ("main-window.js", "text/javascript; charset=utf-8"),
            // The panel's own font file, built into the app from the extension's folder.
            ["fonts/Vazirmatn-Variable.woff2"] = ("fonts.Vazirmatn-Variable.woff2", "font/woff2"),
        };

    /// <summary>
    /// The page runs only its own files and talks only to this app; nothing from the web is
    /// loaded, and no other page may show it in a frame.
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
}
