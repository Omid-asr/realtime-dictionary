using System.Net;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Every model call adds one row to the cost ledger. Costs are in billionths of a US
/// dollar; the expected numbers are worked out by hand from Anthropic's price list
/// (Sonnet 5.5, per million tokens: input $2, output $10, cache read $0.10, one-hour
/// cache write $4).
/// </summary>
public class CostLedgerTests
{
    [Fact]
    public async Task A_model_call_adds_one_ledger_row_with_its_tokens_and_cost()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { InputTokens = 62, CacheReadTokens = 5675, OutputTokens = 203 });
        tray.Clock.Now = new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.Zero);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("2026-12-31T23:59:58.000Z", call["created_at"]);
        Assert.Equal("explain", call["operation"]);
        Assert.Equal("claude-sonnet-5-5", call["model"]);
        Assert.Equal("low", call["effort"]);
        Assert.Equal(62L, call["input_tokens"]);
        Assert.Equal(0L, call["cache_write_5m_tokens"]);
        Assert.Equal(0L, call["cache_write_1h_tokens"]);
        Assert.Equal(5675L, call["cache_read_tokens"]);
        Assert.Equal(203L, call["output_tokens"]);
        // 62 x $2 + 5675 x $0.10 + 203 x $10, per million = $0.0027215
        Assert.Equal(2_721_500L, call["cost_nano_usd"]);
        Assert.Equal("done", call["outcome"]);
        Assert.Equal(events[^1].GetProperty("lookupId").GetString(), call["lookup_id"]);
        Assert.NotNull(call["first_words_ms"]);
        Assert.NotNull(call["total_ms"]);
    }

    [Fact]
    public async Task Writing_the_instructions_to_the_cache_is_priced_at_the_one_hour_rate()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { InputTokens = 62, CacheWrite1hTokens = 5675, CacheReadTokens = 0, OutputTokens = 203 });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(5675L, call["cache_write_1h_tokens"]);
        Assert.Equal(0L, call["cache_read_tokens"]);
        // 62 x $2 + 5675 x $4 + 203 x $10, per million = $0.024854
        Assert.Equal(24_854_000L, call["cost_nano_usd"]);
    }

    [Fact]
    public async Task A_call_that_fails_before_an_answer_begins_is_in_the_ledger_too()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", "max_tokens: must be greater than 0");

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("error", call["outcome"]);
        Assert.Equal("claude-sonnet-5-5", call["model"]);
        Assert.Equal(0L, call["cost_nano_usd"]);
        Assert.Null(call["lookup_id"]);
        Assert.Null(call["first_words_ms"]);
    }

    [Fact]
    public async Task A_call_that_breaks_in_the_middle_keeps_the_cost_known_so_far()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { InputTokens = 62, CacheReadTokens = 5675, BreakAfter = 120 });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("error", call["outcome"]);
        Assert.Null(call["lookup_id"]);
        // The input was read and is billed: 62 x $2 + 5675 x $0.10 + the 1 output token the first event reports x $10.
        Assert.Equal(62L, call["input_tokens"]);
        Assert.Equal(701_500L, call["cost_nano_usd"]);
    }

    [Fact]
    public async Task An_answer_the_model_declines_to_give_is_in_the_ledger_as_refused()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack("", new() { StopReason = "refusal", InputTokens = 62, CacheReadTokens = 5675, OutputTokens = 4 });

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("failed", Assert.Single(events).GetProperty("kind").GetString());
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("refused", call["outcome"]);
        Assert.Equal(731_500L, call["cost_nano_usd"]);   // 62 x $2 + 5675 x $0.10 + 4 x $10
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task When_another_model_took_over_each_attempt_is_priced_at_its_own_models_rate()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new()
        {
            // The top-level numbers describe the last attempt only.
            InputTokens = 62, CacheReadTokens = 5675, OutputTokens = 203,
            Attempts =
            [
                new { type = "message", model = "claude-sonnet-5-5", input_tokens = 62, cache_creation_input_tokens = 0, cache_read_input_tokens = 5675, output_tokens = 10 },
                new { type = "fallback_message", model = "claude-sonnet-5", input_tokens = 62, cache_creation_input_tokens = 0, cache_read_input_tokens = 5675, output_tokens = 203 },
            ],
        });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("claude-sonnet-5", call["model"]);
        Assert.Equal(124L, call["input_tokens"]);
        Assert.Equal(11350L, call["cache_read_tokens"]);
        Assert.Equal(213L, call["output_tokens"]);
        // Sonnet 5.5: 62 x $2 + 5675 x $0.10 + 10 x $10 = $0.0007915
        // Sonnet 5:   62 x $2 + 5675 x $0.20 + 203 x $10 = $0.003289
        Assert.Equal(791_500L + 3_289_000L, call["cost_nano_usd"]);
        Assert.Equal("claude-sonnet-5", Assert.Single(tray.Notebook.Rows("answer"))["model"]);
    }

    [Fact]
    public async Task A_model_the_price_list_does_not_know_is_priced_as_the_dearest_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { Model = "claude-some-future-model", InputTokens = 100, CacheReadTokens = 0, OutputTokens = 100 });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        // Opus 5: 100 x $5 + 100 x $25, per million = $0.003. Too high is safer than too low.
        Assert.Equal(3_000_000L, Assert.Single(tray.Notebook.Rows("model_call"))["cost_nano_usd"]);
    }

    [Fact]
    public async Task Without_a_key_no_call_is_made_and_the_ledger_stays_empty()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Empty(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task A_repeat_costs_nothing_and_adds_no_ledger_row()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Single(tray.Notebook.Rows("model_call"));
    }
}
