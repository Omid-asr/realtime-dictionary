namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// What each model costs, in US dollars per million tokens, as Anthropic's price list
/// stood on 2026-12-05. The app's total is a close estimate; Anthropic's Console is the bill.
/// </summary>
public static class Prices
{
    private sealed record Price(decimal Input, decimal Output, decimal CacheRead)
    {
        /// <summary>Writing to the cache costs 1.25 times the input price for 5 minutes, twice for an hour.</summary>
        public decimal CacheWrite5m => Input * 1.25m;
        public decimal CacheWrite1h => Input * 2m;
    }

    private static readonly Dictionary<string, Price> ByModel = new()
    {
        ["claude-sonnet-5-5"] = new(Input: 2m, Output: 10m, CacheRead: 0.10m),
        ["claude-sonnet-5"] = new(Input: 2m, Output: 10m, CacheRead: 0.20m),
        ["claude-opus-5-5"] = new(Input: 4m, Output: 20m, CacheRead: 0.20m),
        ["claude-opus-5"] = new(Input: 5m, Output: 25m, CacheRead: 0.50m),
        ["claude-opus-4-8"] = new(Input: 5m, Output: 25m, CacheRead: 0.50m),
        ["claude-haiku-5-5"] = new(Input: 0.10m, Output: 0.50m, CacheRead: 0.01m),
    };

    /// <summary>
    /// A model the table doesn't know (the refusal fallback may pick one) is priced as the
    /// dearest model in it, so the month's total can come out too high but never too low.
    /// </summary>
    private static readonly Price Dearest = ByModel.Values.MaxBy(price => price.Output)!;

    /// <summary>The cost of these tokens on this model, in billionths of a US dollar.</summary>
    public static long CostNanoUsd(string model, TokenCounts tokens)
    {
        var price = PriceOf(model);
        // A dollar per million tokens is a thousand billionths of a dollar per token.
        return (long)Math.Round(1000m * (
            tokens.Input * price.Input
            + tokens.CacheWrite5m * price.CacheWrite5m
            + tokens.CacheWrite1h * price.CacheWrite1h
            + tokens.CacheRead * price.CacheRead
            + tokens.Output * price.Output));
    }

    private static Price PriceOf(string model)
    {
        if (ByModel.TryGetValue(model, out var exact)) return exact;
        // A name with something after it ("claude-sonnet-5-5-20261001") is the longest name it begins with.
        var known = ByModel.Keys.Where(name => model.StartsWith(name + "-", StringComparison.Ordinal))
            .MaxBy(name => name.Length);
        return known is null ? Dearest : ByModel[known];
    }
}
