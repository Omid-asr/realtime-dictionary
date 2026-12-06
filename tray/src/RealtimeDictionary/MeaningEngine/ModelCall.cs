namespace RealtimeDictionary.MeaningEngine;

/// <summary>The tokens one model call used, by the kinds Anthropic prices differently.</summary>
public readonly record struct TokenCounts(long Input, long CacheWrite5m, long CacheWrite1h, long CacheRead, long Output)
{
    public static TokenCounts operator +(TokenCounts a, TokenCounts b) => new(
        a.Input + b.Input, a.CacheWrite5m + b.CacheWrite5m, a.CacheWrite1h + b.CacheWrite1h,
        a.CacheRead + b.CacheRead, a.Output + b.Output);
}

/// <summary>One call to the model, whatever its outcome: one row of the cost ledger.</summary>
public sealed record ModelCall
{
    public const string Done = "done";
    public const string Refused = "refused";
    public const string Error = "error";
    public const string Cancelled = "cancelled";

    /// <summary>What the call was for: "explain", "more", "another-meaning", or "trial" for a model being added.</summary>
    public required string Operation { get; init; }

    /// <summary>The company whose model was called, by the name the app shows for it: "Anthropic" for Claude.</summary>
    public required string Company { get; init; }

    /// <summary>The model that answered; the one that was asked when no answer began.</summary>
    public required string Model { get; init; }

    public required string Effort { get; init; }
    public required TokenCounts Tokens { get; init; }

    /// <summary>The cost in billionths of a US dollar, so that sums stay exact.</summary>
    public required long CostNanoUsd { get; init; }

    /// <summary>From sending the request to the first line of the answer; null when none came.</summary>
    public long? FirstWordsMs { get; init; }

    /// <summary>From sending the request to the end of the call.</summary>
    public required long TotalMs { get; init; }

    /// <summary>done, refused, error or cancelled.</summary>
    public required string Outcome { get; init; }
}
