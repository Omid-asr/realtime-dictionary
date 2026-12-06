namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// A complete answer of the model: its labelled lines, in the order the model wrote them,
/// after the guards. This is what the Notebook keeps.
/// </summary>
public class LabelledAnswer(IReadOnlyList<(string Label, string Text)> lines)
{
    public IReadOnlyList<(string Label, string Text)> Lines { get; } = lines;

    /// <summary>The text of a line, or "" when the answer has no such line.</summary>
    public string Line(string label) => Lines.FirstOrDefault(l => l.Label == label).Text ?? "";

    /// <summary>The lines as text, one "LABEL: text" per line: the form the Notebook stores.</summary>
    public string AsText() => string.Join("\n", Lines.Select(l => $"{l.Label}: {l.Text}"));

    /// <summary>Reads back the lines <see cref="AsText"/> wrote.</summary>
    public static IReadOnlyList<(string Label, string Text)> LinesFrom(string text) =>
        [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line =>
        {
            var colon = line.IndexOf(": ", StringComparison.Ordinal);
            return colon < 0 ? (line, "") : (line[..colon], line[(colon + 2)..]);
        })];
}

/// <summary>A complete answer to Explain. Its lines are also what the panel shows.</summary>
public sealed class Explanation(IReadOnlyList<(string Label, string Text)> lines) : LabelledAnswer(lines)
{
    /// <summary>What separates the Expression as in the sentence from its dictionary form.</summary>
    private const string FormSeparator = " — ";

    /// <summary>The Expression as it appears in the sentence ("turned it down").</summary>
    public string Expression => Line("EXPRESSION").Split(FormSeparator)[0].Trim();

    /// <summary>The Expression's dictionary form ("turn (something) down").</summary>
    public string DictionaryForm => Line("EXPRESSION").Split(FormSeparator)[^1].Trim();

    /// <summary>The words of the sentence that make up the Expression ("turned | down").</summary>
    public string Highlight => Line("HIGHLIGHT");

    /// <summary>
    /// Whether this is the short answer for a plain name (a person, a place, a company):
    /// not an Expression to learn, so it is not saved.
    /// </summary>
    public bool IsName => Line("KIND").Split(',')[0].Trim().Equals("name", StringComparison.OrdinalIgnoreCase);
}

/// <summary>What the Meaning Engine gives out while it answers.</summary>
public abstract record EngineOutput;

/// <summary>A labelled line of the answer, or the next piece of one.</summary>
public sealed record AnswerLine(string Label, string Text) : EngineOutput;

/// <summary>Everything given out so far is void: the lines that follow are the answer.</summary>
public sealed record AnswerStartsOver : EngineOutput;

/// <summary>
/// The last output, always. <paramref name="Call"/> is the model call for the cost ledger
/// (null when no call was made); <paramref name="Answer"/> is the complete answer,
/// or null with <paramref name="Problem"/> saying why there is none.
/// </summary>
/// <param name="Problem">The notice the panel gets, as <see cref="ExplainEvent"/> names it.</param>
/// <param name="Why">
/// For another company's model, what went wrong in the reader's words, as the trial of a model
/// says it (<see cref="OtherCompanyProblem"/>); null for Claude's, and when nothing did.
/// </param>
public sealed record AnswerEnded(ModelCall? Call, LabelledAnswer? Answer, string? Problem, string? Why = null) : EngineOutput;
