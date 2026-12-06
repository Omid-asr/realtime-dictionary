using System.Reflection;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// The model a call goes to: one of Claude's (<see cref="ModelSetup"/>), or one of another
/// company that the reader added (<see cref="OtherModel"/>).
/// </summary>
/// <param name="Company">The company, by the name the app shows for it; also as the Notebook and the cost ledger write it.</param>
/// <param name="Id">The model's name in its company's API, also as the Notebook and the cost ledger write it.</param>
/// <param name="Name">The model's name as the settings show it.</param>
/// <param name="ChoiceId">What the reader's choice of model holds for it.</param>
public abstract record AnsweringModel(string Company, string Id, string Name, string ChoiceId)
{
    /// <summary>
    /// Whether it is one of Claude's models, whose calls Anthropic's spend limit and the
    /// Anthropic key matter for. Told by the company: no other company may take Anthropic's name.
    /// </summary>
    public bool IsClaudes => IsAnthropic(Company);

    /// <summary>Whether a call by this company, as the ledger names it, was one to Claude.</summary>
    public static bool IsAnthropic(string company) => company == MeaningEngineSetup.Anthropic;
}

/// <summary>
/// One of Claude's models the reader can choose for the Meaning Engine, with the setup it was tested with.
/// Its choice is its id.
/// </summary>
/// <param name="EffortName">The effort as it is written in the Notebook and the cost ledger.</param>
/// <param name="Thinking">Adaptive thinking when true; thinking off when false.</param>
/// <param name="RefusalFallback">Whether Anthropic's servers may re-serve a refused request with another model.</param>
public sealed record ModelSetup(string Id, string Name, Effort Effort, string EffortName, bool Thinking, bool RefusalFallback)
    : AnsweringModel(MeaningEngineSetup.Anthropic, Id, Name, ChoiceId: Id);

/// <summary>
/// The one place that says which models can answer Lookups and how each is asked. Each
/// model has the setup the Meaning quality test ran it with: Sonnet 5.5 and Opus 5.5 with
/// effort low, adaptive thinking and the server-side refusal fallback; Haiku 5.5 with
/// thinking off and no fallback, which it doesn't have. Sonnet is the one the test approved,
/// and the one the reader starts with. All three get the same instructions.
/// </summary>
public static class MeaningEngineSetup
{
    /// <summary>Claude's company, as the Notebook and the cost ledger name it.</summary>
    public const string Anthropic = "Anthropic";

    public static readonly ModelSetup Haiku =
        new("claude-haiku-5-5", "Haiku 5.5", Effort.Medium, "medium", Thinking: false, RefusalFallback: false);

    public static readonly ModelSetup Sonnet =
        new("claude-sonnet-5-5", "Sonnet 5.5", Effort.Low, "low", Thinking: true, RefusalFallback: true);

    public static readonly ModelSetup Opus =
        new("claude-opus-5-5", "Opus 5.5", Effort.Low, "low", Thinking: true, RefusalFallback: true);

    /// <summary>Claude's models the settings offer, cheapest first. The reader may add others' (<see cref="OtherModel"/>).</summary>
    public static readonly IReadOnlyList<ModelSetup> Models = [Haiku, Sonnet, Opus];

    /// <summary>The model until the reader chooses another.</summary>
    public static readonly ModelSetup DefaultModel = Sonnet;

    /// <summary>The setup of one of Claude's models by its id; null for any other id.</summary>
    public static ModelSetup? ClaudeModel(string? id) => Models.FirstOrDefault(model => model.Id == id);

    public const long MaxTokens = 3000;

    /// <summary>
    /// The one sentence the trial of a model being added explains: an everyday phrasal verb,
    /// which every model the app can use should know.
    /// </summary>
    public static readonly ExplainRequest TrialRequest = new()
    {
        Sentence = "The match was called off because of the heavy rain.",
        Word = "off",
        WordStart = "The match was called ".Length,
    };

    /// <summary>Lets Anthropic's servers re-serve a refused request with another model.</summary>
    public const string FallbackBeta = "server-side-fallback-2026-07-01";

    /// <summary>The Explanation Languages, as the request and the Notebook name them.</summary>
    public const string Persian = "Persian";
    public const string English = "English";

    /// <summary>The Explanation Language until the reader chooses the other.</summary>
    public const string DefaultExplanationLanguage = Persian;

    /// <summary>The version of the instructions below. Saved with every answer.</summary>
    public const string PromptVersion = "v4";

    /// <summary>
    /// The instructions (line ends as "\n"). Version 2 was approved by the Meaning quality
    /// test; version 3 took out its last Explain line, the reader's whole sentence in Persian
    /// (the user's choice, 2026-12-05). Version 4 adds what the panel needs for text that
    /// isn't an ordinary English word (2026-12-06): the KIND labels abbreviation and name,
    /// the language of a foreign word, the short answer for a name, and the one line
    /// NO EXPLANATION for a text that isn't English. Its Test Set check (2026-12-06, with 13
    /// new sentences) found no answer with a different meaning.
    /// </summary>
    public static readonly string Instructions = ReadPrompt("system-prompt-v4.txt");

    /// <summary>
    /// The instructions for a Translation (line ends as "\n"): natural Persian, the whole text,
    /// nothing added and nothing left out, nothing but the Translation. Every model gets them,
    /// whichever the reader chose. Written once and tried by hand: by the user's decision
    /// (2026-12-05), a Translation has no quality test.
    /// </summary>
    public static readonly string TranslateInstructions = ReadPrompt("translate-prompt-v1.txt");

    /// <summary>
    /// The most a Translation from Claude may use, thinking included: the Persian of the longest
    /// selection taken (<see cref="TranslateRequest.MaxWords"/> words), with room to spare.
    /// </summary>
    public const long TranslateMaxTokens = 16_000;

    /// <summary>
    /// The line every More request ends with, as in the re-test of the minimal Explanation:
    /// without it the model wrote the optional lines almost every time. Explain gets none.
    /// </summary>
    public static string MoreReminder(string explanationLanguage) => explanationLanguage == English
        ? "Write EXAMPLE. Add DETAIL or WATCH OUT only if one of the cases listed for it applies; otherwise stop after EXAMPLE."
        : "Write EXAMPLE and TRANSLATION. Add DIFFERENCE or WATCH OUT only if one of the cases listed for it applies; otherwise stop after TRANSLATION.";

    private static string ReadPrompt(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(name, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
