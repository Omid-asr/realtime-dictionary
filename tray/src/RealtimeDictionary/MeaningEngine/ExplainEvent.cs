using System.Text.Json.Serialization;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// One event of the reply to Explain, sent to the extension as one line of JSON.
/// A reply is a start event, the Explanation's labelled lines as they arrive, then an
/// end event; or a notice saying why no Explanation came.
/// </summary>
public sealed record ExplainEvent
{
    public const string KeyMissing = "key-missing";
    public const string KeyRejected = "key-rejected";
    public const string Failed = "failed";

    public required string Type { get; init; }

    /// <summary>On start: whether this Lookup is a repeat, answered from the Notebook.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Repeat { get; init; }

    /// <summary>On a line: its label, exactly as the model writes it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    /// <summary>On a line: the text to add to what has already arrived under this label.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    /// <summary>On end: whether the Lookup was saved in the Notebook.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Saved { get; init; }

    /// <summary>On a notice: why no Explanation came.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; init; }

    public static ExplainEvent Start() => new() { Type = "start", Repeat = false };
    public static ExplainEvent Line(string label, string text) => new() { Type = "line", Label = label, Text = text };
    public static ExplainEvent End() => new() { Type = "end", Saved = false };
    public static ExplainEvent Notice(string kind) => new() { Type = "notice", Kind = kind };
}
