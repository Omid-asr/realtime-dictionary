namespace RealtimeDictionary.MeaningEngine;

/// <summary>The labelled lines the answer to one operation is made of.</summary>
/// <param name="Labels">Every label the answer may carry. A line with any other label is ignored.</param>
/// <param name="Required">The lines without which the answer is not complete.</param>
/// <param name="InPieces">The long lines, given out piece by piece as they are written.</param>
/// <param name="CompleteAlone">A line that is a complete answer by itself, when the shape has one.</param>
public sealed record AnswerShape(string[] Labels, string[] Required, string[] InPieces, string? CompleteAlone = null)
{
    /// <summary>The one line the model writes when the sentence allows no reading but the rejected ones.</summary>
    public const string NoOtherReading = "NO OTHER READING";

    /// <summary>Whether an answer with these labels written lacks nothing.</summary>
    public bool IsCompleteWith(IReadOnlySet<string> written) =>
        (CompleteAlone is not null && written.Contains(CompleteAlone)) || Required.All(written.Contains);

    /// <summary>The first view. An English Explanation has no EQUIVALENTS line.</summary>
    public static AnswerShape Explain(string explanationLanguage)
    {
        string[] labels = ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS"];
        return new(
            labels,
            Required: explanationLanguage == "English" ? [.. labels.Where(label => label != "EQUIVALENTS")] : labels,
            InPieces: ["MEANING"]);
    }

    /// <summary>
    /// The next most likely reading, in the lines of a first view; or the one line that
    /// says there is no other reading.
    /// </summary>
    public static AnswerShape AnotherMeaning(string explanationLanguage)
    {
        var explain = Explain(explanationLanguage);
        return explain with { Labels = [.. explain.Labels, NoOtherReading], CompleteAlone = NoOtherReading };
    }

    /// <summary>
    /// One Example, and Details only when the model writes them. A Persian answer has the
    /// Example's Persian version and may tell how a Persian idiom differs; an English one
    /// may have a DETAIL line instead. The Example comes whole, so the marks in it can be read.
    /// </summary>
    public static AnswerShape More(string explanationLanguage)
    {
        string[] details = explanationLanguage == "English" ? ["DETAIL", "WATCH OUT"] : ["DIFFERENCE", "WATCH OUT"];
        string[] required = explanationLanguage == "English" ? ["EXAMPLE"] : ["EXAMPLE", "TRANSLATION"];
        return new(
            Labels: [.. required, .. details],
            Required: required,
            InPieces: [.. required.Where(label => label != "EXAMPLE"), .. details]);
    }
}
