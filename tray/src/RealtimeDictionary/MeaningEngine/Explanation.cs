namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// A complete answer to Explain: its labelled lines, in the order the model wrote them,
/// after the guards. This is what the panel shows and what the Notebook keeps.
/// </summary>
public sealed class Explanation(IReadOnlyList<(string Label, string Text)> lines)
{
    /// <summary>What separates the Expression as in the sentence from its dictionary form.</summary>
    private const string FormSeparator = " — ";

    public IReadOnlyList<(string Label, string Text)> Lines { get; } = lines;

    /// <summary>The text of a line, or "" when the answer has no such line.</summary>
    public string Line(string label) => Lines.FirstOrDefault(l => l.Label == label).Text ?? "";

    /// <summary>The Expression as it appears in the sentence ("turned it down").</summary>
    public string Expression => Line("EXPRESSION").Split(FormSeparator)[0].Trim();

    /// <summary>The Expression's dictionary form ("turn (something) down").</summary>
    public string DictionaryForm => Line("EXPRESSION").Split(FormSeparator)[^1].Trim();

    /// <summary>The words of the sentence that make up the Expression ("turned | down").</summary>
    public string Highlight => Line("HIGHLIGHT");

    /// <summary>The lines as text, one "LABEL: text" per line: the form the Notebook stores.</summary>
    public string AsText() => string.Join("\n", Lines.Select(l => $"{l.Label}: {l.Text}"));

    /// <summary>Reads back what <see cref="AsText"/> wrote.</summary>
    public static Explanation FromText(string text) => new(
        [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line =>
        {
            var colon = line.IndexOf(": ", StringComparison.Ordinal);
            return colon < 0 ? (line, "") : (line[..colon], line[(colon + 2)..]);
        })]);
}

/// <summary>What the Meaning Engine gives out while it answers.</summary>
public abstract record EngineOutput;

/// <summary>A labelled line of the answer, or the next piece of one.</summary>
public sealed record AnswerLine(string Label, string Text) : EngineOutput;

/// <summary>Everything given out so far is void: the lines that follow are the answer.</summary>
public sealed record AnswerStartsOver : EngineOutput;

/// <summary>
/// The last output, always. <paramref name="Call"/> is the model call for the cost ledger
/// (null when no call was made); <paramref name="Explanation"/> is the complete answer,
/// or null with <paramref name="Problem"/> saying why there is none.
/// </summary>
public sealed record AnswerEnded(ModelCall? Call, Explanation? Explanation, string? Problem) : EngineOutput;
