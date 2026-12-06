using System.Text.Json.Serialization;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// One of the kinds of company that "Add a model" offers, with the ways its API differs from
/// the others' (as each company's documents had them on 2026-12-06).
/// </summary>
/// <param name="Id">The kind's name in the app; a company of a built-in kind has it as its id too.</param>
/// <param name="Name">As the app shows it, and as the Notebook and the cost ledger write it for the company's calls.</param>
/// <param name="Address">Where its OpenAI-style API is; null for Other, whose address the reader gives.</param>
public sealed record CompanyKind(string Id, string Name, string? Address)
{
    public static readonly CompanyKind OpenAI = new("openai", "OpenAI", "https://api.openai.com/v1")
    {
        MaxTokensField = "max_completion_tokens",
    };
    public static readonly CompanyKind Google = new("google", "Google", "https://generativelanguage.googleapis.com/v1beta/openai")
    {
        ListsModelsByPath = true,
    };
    public static readonly CompanyKind DeepSeek = new("deepseek", "DeepSeek", "https://api.deepseek.com");
    public static readonly CompanyKind OpenRouter = new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1")
    {
        MaxTokensField = "max_completion_tokens",
        ReasoningAsObject = true,
        ChecksKeyApart = true,
    };
    public static readonly CompanyKind Other = new("other", "Other", null);

    /// <summary>
    /// What its API calls the most an answer may use. OpenAI's reasoning models refuse the older
    /// "max_tokens", and OpenRouter prefers the newer; DeepSeek knows only the older, and Google names neither.
    /// </summary>
    public string MaxTokensField { get; init; } = "max_tokens";

    /// <summary>Whether its API takes the reasoning setting in an object ("reasoning": {"effort": …}), as OpenRouter's does, not as "reasoning_effort".</summary>
    public bool ReasoningAsObject { get; init; }

    /// <summary>Whether its list of models is open to anyone, so that the key has to be checked on its own, at "/key", as OpenRouter's is.</summary>
    public bool ChecksKeyApart { get; init; }

    /// <summary>Whether its list names each model by its path ("models/gemini-…"), where its chat API takes the name alone, as Google's does.</summary>
    public bool ListsModelsByPath { get; init; }

    /// <summary>The kinds, in the order the main window lists them.</summary>
    public static readonly IReadOnlyList<CompanyKind> All = [OpenAI, Google, DeepSeek, OpenRouter, Other];

    /// <summary>The kind by its id; null for one the app doesn't have.</summary>
    public static CompanyKind? Of(string? id) => All.FirstOrDefault(kind => kind.Id == id);
}

/// <summary>A company the reader connected with its key, to add its models.</summary>
/// <param name="Id">For a built-in company, its kind's id; for one of kind Other, "other-" and eight letters or digits.</param>
/// <param name="Kind">The id of its <see cref="CompanyKind"/>.</param>
/// <param name="Name">As the app shows it: the kind's name, or the one the reader gave a company of kind Other.</param>
/// <param name="Address">Its API's address, with no "/" at its end.</param>
public sealed record OtherCompany(string Id, string Kind, string Name, string Address);

/// <summary>What a model costs, in US dollars per million tokens, and where the app has it from.</summary>
/// <param name="CachedInput">An input token the company read from its cache; null when it is priced as any input token.</param>
/// <param name="From">
/// <see cref="FromList"/> (the list the app carries), <see cref="FromCompany"/> (the company's own list
/// of models, as OpenRouter's has them) or <see cref="FromReader"/> (typed by the reader).
/// </param>
public sealed record ModelPrice(decimal Input, decimal Output, decimal? CachedInput, string From)
{
    public const string FromList = "list";
    public const string FromCompany = "company";
    public const string FromReader = "reader";

    /// <summary>Whether it is a price at all: a model can't be used for nothing, or for less.</summary>
    [JsonIgnore]
    public bool IsPrice => Input > 0 && Output > 0 && CachedInput is null or >= 0;
}

/// <summary>A model of another company that the reader added, with its price.</summary>
/// <param name="CompanyId">The <see cref="OtherCompany.Id"/> of its company.</param>
/// <param name="Id">The model's name in its company's API.</param>
/// <param name="Name">As the settings show it.</param>
/// <param name="Reasoning">
/// The lowest reasoning setting the company took for it in the trial, sent with every call; null
/// when it took none, and the model reasons as it does by default.
/// </param>
public sealed record AddedModel(string CompanyId, string Id, string Name, ModelPrice Price, string? Reasoning)
{
    /// <summary>
    /// What the reader's choice of model holds for it: its company's id, "/", and its own. A
    /// company's id has no "/", and none of Claude's ids has one, so the choices never meet.
    /// </summary>
    [JsonIgnore]
    public string ChoiceId => ChoiceIdOf(CompanyId, Id);

    public static string ChoiceIdOf(string companyId, string modelId) => $"{companyId}/{modelId}";
}

/// <summary>A model the reader added, as the Meaning Engine asks it: with its company.</summary>
public sealed record OtherModel(OtherCompany Connection, AddedModel Added)
    : AnsweringModel(Connection.Name, Added.Id, Added.Name, Added.ChoiceId);
