using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// What the main window sends to connect a company by its key: a new one by its kind (and, for
/// Other, its name and address), or one connected before, by its id, to give it a new key.
/// </summary>
public sealed record CompanyConnection(string? Kind, string? CompanyId, string? Name, string? Address, string? Key);

/// <summary>
/// What the main window sends to try a model before adding it: the company, the model, its name
/// as the company's list gives it, and the two prices the reader typed when the app knows none
/// (US dollars per million tokens).
/// </summary>
public sealed record ModelTrial(string? CompanyId, string? ModelId, string? Name, decimal? InputPrice, decimal? OutputPrice);

/// <summary>What the main window sends to remove an added model, by its choice; or a company, by its id.</summary>
public sealed record ModelRemoval(string? Model, string? CompanyId);

/// <summary>
/// The Models section's operations, under <c>/app/api/models/</c>: connecting another company
/// with its key, listing its models, trying one before it is added, and removing a model or a
/// company. Keys go in and never come out. What the reader is told when something fails is a
/// word of <see cref="OtherCompanyProblem"/> (or <see cref="ExplainEvent.MonthLimit"/>, or
/// "no-price"), in a reply that is otherwise a success: the window says it in plain words.
/// </summary>
internal sealed class ModelsApi(
    OtherModels others, Engine engine, HttpClient othersHttp, AppChoices choices, ModelAccess access, Notebook notebook)
{
    /// <summary>The model can't be tried: the app knows no price for it, and the reader typed none.</summary>
    public const string NoPrice = "no-price";

    /// <summary>
    /// A new company of kind Other can't take a name another company has (Anthropic's, a
    /// built-in company's, or one connected before): the ledger tells their calls apart by it.
    /// </summary>
    public const string NameTaken = "name-taken";

    /// <summary>The longest name the reader can give a company or that a model can have.</summary>
    private const int NameLength = 100;

    /// <summary>The dearest price per million tokens the reader can type: more than any model costs.</summary>
    private const decimal MostPrice = 1000m;

    /// <param name="windowSettings">The settings as the windows show them, with every company and model.</param>
    public void Map(WebApplication app, JsonSerializerOptions json, Func<object> windowSettings)
    {
        app.MapPost("/app/api/models/connect", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<CompanyConnection>(context) is not { Key: { } typed } asked || typed.Trim().Length == 0)
                return Results.BadRequest();
            if (CompanyFor(asked) is not { } company) return Results.BadRequest();
            if (company.Kind == CompanyKind.Other.Id && others.Company(company.Id) is null && IsTaken(company.Name))
                return Results.Json(new { problem = NameTaken }, json);

            var key = typed.Trim();
            var list = await OpenAiStyle.ListModelsAsync(othersHttp, company, key, context.RequestAborted);
            if (list.Problem is { } problem) return Results.Json(new { problem }, json);
            others.Keep(company, key);
            return Results.Json(new { companyId = company.Id, models = list.Models.Select(Offered), settings = windowSettings() }, json);
        });

        app.MapGet("/app/api/models/list", async (string? company, HttpContext context) =>
        {
            if (others.Company(company) is not { } connected) return Results.NotFound();
            if (others.KeyOf(connected.Id).Read() is not { Length: > 0 } key)
                return Results.Json(new { problem = OtherCompanyProblem.KeyMissing }, json);
            var list = await OpenAiStyle.ListModelsAsync(othersHttp, connected, key, context.RequestAborted);
            return list.Problem is { } problem
                ? Results.Json(new { problem }, json)
                : Results.Json(new { models = list.Models.Select(Offered) }, json);
        });

        app.MapPost("/app/api/models/try", async (HttpContext context) =>
        {
            if (await TrayServer.ReadAsync<ModelTrial>(context) is not { ModelId: { } modelId } asked
                || modelId.Trim().Length is 0 or > NameLength
                || asked.Name?.Trim().Length > NameLength
                || (asked.InputPrice is not null || asked.OutputPrice is not null) && !IsTypedPrice(asked.InputPrice, asked.OutputPrice))
                return Results.BadRequest();
            if (others.Company(asked.CompanyId) is not { } company) return Results.NotFound();
            modelId = modelId.Trim();
            var name = asked.Name?.Trim() is { Length: > 0 } given ? given : modelId;

            var price = asked is { InputPrice: { } input, OutputPrice: { } output }
                ? new ModelPrice(input, output, null, ModelPrice.FromReader)
                : await KnownPriceAsync(company, modelId, context.RequestAborted);
            if (price is null) return Results.Json(new { problem = NoPrice }, json);
            if (access.WhyNoCall() is { } stopped) return Results.Json(new { problem = stopped }, json);

            var trial = await engine.TrialAsync(
                company, modelId, name, price, choices.Now.ExplanationLanguage, context.RequestAborted);
            if (trial.Call is { } call)
            {
                notebook.RecordModelCall(call);
                access.CallEnded(call.Company, trial.Answer is not null ? null
                    : trial.Why == OtherCompanyProblem.Unreachable ? ExplainEvent.Offline
                    : ExplainEvent.Failed);
            }
            if (trial.Added is { } added) others.Add(added);
            return Results.Json(new
            {
                added = trial.Added is not null,
                // What the Model row's choice holds for it, for "Answer with this model".
                choice = trial.Added?.ChoiceId,
                problem = trial.Why,
                // The sentence the trial looked up, for the reader to judge the answer by.
                sentence = MeaningEngineSetup.TrialRequest.Sentence,
                lines = trial.Answer?.Lines.Select(line => new { label = line.Label, text = line.Text }) ?? [],
                kind = trial.Answer is { } answer ? KindLabels.In(choices.Now.ExplanationLanguage, answer.Line("KIND")) : null,
                totalMs = trial.Call?.TotalMs,
                costNanoUsd = trial.Call?.CostNanoUsd,
                settings = windowSettings(),
            }, json);
        });

        app.MapPost("/app/api/models/remove", async (HttpContext context) =>
        {
            var removed = await TrayServer.ReadAsync<ModelRemoval>(context) switch
            {
                { Model: { } model, CompanyId: null } => others.RemoveModel(model),
                { Model: null, CompanyId: { } company } => others.RemoveCompany(company),
                _ => (bool?)null,
            };
            return removed switch
            {
                null => Results.BadRequest(),
                false => Results.NotFound(),
                true => Results.Json(windowSettings(), json),
            };
        });
    }

    /// <summary>The companies connected, each with its key's status and its models, as the Models section shows them. No key is in it.</summary>
    public object Shown() => others.Companies.Select(company => new
    {
        id = company.Id,
        kind = company.Kind,
        name = company.Name,
        // Only the reader's own address; a built-in company's is the app's.
        address = company.Kind == CompanyKind.Other.Id ? company.Address : null,
        key = others.KeyOf(company.Id).Status(),
        models = others.Models.Where(model => model.CompanyId == company.Id).Select(model => new
        {
            choice = model.ChoiceId,
            id = model.Id,
            name = model.Name,
            price = Price(model.Price),
        }),
    });

    /// <summary>The kinds of company "Add a model" offers.</summary>
    public static object Kinds() => CompanyKind.All.Select(kind => new { id = kind.Id, name = kind.Name });

    /// <summary>
    /// The company to connect: one connected before, by its id; a built-in one by its kind (the
    /// one connected before, if any); or a new one of kind Other, with the name and the address
    /// the reader typed. Null when the request doesn't name one that can be.
    /// </summary>
    private OtherCompany? CompanyFor(CompanyConnection asked)
    {
        if (asked.CompanyId is { } id) return asked.Kind is null ? others.Company(id) : null;
        if (CompanyKind.Of(asked.Kind) is not { } kind) return null;
        if (kind.Address is { } address) return others.Company(kind.Id) ?? new OtherCompany(kind.Id, kind.Id, kind.Name, address);
        if (asked.Name?.Trim() is not { Length: > 0 and <= NameLength } name || ApiAddress(asked.Address) is not { } typed) return null;
        return new OtherCompany($"{kind.Id}-{Guid.NewGuid():N}"[..(kind.Id.Length + 9)], kind.Id, name, typed);
    }

    /// <summary>Whether a name for a new company of kind Other is one another company has, in any case.</summary>
    private bool IsTaken(string name) =>
        CompanyKind.All.Where(kind => kind.Address is not null).Select(kind => kind.Name)
            .Concat(others.Companies.Select(connected => connected.Name))
            .Append(MeaningEngineSetup.Anthropic)
            .Any(taken => taken.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The address the reader typed for a company of kind Other, as the app calls it, with no "/"
    /// at its end: an https address, or an http one for a server on this PC or the reader's own
    /// network. Anywhere else, the key would cross the internet unencrypted.
    /// </summary>
    private static string? ApiAddress(string? typed) =>
        Uri.TryCreate(typed?.Trim(), UriKind.Absolute, out var address)
        && (address.Scheme == "https" || address.Scheme == "http" && IsOnReadersNetwork(address))
        && string.IsNullOrEmpty(address.Query) && string.IsNullOrEmpty(address.Fragment)
            ? address.AbsoluteUri.TrimEnd('/')
            : null;

    /// <summary>
    /// Whether an address is this PC or one on the reader's own network: a private IP address,
    /// a computer's name with no dot in it, or one ending in ".local".
    /// </summary>
    private static bool IsOnReadersNetwork(Uri address)
    {
        if (address.IsLoopback) return true;
        if (!IPAddress.TryParse(address.DnsSafeHost, out var ip))
            return !address.Host.Contains('.') || address.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase);
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return ip.IsIPv6UniqueLocal || ip.IsIPv6LinkLocal;
        var bytes = ip.GetAddressBytes();
        return bytes[0] == 10
            || bytes[0] == 172 && bytes[1] is >= 16 and <= 31
            || bytes[0] == 192 && bytes[1] == 168
            || bytes[0] == 169 && bytes[1] == 254;
    }

    /// <summary>The price the app knows for a model: from its own list, or from the company's (OpenRouter's); null when it knows none.</summary>
    private async Task<ModelPrice?> KnownPriceAsync(OtherCompany company, string modelId, CancellationToken cancel)
    {
        if (PriceList.Find(company.Kind, modelId) is { } listed) return listed;
        if (company.Kind != CompanyKind.OpenRouter.Id || others.KeyOf(company.Id).Read() is not { Length: > 0 } key) return null;
        var list = await OpenAiStyle.ListModelsAsync(othersHttp, company, key, cancel);
        return list.Models.FirstOrDefault(model => model.Id == modelId)?.Price;
    }

    private static bool IsTypedPrice(decimal? input, decimal? output) =>
        input is > 0 and <= MostPrice && output is > 0 and <= MostPrice;

    private static object Offered(OfferedModel model) => new { id = model.Id, name = model.Name, price = model.Price is { } price ? Price(price) : null };

    private static object Price(ModelPrice price) =>
        new { input = price.Input, output = price.Output, cachedInput = price.CachedInput, from = price.From };
}
