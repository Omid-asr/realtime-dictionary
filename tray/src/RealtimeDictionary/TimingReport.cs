namespace RealtimeDictionary;

/// <summary>
/// What the extension, or the reading apps' panel, reports once an answer is on show: how
/// long the reader waited, from the click, for the first words and for the whole first view.
/// Only the page that shows the answer sees both ends.
/// </summary>
public sealed record TimingReport(Guid? LookupId, int? FirstWordsMs, int? FirstViewMs)
{
    /// <summary>No real wait is longer than this; a larger number is a mistake.</summary>
    private const int LongestWaitMs = 10 * 60 * 1000;

    public bool IsValid =>
        LookupId is not null
        && FirstWordsMs is >= 0
        && FirstViewMs is <= LongestWaitMs
        && FirstWordsMs <= FirstViewMs;
}
