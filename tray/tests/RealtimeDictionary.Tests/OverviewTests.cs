using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Overview: how the app is doing this month (a calendar month in UTC), as the main window
/// and the small window by the clock show it. The cost is the cost ledger's: every call
/// made this month, whether or not it saved anything. Costs are worked out by hand from
/// Anthropic's price list (Sonnet 5.5, per million tokens: input $2, output $10, cache read $0.10).
/// </summary>
public class OverviewTests
{
    private const string OfferedAnswer =
        "EXPRESSION: offered — offer\n" +
        "HIGHLIGHT: offered\n" +
        "PRONUNCIATION: /ˈɒfə/\n" +
        "KIND: word\n" +
        "MEANING: چیزی را به کسی پیشنهاد دادن.\n" +
        "EQUIVALENTS: «پیشنهاد دادن»";

    private const string DownIsADirection =
        "EXPRESSION: down — down\n" +
        "HIGHLIGHT: down\n" +
        "PRONUNCIATION: /daʊn/\n" +
        "KIND: word\n" +
        "MEANING: به سمتِ پایین.\n" +
        "EQUIVALENTS: «پایین»";

    private const string DanielIsAName =
        "EXPRESSION: Daniel — Daniel\n" +
        "HIGHLIGHT: Daniel\n" +
        "PRONUNCIATION: /ˈdænjəl/\n" +
        "KIND: name\n" +
        "MEANING: نامِ کوچکِ مردانه.\n" +
        "EQUIVALENTS: «دنیل»";

    [Fact]
    public async Task Overview_shows_the_months_Lookups_rejected_answers_cost_and_wait_for_the_first_view()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        // "turned it down": 62 x $2 + 5675 x $0.10 + 203 x $10, per million = $0.0027215
        tray.Claude.PlayBack(TurnedDownAnswer);
        var turnedDown = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString();
        // "offered": 62 x $2 + 5675 x $0.10 + 103 x $10 = $0.0017215
        tray.Claude.PlayBack(OfferedAnswer, new() { OutputTokens = 103 });
        var offered = (await tray.ExplainAsync(TurnedDown("offered")).ToListAsync())[^1].GetProperty("lookupId").GetString();
        // "Not this meaning?" on "turned it down" rejects its answer: another $0.0027215.
        tray.Claude.PlayBack(DownIsADirection);
        await tray.AnotherMeaningAsync(turnedDown!).ToListAsync();
        using var first = await tray.Extension.PostAsJsonAsync("/timing", new { lookupId = turnedDown, firstWordsMs = 700, firstViewMs = 2000 });
        using var second = await tray.Extension.PostAsJsonAsync("/timing", new { lookupId = offered, firstWordsMs = 900, firstViewMs = 3000 });

        var overview = await tray.OverviewAsync();

        Assert.Equal("2026-12", overview.GetProperty("month").GetString());
        Assert.Equal(2, overview.GetProperty("lookups").GetInt32());
        Assert.Equal(1, overview.GetProperty("rejected").GetInt32());
        Assert.Equal(0, overview.GetProperty("flagged").GetInt32());
        Assert.Equal(7_164_500L, overview.GetProperty("costNanoUsd").GetInt64());
        // Bad answers (rejected and Flagged): 1 in 2 Lookups.
        Assert.Equal(2, overview.GetProperty("badAnswersOneIn").GetInt32());
        Assert.Equal(2500, overview.GetProperty("averageFirstViewMs").GetInt32());
        Assert.Equal("none", overview.GetProperty("notice").GetString());
    }

    [Fact]
    public async Task The_cost_includes_calls_that_failed_and_answers_that_were_not_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        // A name is not saved: 62 x $2 + 5675 x $0.10 + 50 x $10 = $0.0011915
        tray.Claude.PlayBack(DanielIsAName, new() { OutputTokens = 50 });
        await tray.ExplainAsync(TurnedDown("Daniel", "Daniel waved at us from the top of the stairs.")).ToListAsync();
        // A call that broke in the middle: 62 x $2 + 5675 x $0.10 + 1 x $10 = $0.0007015
        tray.Claude.PlayBack(TurnedDownAnswer, new() { BreakAfter = 120 });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var overview = await tray.OverviewAsync();

        Assert.Equal(0, overview.GetProperty("lookups").GetInt32());
        Assert.Equal(1_893_000L, overview.GetProperty("costNanoUsd").GetInt64());
    }

    [Fact]
    public async Task A_Lookup_just_before_midnight_UTC_on_the_1st_belongs_to_the_month_before()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Clock.Now = new DateTimeOffset(2026, 11, 30, 23, 59, 59, 999, TimeSpan.Zero);
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        tray.Clock.Now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        tray.Claude.PlayBack(OfferedAnswer, new() { OutputTokens = 103 });
        await tray.ExplainAsync(TurnedDown("offered")).ToListAsync();

        var december = await tray.OverviewAsync();
        tray.Clock.Now = new DateTimeOffset(2026, 11, 30, 23, 59, 59, 999, TimeSpan.Zero);
        var november = await tray.OverviewAsync();

        Assert.Equal(("2026-12", 1, 1_721_500L), (december.GetProperty("month").GetString(), december.GetProperty("lookups").GetInt32(), december.GetProperty("costNanoUsd").GetInt64()));
        Assert.Equal(("2026-11", 1, 2_721_500L), (november.GetProperty("month").GetString(), november.GetProperty("lookups").GetInt32(), november.GetProperty("costNanoUsd").GetInt64()));
    }

    [Fact]
    public async Task A_month_with_nothing_yet_has_no_share_of_bad_answers_and_no_wait()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var overview = await tray.OverviewAsync();

        Assert.Equal(0, overview.GetProperty("lookups").GetInt32());
        Assert.Equal(0L, overview.GetProperty("costNanoUsd").GetInt64());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("badAnswersOneIn").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("averageFirstViewMs").ValueKind);
    }

    [Fact]
    public async Task A_month_with_no_bad_answer_has_no_share_of_bad_answers()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var overview = await tray.OverviewAsync();

        Assert.Equal(1, overview.GetProperty("lookups").GetInt32());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("badAnswersOneIn").ValueKind);
        // The extension hasn't reported how long the reader waited.
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("averageFirstViewMs").ValueKind);
    }

    [Fact]
    public async Task Overview_says_when_no_key_is_entered()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        Assert.Equal("key-missing", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    [Fact]
    public async Task Overview_says_when_Anthropic_refused_the_key()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", "invalid x-api-key");
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("key-rejected", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }
}
