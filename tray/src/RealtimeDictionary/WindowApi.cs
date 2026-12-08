using System.Globalization;
using System.Text;
using System.Text.Json;
using RealtimeDictionary.Export;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>What the main window sends to enter or replace the API key.</summary>
public sealed record KeyEntry(string? Key);

/// <summary>What the app's windows send to change settings; a setting left out stays as it is.</summary>
public sealed record SettingsChange(
    bool? StartWithWindows, bool? Paused, bool? DoubleClick, bool? DictionaryMode,
    string? ExplanationLanguage, string? Model, string? TextSize);

/// <summary>What the main window sends to turn the dictionary off on a site, by an address the reader typed, or back on.</summary>
public sealed record SiteChange(string? Site);

/// <summary>What the main window sends to turn a reading app on or off, by one of its program files.</summary>
public sealed record ReadingAppSwitch(string? ProgramFile, bool? On);

/// <summary>What the main window sends to add a program open now to the reading apps, or to remove one the reader added.</summary>
public sealed record ReadingAppChange(string? ProgramFile);

/// <summary>What the small window sends to open the main window; a null section is where it was.</summary>
public sealed record MainWindowRequest(string? Section);

/// <summary>What the Notebook sends to mark a Lookup's Expression Known («بلدم»), or to take the mark off.</summary>
public sealed record KnownChange(Guid? LookupId, bool? Known);

/// <summary>What the Notebook sends to Flag a Lookup's answer («جواب خوب نبود»), with an optional note, or to take the Flag off.</summary>
public sealed record FlagChange(Guid? LookupId, bool? Flagged, string? Note);

/// <summary>What the Notebook sends to delete: some Lookups, or a whole Reading Source.</summary>
public sealed record DeleteRequest(IReadOnlyList<Guid>? LookupIds, Guid? SourceId);

/// <summary>What the Notebook sends to rename a Reading Source.</summary>
public sealed record RenameRequest(Guid? SourceId, string? Name);

/// <summary>What the Notebook sends to move Lookups: to a Reading Source, or to a new one with this name.</summary>
public sealed record MoveRequest(IReadOnlyList<Guid>? LookupIds, Guid? SourceId, string? NewSourceName);

/// <summary>
/// The pages and operations of the app's own windows (the main window and the small window
/// by the clock), under <c>/app/</c>. Only those windows reach them (see <see cref="TrayServer"/>).
/// Every API key goes in and never comes out: the windows get only its <see cref="KeyStatus"/>.
/// The Models section's own operations are in <see cref="ModelsApi"/>.
/// </summary>
/// <param name="keys">Anthropic's key.</param>
/// <param name="onExitAsked">Called when the reader exits the app from the main window.</param>
/// <param name="onOpenMainWindow">Called when the small window asks for the main window, on a section or null.</param>
/// <param name="chooseFileToSave">Asks the reader where to save a file; null for cancelled.</param>
/// <param name="desktop">The Windows desktop, which says what programs are open; null for none.</param>
/// <param name="readsEnglish">Whether Windows can read English text, which the reading apps need.</param>
internal sealed class WindowApi(
    ApiKeyStore keys, ModelsApi models, StartWithWindows startWithWindows, ReaderSettings settings, ModelAccess access,
    Notebook notebook, TimeProvider clock, Action? onExitAsked, Action<string?>? onOpenMainWindow,
    Func<FileToSave, Task<string?>>? chooseFileToSave, ReadingSide.IDesktop? desktop, bool readsEnglish)
{
    /// <summary>How the two windows' pages begin, in Persian as they are written.</summary>
    private const string PersianPageStart = """<html lang="fa" dir="rtl">""";
    private const string EnglishPageStart = """<html lang="en" dir="ltr">""";

    /// <summary>The pages' files, by the address under /app/ they are served at.</summary>
    private static readonly IReadOnlyDictionary<string, (string Name, string ContentType)> Files =
        new Dictionary<string, (string, string)>
        {
            [""] = ("main-window.html", "text/html; charset=utf-8"),
            ["main-window.js"] = ("main-window.js", "text/javascript; charset=utf-8"),
            ["notebook.js"] = ("notebook.js", "text/javascript; charset=utf-8"),
            ["models.js"] = ("models.js", "text/javascript; charset=utf-8"),
            ["small"] = ("small-window.html", "text/html; charset=utf-8"),
            ["small-window.js"] = ("small-window.js", "text/javascript; charset=utf-8"),
            // What both windows share: their words in English, the look, and the month's figures with the cost bar.
            ["language.js"] = ("language.js", "text/javascript; charset=utf-8"),
            ["windows.css"] = ("windows.css", "text/css; charset=utf-8"),
            ["windows.js"] = ("windows.js", "text/javascript; charset=utf-8"),
            // The panel's own font file, built into the app from the extension's folder.
            ["fonts/Vazirmatn-Variable.woff2"] = ("fonts.Vazirmatn-Variable.woff2", "font/woff2"),
            // The panel of the Windows reading apps: the extension's own panel scripts, built
            // into the app from the extension's folder, and what holds them in the panel window.
            ["panel"] = ("panel.html", "text/html; charset=utf-8"),
            ["windows-panel.js"] = ("windows-panel.js", "text/javascript; charset=utf-8"),
            ["panel.js"] = ("extension.panel.js", "text/javascript; charset=utf-8"),
            ["panel-position.js"] = ("extension.panel-position.js", "text/javascript; charset=utf-8"),
            ["page-highlight.js"] = ("extension.page-highlight.js", "text/javascript; charset=utf-8"),
            ["explanation.js"] = ("extension.explanation.js", "text/javascript; charset=utf-8"),
        };

    /// <summary>How many Lookups a page of the Notebook's list holds.</summary>
    private const int NotebookPageSize = 50;

    /// <summary>The most Lookups one change can name: more than a reader can choose by hand.</summary>
    private const int MostLookupsAtOnce = 10_000;

    /// <summary>The orders of the Notebook's list, as the main window names them.</summary>
    private static readonly IReadOnlyDictionary<string, NotebookOrder> NotebookOrders = new Dictionary<string, NotebookOrder>
    {
        ["newest"] = NotebookOrder.Newest,
        ["source"] = NotebookOrder.BySource,
        ["az"] = NotebookOrder.AToZ,
    };

    /// <summary>The filters of the Notebook's list, as the main window names them; "" is none.</summary>
    private static readonly IReadOnlyDictionary<string, NotebookFilter> NotebookFilters = new Dictionary<string, NotebookFilter>
    {
        [""] = NotebookFilter.None,
        ["flagged"] = NotebookFilter.Flagged,
        ["rejected"] = NotebookFilter.Rejected,
        ["general"] = NotebookFilter.General,
        ["known"] = NotebookFilter.Known,
    };

    /// <summary>The main window's sections, as its page names them.</summary>
    private static readonly HashSet<string> Sections = ["overview", "notebook", "lookup", "models", "panel", "sites", "apps", "app", "key"];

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
            var bytes = BuiltInFile.Bytes($"RealtimeDictionary.Pages.{served.Name}");
            return Results.Bytes(served.Name.EndsWith(".html", StringComparison.Ordinal) ? InLanguage(bytes) : bytes, served.ContentType);
        });

        app.MapGet("/app/api/settings", () => Results.Json(WindowSettings(), json));

        app.MapPost("/app/api/settings", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<SettingsChange>(context) is not { } change
                || !settings.Choices.AreChoices(change.ExplanationLanguage, change.Model, change.TextSize))
                return Results.BadRequest();
            // Windows' list may be locked by a policy or another program: then the choice stays
            // as it was, and so does everything else asked for with it.
            if (change.StartWithWindows is { } on && !startWithWindows.Set(on))
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            settings.Switches.Set(change.Paused, change.DoubleClick, change.DictionaryMode);
            settings.Choices.Set(change.ExplanationLanguage, change.Model, change.TextSize);
            return Results.Json(WindowSettings(), json);
        });

        app.MapPost("/app/api/key", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<KeyEntry>(context) is not { Key: { } key } || !keys.Save(key))
                return Results.BadRequest();
            return Results.Json(WindowSettings(), json);
        });

        models.Map(app, json, WindowSettings);

        // The "Sites turned off" section: a site typed in the box is turned off, one whose ✕
        // is clicked is turned back on. 400 when the text names no site.
        app.MapPost("/app/api/sites/off", async (HttpContext context) =>
            await TrayServer.ReadAsync<SiteChange>(context) is { } change && settings.SitesOff.TurnOff(change.Site)
                ? Results.Json(WindowSettings(), json)
                : Results.BadRequest());

        app.MapPost("/app/api/sites/on", async (HttpContext context) =>
            await TrayServer.ReadAsync<SiteChange>(context) is { } change && settings.SitesOff.TurnOn(change.Site)
                ? Results.Json(WindowSettings(), json)
                : Results.BadRequest());

        // The "Reading apps" section: a reading app's switch. 400 when no reading app on the list has that program.
        app.MapPost("/app/api/reading-apps/switch", async (HttpContext context) =>
            await TrayServer.ReadAsync<ReadingAppSwitch>(context) is { On: { } on } change && settings.ReadingApps.Switch(change.ProgramFile, on)
                ? Results.Json(WindowSettings(), json)
                : Results.BadRequest());

        // "Add a program": the programs with a window open now that the reader may add, A to Z by their names.
        app.MapGet("/app/api/reading-apps/open", () => Results.Json(new
        {
            programs = ProgramsToAdd().Select(program => new { programFile = program.ProgramFile, name = program.Name }),
        }, json));

        // A program chosen there is added. 400 when it isn't open now, or may not be added.
        app.MapPost("/app/api/reading-apps/add", async (HttpContext context) =>
            await TrayServer.ReadAsync<ReadingAppChange>(context) is { ProgramFile: { } chosen }
            && ProgramsToAdd().FirstOrDefault(open => open.ProgramFile.Equals(chosen, StringComparison.OrdinalIgnoreCase)) is { ProgramFile: not null } program
            && settings.ReadingApps.Add(program)
                ? Results.Json(WindowSettings(), json)
                : Results.BadRequest());

        // A program the reader added is removed with its ✕. 400 when the reader added no such program.
        app.MapPost("/app/api/reading-apps/remove", async (HttpContext context) =>
            await TrayServer.ReadAsync<ReadingAppChange>(context) is { } change && settings.ReadingApps.Remove(change.ProgramFile)
                ? Results.Json(WindowSettings(), json)
                : Results.BadRequest());

        // "Put the panel back": the next panel on a page finds its own place again.
        app.MapPost("/app/api/panel/back", () =>
        {
            settings.PanelPlace.PutBack();
            return Results.Json(WindowSettings(), json);
        });

        app.MapGet("/app/api/overview", () => Results.Json(Overview(), json));

        // "Try again" in the box that says the app isn't on the internet: looks whether
        // Anthropic can be reached now, and answers with the Overview as it then is.
        app.MapPost("/app/api/connection/check", async (HttpContext context) =>
        {
            await access.CheckConnectionAsync(context.RequestAborted);
            return Results.Json(Overview(), json);
        });

        app.MapGet("/app/api/notebook", (string? order, string? filter, string? search, int? from) =>
        {
            if (from < 0
                || !NotebookOrders.TryGetValue(order ?? "newest", out var inOrder)
                || !NotebookFilters.TryGetValue(filter ?? "", out var only))
                return Results.BadRequest();
            var page = notebook.List(new NotebookQuery(inOrder, only, search ?? ""), from ?? 0, NotebookPageSize);
            return Results.Json(new { total = page.Total, lookups = page.Rows.Select(RowShown) }, json);
        });

        app.MapGet("/app/api/notebook/{lookupId:guid}", (Guid lookupId) =>
            notebook.InFull(lookupId) is { } lookup ? Results.Json(InFullShown(lookup), json) : Results.NotFound());

        MapNotebookChanges(app, json);
        MapTakingOut(app, json);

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

    /// <summary>
    /// What the reader does with saved Lookups: mark an Expression Known, Flag an answer,
    /// delete, rename a Reading Source and move Lookups to another. Each answers 404 when what
    /// it names isn't there (for several Lookups: when none of them is), and 400 when the
    /// request doesn't say what to do.
    /// </summary>
    private void MapNotebookChanges(WebApplication app, JsonSerializerOptions json)
    {
        app.MapGet("/app/api/notebook/sources", () => Results.Json(new
        {
            sources = notebook.Sources().Select(source => new
            {
                id = source.Source.Id,
                name = source.Source.Name,
                website = source.Source.Website,
                general = source.Source.General,
                lookups = source.Lookups,
            }),
        }, json));

        app.MapPost("/app/api/notebook/known", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<KnownChange>(context) is not { LookupId: { } id, Known: { } known })
                return Results.BadRequest();
            return notebook.SetKnown(id, known) ? Results.NoContent() : Results.NotFound();
        });

        app.MapPost("/app/api/notebook/flag", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<FlagChange>(context) is not { LookupId: { } id, Flagged: { } flagged } change
                || change.Note?.Trim().Length > Notebook.FlagNoteLength)
                return Results.BadRequest();
            return notebook.SetFlag(id, flagged, change.Note) ? Results.NoContent() : Results.NotFound();
        });

        app.MapPost("/app/api/notebook/delete", async (HttpContext context) =>
        {
            var request = await TrayServer.ReadAsync<DeleteRequest>(context);
            if (request is { LookupIds: { Count: > 0 and <= MostLookupsAtOnce } ids, SourceId: null })
                return notebook.Delete(ids) is var deleted and > 0 ? Results.Json(new { deleted }, json) : Results.NotFound();
            if (request is { LookupIds: null, SourceId: { } source })
                return notebook.DeleteSource(source) is { } deleted ? Results.Json(new { deleted }, json) : Results.NotFound();
            return Results.BadRequest();
        });

        app.MapPost("/app/api/notebook/rename-source", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<RenameRequest>(context) is not { SourceId: { } source, Name: { } name }
                || !IsSourceName(name) || source == Notebook.GeneralId)
                return Results.BadRequest();
            return notebook.RenameSource(source, name) ? Results.NoContent() : Results.NotFound();
        });

        app.MapPost("/app/api/notebook/move", async (HttpContext context) =>
        {
            var request = await TrayServer.ReadAsync<MoveRequest>(context);
            if (request is not { LookupIds: { Count: > 0 and <= MostLookupsAtOnce } ids }) return Results.BadRequest();
            if (request is { SourceId: { } source, NewSourceName: null })
                return notebook.Move(ids, source) is { } moved ? Results.Json(new { moved, sourceId = source }, json) : Results.NotFound();
            if (request is { SourceId: null, NewSourceName: { } name } && IsSourceName(name))
                return notebook.MoveToNewSource(ids, name) is { SourceId: { } made, Moved: var movedThere }
                    ? Results.Json(new { moved = movedThere, sourceId = made }, json)
                    : Results.NotFound();
            return Results.BadRequest();
        });
    }

    private static bool IsSourceName(string name) => name.Trim().Length is > 0 and <= Notebook.SourceNameLength;

    /// <summary>
    /// What the reader takes out of the Notebook: the file for Anki and the full backup. Each
    /// asks the reader where to save it, in Windows' own window, and answers whether it was
    /// saved; 500 when the file couldn't be written there.
    /// </summary>
    private void MapTakingOut(WebApplication app, JsonSerializerOptions json)
    {
        // Only the Lookups not sent before; they count as sent once the file is written.
        app.MapPost("/app/api/notebook/anki", async () =>
        {
            var nothingNew = Results.Json(new { cards = 0, cancelled = false }, json);
            if (notebook.ForAnki().Count == 0) return nothingNew;
            var text = AppText.In(settings.Choices.Now);
            var file = new FileToSave(text.SaveAnkiTitle, $"dictionary-anki-{Today()}.txt", text.AnkiFileKind);
            if (await ChooseAsync(file) is not { } path) return Results.Json(new { cards = 0, cancelled = true }, json);
            // Read again: while the reader chose where, a Lookup may have got another meaning in the browser.
            var cards = notebook.ForAnki();
            if (cards.Count == 0) return nothingNew;
            // UTF-8 without a mark at its start, which Anki would read as part of its first header line.
            if (!await SaveAsync(path, new UTF8Encoding(false).GetBytes(AnkiFile.Text(cards))))
                return Results.StatusCode(StatusCodes.Status500InternalServerError);
            notebook.MarkSentToAnki([.. cards.Select(card => card.Row.LookupId)]);
            return Results.Json(new { cards = cards.Count, cancelled = false }, json);
        });

        app.MapPost("/app/api/notebook/backup", async () =>
        {
            var text = AppText.In(settings.Choices.Now);
            var file = new FileToSave(text.SaveBackupTitle, $"dictionary-backup-{Today()}.xlsx", text.BackupFileKind);
            if (await ChooseAsync(file) is not { } path) return Results.Json(new { saved = false, cancelled = true }, json);
            using var workbook = new MemoryStream();
            BackupWorkbook.Write(notebook.Backup(), workbook, clock.LocalTimeZone);
            return await SaveAsync(path, workbook.ToArray())
                ? Results.Json(new { saved = true, cancelled = false }, json)
                : Results.StatusCode(StatusCodes.Status500InternalServerError);
        });
    }

    /// <summary>Today's date on this PC, as a file name carries it.</summary>
    private string Today() => clock.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private Task<string?> ChooseAsync(FileToSave file) => chooseFileToSave?.Invoke(file) ?? Task.FromResult<string?>(null);

    /// <summary>
    /// Writes a whole file; false when it can't be written there (no such folder, no right to,
    /// the disk full). It is written beside its place first and moved there once it is whole
    /// and on the disk, so a file it replaces is never left half overwritten.
    /// </summary>
    private static async Task<bool> SaveAsync(string path, byte[] bytes)
    {
        var whileWriting = Path.Combine(Path.GetDirectoryName(path) ?? "", $"~{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var file = new FileStream(whileWriting, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                await file.WriteAsync(bytes);
                file.Flush(flushToDisk: true);
            }
            File.Move(whileWriting, path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(whileWriting);
            }
            catch (Exception left) when (left is IOException or UnauthorizedAccessException)
            {
                // No such folder, or it can't be touched there: then nothing was left in it either.
            }
            return false;
        }
    }

    /// <summary>A row of the Notebook's list as the main window gets it. No address is in it.</summary>
    private static Dictionary<string, object?> RowShown(NotebookRow row) => new()
    {
        ["id"] = row.LookupId,
        ["expression"] = row.Expression,
        ["sentence"] = row.Sentence,
        ["bold"] = Pairs(row.Bold),
        ["short"] = row.Short,
        ["source"] = new { id = row.Source.Id, name = row.Source.Name, website = row.Source.Website, general = row.Source.General },
        ["createdAt"] = row.CreatedAt,
        ["seen"] = row.Seen,
        // The Expression as the Known mark knows it: the rows with the same one leave or come back together.
        ["form"] = Notebook.FormKey(row.Expression),
        ["known"] = row.Known,
        ["flagged"] = row.Flagged,
        ["flagNote"] = row.FlagNote,
        ["readingApp"] = row.ReadingApp,
        ["group"] = row.Group,
    };

    /// <summary>
    /// A Lookup in full as its row opens: the row, and the answer the panel showed as its
    /// labelled lines (the kind also in the Explanation Language), with any More.
    /// </summary>
    private static Dictionary<string, object?> InFullShown(LookupInFull lookup)
    {
        var shown = RowShown(lookup.Row);
        shown["language"] = lookup.ExplanationLanguage;
        shown["answer"] = LinesShown(lookup.Answer);
        shown["kind"] = KindLabels.In(lookup.ExplanationLanguage, lookup.Answer.Line("KIND"));
        if (lookup.More is { } more)
        {
            // The Example comes without the model's [[ ]] marks, and says where the marked words are.
            var (example, marks) = MarkedText.Read(more.Line("EXAMPLE"));
            var lines = LinesShown(more);
            if (lines.ContainsKey("EXAMPLE")) lines["EXAMPLE"] = example;
            shown["more"] = new { lines, exampleMarks = Pairs(marks) };
        }
        else
        {
            shown["more"] = null;
        }
        return shown;
    }

    private static Dictionary<string, string> LinesShown(LabelledAnswer answer) =>
        answer.Lines.DistinctBy(line => line.Label).ToDictionary(line => line.Label, line => line.Text);

    private static IEnumerable<int[]> Pairs(IEnumerable<(int Start, int Length)> spans) =>
        spans.Select(span => new[] { span.Start, span.Length });

    /// <summary>The programs with a window open now that the reader may add to the reading apps, A to Z by their names.</summary>
    private IEnumerable<ReadingSide.OpenProgram> ProgramsToAdd() =>
        (desktop?.ProgramsWithWindows() ?? [])
            .Where(program => settings.ReadingApps.MayAdd(program.ProgramFile))
            .OrderBy(program => program.Name, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>The settings as the windows show them: the reader's settings, and the app's own.</summary>
    private object WindowSettings()
    {
        var (now, chosen) = (settings.Switches.Now, settings.Choices.Now);
        return new
        {
            key = keys.Status(),
            startWithWindows = new { on = startWithWindows.On, available = startWithWindows.Available },
            paused = now.Paused,
            doubleClick = now.DoubleClick,
            dictionaryMode = now.DictionaryMode,
            explanationLanguage = chosen.ExplanationLanguage,
            model = chosen.Model,
            models = settings.Choices.Models.Select(model => new { id = model.ChoiceId, name = model.Name, company = model.Company }),
            companies = models.Shown(),
            companyKinds = ModelsApi.Kinds(),
            textSize = chosen.TextSize,
            sitesOff = settings.SitesOff.Now,
            panelMoved = settings.PanelPlace.IsMoved,
            readingApps = settings.ReadingApps.Now.Select(app => new
            {
                name = app.Name,
                programs = app.Programs,
                group = app.Group switch
                {
                    ReadingSide.ReadingAppGroup.Tried => "tried",
                    ReadingSide.ReadingAppGroup.NotTried => "not-tried",
                    ReadingSide.ReadingAppGroup.Added => "added",
                    _ => throw new System.Diagnostics.UnreachableException(),
                },
                on = app.On,
            }),
            readsEnglish,
        };
    }

    /// <summary>
    /// A window's page in the language the reader chose. The pages are written in Persian;
    /// in English, the page starts left to right and its script puts its words in English
    /// before it is first drawn (Pages/language.js).
    /// </summary>
    private byte[] InLanguage(byte[] page)
    {
        if (!settings.Choices.Now.InEnglish) return page;
        var text = Encoding.UTF8.GetString(page);
        return Encoding.UTF8.GetBytes(text.Replace(PersianPageStart, EnglishPageStart, StringComparison.Ordinal));
    }

    /// <summary>
    /// This month's figures (a calendar month in UTC, named "yyyy-MM"), what stops new
    /// Lookups now, by the name the panel also gets for it, or "none", and whether the cost
    /// passed the reminder. While one of Claude's models is chosen, an Anthropic key that is
    /// missing or refused comes first: it is a problem to solve. (Another company's refused key
    /// is shown by that company, in the Models section.) Then a stop, which lifts by itself with
    /// the new month; then Pause, the reader's own choice; and last no internet, which nothing
    /// tries while the app is paused. The tray icon's tooltip (<c>TrayApp.ShowState</c>) keeps
    /// the same order, without the key problems.
    /// </summary>
    private object Overview()
    {
        var today = clock.GetUtcNow().UtcDateTime;
        var figures = notebook.FiguresOfMonth(new DateOnly(today.Year, today.Month, 1));
        var key = settings.Choices.Model.IsClaudes ? keys.Status() : new KeyStatus(Entered: true, EndsWith: null, Rejected: false);
        var now = access.Now;
        return new
        {
            month = today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            lookups = figures.Lookups,
            rejected = figures.Rejected,
            flagged = figures.Flagged,
            costNanoUsd = figures.CostNanoUsd,
            badAnswersOneIn = figures.BadAnswersOneIn,
            averageFirstViewMs = figures.AverageFirstViewMs,
            notice = !key.Entered ? ExplainEvent.KeyMissing
                : key.Rejected ? ExplainEvent.KeyRejected
                : now.Stop is { } stop ? stop
                : settings.Switches.Paused ? ExplainEvent.Paused
                : now.Offline ? ExplainEvent.Offline
                : "none",
            costReminder = now.CostReminder,
        };
    }
}
