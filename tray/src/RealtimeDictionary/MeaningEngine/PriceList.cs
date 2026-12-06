namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// The prices the app carries for well-known models of other companies, in US dollars per
/// million tokens (input, cached input, output), as each company's price page stood on
/// 2026-12-06. A new build of the app brings a new list; the app never asks a third party
/// for prices. OpenRouter's prices come from its own list of models, and a model of a company
/// of kind Other has the prices the reader types.
/// </summary>
/// <remarks>
/// Where a price changes with the hour or the date, the list has the higher one, so the
/// month's total can come out too high but never too low: DeepSeek's prices are those of its
/// busy hours (half of them the rest of the day), and Gemini 3.8 Flash's those from 2027-01-01
/// (half of them until then). Prices for very long prompts (over 200,000 tokens) don't matter
/// for a sentence. Reasoning is billed as output everywhere.
/// </remarks>
public static class PriceList
{
    private static readonly Dictionary<string, Dictionary<string, (decimal Input, decimal Cached, decimal Output)>> ByCompany = new()
    {
        [CompanyKind.OpenAI.Id] = new()
        {
            ["gpt-6-luna"] = (0.10m, 0.01m, 0.50m),
            ["gpt-6.1-terra"] = (1.00m, 0.05m, 5.00m),
            ["gpt-6.2-sol"] = (2.00m, 0.10m, 10.00m),
            ["gpt-6.2-astra"] = (8.00m, 0.40m, 40.00m),
            ["gpt-5.6-luna"] = (0.20m, 0.02m, 1.20m),
            ["gpt-5.6-terra"] = (2.00m, 0.20m, 12.00m),
            ["gpt-5.6-sol"] = (5.00m, 0.50m, 30.00m),
            ["gpt-5.4-mini"] = (0.75m, 0.075m, 4.50m),
            ["gpt-5.4-nano"] = (0.20m, 0.02m, 1.25m),
            ["gpt-5-mini"] = (0.25m, 0.025m, 2.00m),
            ["gpt-5-nano"] = (0.05m, 0.005m, 0.40m),
        },
        [CompanyKind.Google.Id] = new()
        {
            ["gemini-4-hydrogen"] = (1.50m, 0.075m, 7.50m),
            ["gemini-4-neon"] = (3.00m, 0.15m, 15.00m),
            ["gemini-4-carbon"] = (4.00m, 0.20m, 20.00m),
            ["gemini-3.8-flash"] = (1.50m, 0.15m, 7.50m),
            ["gemini-3.5-flash-lite"] = (0.30m, 0.03m, 2.50m),
            ["gemini-3.1-flash-lite"] = (0.25m, 0.025m, 1.50m),
            ["gemini-3.1-pro-preview"] = (2.00m, 0.20m, 12.00m),
            ["gemini-3-flash-preview"] = (0.50m, 0.05m, 3.00m),
            ["gemini-2.5-flash-lite"] = (0.10m, 0.01m, 0.40m),
        },
        [CompanyKind.DeepSeek.Id] = new()
        {
            ["deepseek-flash"] = (0.30m, 0.006m, 1.20m),
            // Still taken, and answered by the same model as deepseek-flash.
            ["deepseek-v4-flash"] = (0.30m, 0.006m, 1.20m),
            ["deepseek-v4-pro"] = (1.32m, 0.044m, 3.96m),
        },
    };

    /// <summary>
    /// The price of a company's model, by its name, or by the name of which it is a dated copy
    /// ("gpt-5-mini-2026-01-15" is gpt-5-mini); null when the list has none. Any other name
    /// that only begins like one in the list ("gpt-6.2-sol-pro") may cost more, and has no price here.
    /// </summary>
    /// <param name="kind">The company's kind, as <see cref="CompanyKind.Id"/> names it.</param>
    public static ModelPrice? Find(string kind, string modelId)
    {
        if (!ByCompany.TryGetValue(kind, out var models)) return null;
        var name = models.ContainsKey(modelId)
            ? modelId
            : models.Keys.FirstOrDefault(known =>
                modelId.StartsWith(known + "-", StringComparison.Ordinal)
                && modelId[(known.Length + 1)..].All(c => char.IsAsciiDigit(c) || c == '-'));
        if (name is null) return null;
        var (input, cached, output) = models[name];
        return new ModelPrice(input, output, cached, ModelPrice.FromList);
    }
}
