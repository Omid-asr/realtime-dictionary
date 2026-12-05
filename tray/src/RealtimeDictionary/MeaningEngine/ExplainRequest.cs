namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// What the extension sends to start a Lookup: the word the reader pointed at, the
/// sentence it sits in, a little text around the sentence, and where it was read.
/// </summary>
public sealed record ExplainRequest
{
    public const int MaxSentenceLength = 4000;

    /// <summary>The word pointed at, exactly as it appears in the sentence.</summary>
    public string Word { get; init; } = "";

    /// <summary>Where the word starts in the sentence, counted in characters from 0.</summary>
    public int WordStart { get; init; }

    public string Sentence { get; init; } = "";
    public string Before { get; init; } = "";
    public string After { get; init; } = "";
    public string PageTitle { get; init; } = "";
    public string PageUrl { get; init; } = "";
    public string Site { get; init; } = "";
    public string Browser { get; init; } = "";
    public string Trigger { get; init; } = "";

    /// <summary>The page around the extension isn't trusted, so nothing is acted on unchecked.</summary>
    public bool IsValid =>
        Word is { Length: > 0 }
        && Sentence is { Length: <= MaxSentenceLength }
        && WordStart >= 0
        && WordStart <= Sentence.Length - Word.Length
        && string.CompareOrdinal(Sentence, WordStart, Word, 0, Word.Length) == 0;

    /// <summary>The sentence with the pointed word marked [[like this]], as the instructions expect.</summary>
    public string MarkedSentence =>
        $"{Sentence[..WordStart]}[[{Word}]]{Sentence[(WordStart + Word.Length)..]}";
}
