using System.Diagnostics;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using Xunit.Abstractions;

namespace RealtimeDictionary.Tests;

/// <summary>
/// One Lookup against the real Claude, to check that Anthropic accepts the request as
/// the app builds it. It costs money (about 3 cents when the instructions aren't cached
/// yet, under 1 cent otherwise), so it only runs when asked for:
/// set RTD_REAL_CLAUDE=1. The key is read from APP_ANTHROPIC_API_KEY in the project's
/// .env file and is never printed.
/// </summary>
public class RealClaudeTests(ITestOutputHelper output)
{
    [RealClaudeFact]
    public async Task Claude_accepts_the_request_and_streams_an_Explanation()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: AppKeyFromDotEnv(), realClaude: true);
        var clock = Stopwatch.StartNew();
        TimeSpan? firstWords = null;
        var events = new List<JsonElement>();

        await foreach (var e in tray.ExplainAsync(new
        {
            word = "down",
            wordStart = 43,
            sentence = "They offered him the job, but he turned it down.",
        }))
        {
            if (e.GetProperty("type").GetString() == "line") firstWords ??= clock.Elapsed;
            events.Add(e);
        }

        foreach (var e in events) output.WriteLine(e.GetRawText());
        output.WriteLine($"First words after {firstWords?.TotalSeconds:0.00} s, all after {clock.Elapsed.TotalSeconds:0.00} s.");
        Assert.Equal("start", events[0].GetProperty("type").GetString());
        Assert.Equal("end", events[^1].GetProperty("type").GetString());
        var labels = events.Where(e => e.TryGetProperty("label", out _)).Select(e => e.GetProperty("label").GetString()).Distinct();
        Assert.Equal(
            ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS", "IN THIS SENTENCE"],
            labels);
    }

    private static string AppKeyFromDotEnv()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var file = Path.Combine(folder.FullName, ".env");
            if (!File.Exists(file)) continue;
            var line = File.ReadLines(file).FirstOrDefault(l => l.StartsWith("APP_ANTHROPIC_API_KEY=", StringComparison.Ordinal));
            if (line is not null) return line[(line.IndexOf('=') + 1)..].Trim().Trim('\'', '"');
        }
        throw new InvalidOperationException("No APP_ANTHROPIC_API_KEY line in a .env file above the tests.");
    }

    private sealed class RealClaudeFactAttribute : FactAttribute
    {
        public RealClaudeFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("RTD_REAL_CLAUDE") != "1")
                Skip = "Costs money. Set RTD_REAL_CLAUDE=1 to run it.";
        }
    }
}
