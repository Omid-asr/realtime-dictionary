using System.Reflection;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// The one place that says which model answers Lookups and how it is asked.
/// This is the setup the Meaning quality test approved: Sonnet 5.5, effort low,
/// adaptive thinking, the server-side refusal fallback, and the instructions.
/// </summary>
public static class MeaningEngineSetup
{
    public const string Model = "claude-sonnet-5-5";
    public static readonly Effort Effort = Effort.Low;

    /// <summary>The effort as it is written in the Notebook and the cost ledger.</summary>
    public const string EffortName = "low";
    public const long MaxTokens = 3000;

    /// <summary>Lets Anthropic's servers re-serve a refused request with another model.</summary>
    public const string FallbackBeta = "server-side-fallback-2026-07-01";

    /// <summary>The Explanation Language until the setting exists (ticket 13).</summary>
    public const string ExplanationLanguage = "Persian";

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
    /// The line every More request ends with, as in the re-test of the minimal Explanation:
    /// without it the model wrote the optional lines almost every time. Explain gets none.
    /// </summary>
    public static string MoreReminder(string explanationLanguage) => explanationLanguage == "English"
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
