using System.Reflection;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// The one place that says which model answers Lookups and how it is asked.
/// This is the setup the Meaning quality test approved: Sonnet 5.5, effort low,
/// adaptive thinking, the server-side refusal fallback, and the approved instructions.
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
    public const string PromptVersion = "v2";

    /// <summary>The approved instructions, byte for byte as tested (line ends as "\n").</summary>
    public static readonly string Instructions = ReadPrompt("system-prompt-v2.txt");

    private static string ReadPrompt(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(name, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
