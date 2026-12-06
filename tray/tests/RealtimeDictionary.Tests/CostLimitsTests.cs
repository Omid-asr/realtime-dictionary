using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The budget and the things that keep new Lookups from Claude: the reminder when the month's
/// cost passes $10, the stop at $20 or at Anthropic's own spend limit, and no internet. The
/// month is a calendar month in UTC. Costs are Sonnet 5.5's: output $10 per million tokens,
/// so an answer of a million output tokens costs a little over $10.
/// </summary>
public class CostLimitsTests
{
    /// <summary>An answer that costs a little over $10: the recording's input, and a million tokens out.</summary>
    private static readonly FakeClaude.RecordedCall TenDollars = new() { OutputTokens = 1_000_000 };

    /// <summary>An answer that costs a little over $20.</summary>
    private static readonly FakeClaude.RecordedCall TwentyDollars = new() { OutputTokens = 2_000_000 };

    /// <summary>What the API says when a spend limit set in the Console is reached (platform.claude.com/docs/en/api/errors).</summary>
    private const string WorkspaceLimitReached =
        "You have reached your specified workspace API usage limits. You will regain access on 2027-01-01 at 00:00 UTC.";

    /// <summary>Looks up a word of "They offered him the job, but he turned it down.", answered by Claude.</summary>
    private static async Task<List<JsonElement>> LookUpAsync(TrayUnderTest tray, string word, FakeClaude.RecordedCall? call = null)
    {
        tray.Claude.PlayBack(word == "down" ? TurnedDownAnswer : AnswerFor(word, word, word), call);
        return await tray.ExplainAsync(TurnedDown(word)).ToListAsync();
    }

    /// <summary>Looks up a word while nothing reaches Claude, and gives back the reply's one notice.</summary>
    private static async Task<string?> NoticeForAsync(TrayUnderTest tray, string word)
    {
        var events = await tray.ExplainAsync(TurnedDown(word)).ToListAsync();
        var notice = Assert.Single(events);
        Assert.Equal("notice", TypeOf(notice));
        return notice.GetProperty("kind").GetString();
    }

    /// <summary>The Windows notifications the app asks for from now on, in order.</summary>
    private static ConcurrentQueue<Announcement> AnnouncementsOf(TrayUnderTest tray)
    {
        var announced = new ConcurrentQueue<Announcement>();
        tray.Server.Access.Announced += announced.Enqueue;
        return announced;
    }

    private static async Task<(string? Notice, bool CostReminder)> WindowsShowAsync(TrayUnderTest tray)
    {
        var overview = await tray.OverviewAsync();
        return (overview.GetProperty("notice").GetString(), overview.GetProperty("costReminder").GetBoolean());
    }

    private static async Task<JsonElement> TryAgainAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Window.PostAsync("/app/api/connection/check", null);
        reply.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await reply.Content.ReadAsStringAsync()).RootElement;
    }

    [Fact]
    public async Task Under_10_dollars_nothing_is_shown_and_nothing_announced()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = AnnouncementsOf(tray);

        await LookUpAsync(tray, "down");

        Assert.Equal(("none", false), await WindowsShowAsync(tray));
        Assert.Empty(announced);
    }

    [Fact]
    public async Task Past_10_dollars_the_windows_remind_the_reader_and_Windows_tells_them_once()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = AnnouncementsOf(tray);

        var events = await LookUpAsync(tray, "down", TenDollars);
        await LookUpAsync(tray, "offered");

        // Lookups go on as before: the reminder is only a reminder.
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(("none", true), await WindowsShowAsync(tray));
        Assert.Equal([Announcement.CostReminder], announced);
    }

    [Fact]
    public async Task The_reminder_is_announced_once_a_month_also_across_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await LookUpAsync(tray, "down", TenDollars);
        await tray.RestartAsync();
        var afterRestart = AnnouncementsOf(tray);

        await LookUpAsync(tray, "offered");
        tray.Clock.Now = new DateTimeOffset(2027, 1, 3, 9, 0, 0, TimeSpan.Zero);
        var januaryBefore = await WindowsShowAsync(tray);
        await LookUpAsync(tray, "job", TenDollars);

        Assert.Equal(("none", false), januaryBefore);
        Assert.Equal([Announcement.CostReminder], afterRestart);
    }

    [Fact]
    public async Task The_Notebook_keeps_the_months_it_remembers_as_settings_of_this_PC()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await LookUpAsync(tray, "down", TenDollars);
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached);
        await NoticeForAsync(tray, "offered");

        var kept = tray.Notebook.Rows("setting").ToDictionary(row => (string)row["name"]!, row => (string?)row["value"]);
        Assert.Equal("2026-12", kept["cost-reminder-announced-month"]);
        Assert.Equal("2026-12", kept["spend-limit-month"]);
        Assert.Equal("2026-12", kept["stop-announced-month"]);
    }

    [Fact]
    public void The_windows_and_the_panel_write_the_apps_own_amounts()
    {
        var windows = File.ReadAllText(Path.Combine(RepoFolder.Root, "tray", "src", "RealtimeDictionary", "Pages", "windows.js"));
        var panel = File.ReadAllText(Path.Combine(RepoFolder.Root, "extension", "src", "content", "panel.js"));

        Assert.Contains($"const REMINDER_AT = {ClaudeAccess.ReminderAtUsd};", windows);
        Assert.Contains($"const STOP_AT = {ClaudeAccess.StopAtUsd};", windows);
        // The panel's line for the stop says it, in Persian digits and in English.
        var stopLines = Regex.Matches(panel, @"'month-limit': '([^']*)'").Select(line => line.Groups[1].Value).ToList();
        var inPersianDigits = string.Concat($"{ClaudeAccess.StopAtUsd}".Select(digit => (char)('۰' + (digit - '0'))));
        Assert.Equal(2, stopLines.Count);
        Assert.Contains($"{inPersianDigits} دلار", stopLines[0]);
        Assert.Contains($"${ClaudeAccess.StopAtUsd} ", stopLines[1]);
    }

    [Fact]
    public async Task At_20_dollars_nothing_more_is_asked_of_Claude_and_every_way_in_says_so()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = AnnouncementsOf(tray);
        var saved = (await LookUpAsync(tray, "down", TwentyDollars))[^1].GetProperty("lookupId").GetString()!;
        var asked = tray.Claude.Requests.Count;

        var explain = await NoticeForAsync(tray, "offered");
        var more = Assert.Single(await tray.MoreAsync(saved).ToListAsync());
        var anotherMeaning = Assert.Single(await tray.AnotherMeaningAsync(saved).ToListAsync());

        Assert.Equal("month-limit", explain);
        Assert.Equal("month-limit", more.GetProperty("kind").GetString());
        Assert.Equal("month-limit", anotherMeaning.GetProperty("kind").GetString());
        Assert.Equal(asked, tray.Claude.Requests.Count);
        // Nothing was asked for in place of the answer, so it isn't marked rejected: it is asked about next month.
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
        // The stop is shown, not the reminder; and announced once, without the reminder before it.
        Assert.Equal(("month-limit", false), await WindowsShowAsync(tray));
        Assert.Equal([Announcement.MonthLimit], announced);
    }

    [Fact]
    public async Task The_stop_lifts_by_itself_when_the_new_month_begins_in_UTC()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Clock.Now = new DateTimeOffset(2026, 12, 31, 23, 50, 0, TimeSpan.Zero);
        await LookUpAsync(tray, "down", TwentyDollars);
        var lastMinute = (await tray.ExplainAsync(TurnedDown("offered")).ToListAsync()).Single();

        tray.Clock.Now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var newMonth = await WindowsShowAsync(tray);
        var events = await LookUpAsync(tray, "offered");

        Assert.Equal("month-limit", lastMinute.GetProperty("kind").GetString());
        Assert.Equal(("none", false), newMonth);
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached, null)]
    [InlineData(HttpStatusCode.TooManyRequests, "rate_limit_error", "You have reached your API usage limits.", "enforced_spend_limit_reached")]
    public async Task When_Anthropic_says_a_spend_limit_is_reached_the_app_shows_the_same_stop(
        HttpStatusCode status, string errorType, string message, string? errorCode)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = AnnouncementsOf(tray);
        // Anthropic's client tries a refusal it may outlast a few times: each try is refused.
        for (var i = 0; i < 3; i++) tray.Claude.FailWith(status, errorType, message, errorCode);

        var notice = await NoticeForAsync(tray, "down");

        Assert.Equal("spend-limit", notice);
        Assert.Equal(("spend-limit", false), await WindowsShowAsync(tray));
        Assert.Equal([Announcement.SpendLimit], announced);
    }

    [Fact]
    public async Task The_spend_limit_stop_stays_for_the_month_and_across_a_restart_until_Anthropic_answers_again()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached);
        await NoticeForAsync(tray, "down");
        await tray.RestartAsync();
        var afterRestart = await WindowsShowAsync(tray);

        // A refused call costs nothing, so the next Lookup still asks: the reader may have raised the limit.
        var events = await LookUpAsync(tray, "down");

        Assert.Equal("spend-limit", afterRestart.Notice);
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(("none", false), await WindowsShowAsync(tray));
    }

    [Fact]
    public async Task The_spend_limit_stop_lifts_when_the_new_month_begins()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached);
        await NoticeForAsync(tray, "down");

        tray.Clock.Now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(("none", false), await WindowsShowAsync(tray));
    }

    [Fact]
    public async Task Another_refusal_from_Anthropic_is_no_stop()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", "messages: text content blocks must be non-empty");

        var notice = await NoticeForAsync(tray, "down");

        Assert.Equal("failed", notice);
        Assert.Equal(("none", false), await WindowsShowAsync(tray));
    }

    [Fact]
    public async Task With_no_internet_the_panel_and_the_windows_say_so_and_nothing_is_announced()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = AnnouncementsOf(tray);
        tray.Claude.NoInternet = true;

        var notice = await NoticeForAsync(tray, "down");

        Assert.Equal("offline", notice);
        Assert.Equal(("offline", false), await WindowsShowAsync(tray));
        Assert.Empty(announced);
    }

    [Fact]
    public async Task Try_again_looks_whether_Anthropic_can_be_reached_now_and_asks_Claude_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.NoInternet = true;
        await NoticeForAsync(tray, "down");

        var stillOffline = await TryAgainAsync(tray);
        tray.Claude.NoInternet = false;
        var backOnline = await TryAgainAsync(tray);

        Assert.Equal("offline", stillOffline.GetProperty("notice").GetString());
        Assert.Equal("none", backOnline.GetProperty("notice").GetString());
        var looks = tray.Claude.Requests.Where(request => request.Method == "HEAD").ToList();
        Assert.Equal(2, looks.Count);
        Assert.All(looks, look => Assert.Equal("api.anthropic.com", look.Uri.Host));
        Assert.All(looks, look => Assert.False(look.Headers.ContainsKey("x-api-key")));
    }

    [Fact]
    public async Task A_Lookup_that_gets_through_ends_no_internet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.NoInternet = true;
        await NoticeForAsync(tray, "down");

        tray.Claude.NoInternet = false;
        await LookUpAsync(tray, "down");

        Assert.Equal(("none", false), await WindowsShowAsync(tray));
    }

    [Fact]
    public async Task A_connection_lost_in_the_middle_of_an_answer_is_not_no_internet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { BreakAfter = 120 });

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        Assert.Equal(("none", false), await WindowsShowAsync(tray));
    }

    /// <summary>Puts the app in one of the states that keep new Lookups from Claude: a stop, or no internet.</summary>
    private static async Task KeepFromClaudeAsync(TrayUnderTest tray, string state)
    {
        switch (state)
        {
            case "month-limit":
                await LookUpAsync(tray, "job", TwentyDollars);
                break;
            case "spend-limit":
                tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached);
                await NoticeForAsync(tray, "job");
                break;
            case "offline":
                tray.Claude.NoInternet = true;
                await NoticeForAsync(tray, "job");
                break;
        }
        Assert.Equal(state, (await WindowsShowAsync(tray)).Notice);
    }

    [Theory]
    [InlineData("month-limit")]
    [InlineData("spend-limit")]
    [InlineData("offline")]
    public async Task In_every_one_of_these_states_a_saved_Lookup_and_its_More_still_show_and_the_Notebook_opens(string state)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var saved = (await LookUpAsync(tray, "down"))[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(saved).ToListAsync();
        await KeepFromClaudeAsync(tray, state);
        var asked = tray.Claude.Requests.Count;

        var repeat = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var more = await tray.MoreAsync(saved).ToListAsync();
        var notebook = await tray.NotebookAsync();

        Assert.True(repeat[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(LinesIn(repeat), line => line.Label == "MEANING");
        Assert.True(repeat[^1].GetProperty("saved").GetBoolean());
        Assert.Contains(LinesIn(more), line => line.Label == "EXAMPLE");
        Assert.Contains(saved, NotebookTests.IdsIn(notebook));
        Assert.Equal(asked, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task The_stop_comes_before_Pause_and_Pause_before_no_internet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.NoInternet = true;
        await NoticeForAsync(tray, "down");
        tray.Server.Settings.Switches.Set(paused: true);
        var pausedWithoutInternet = await WindowsShowAsync(tray);

        tray.Server.Settings.Switches.Set(paused: false);
        tray.Claude.NoInternet = false;
        await LookUpAsync(tray, "down", TwentyDollars);
        tray.Server.Settings.Switches.Set(paused: true);

        Assert.Equal("paused", pausedWithoutInternet.Notice);
        Assert.Equal("month-limit", (await WindowsShowAsync(tray)).Notice);
    }

    [Fact]
    public async Task The_icon_and_the_windows_hear_when_a_stop_or_no_internet_begins_and_ends()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var told = 0;
        tray.Server.Access.Changed += () => Interlocked.Increment(ref told);

        await LookUpAsync(tray, "down");
        var nothingChanged = told;
        tray.Claude.NoInternet = true;
        await NoticeForAsync(tray, "offered");
        var offline = told;
        tray.Claude.NoInternet = false;
        await TryAgainAsync(tray);
        var online = told;
        await LookUpAsync(tray, "job", TenDollars);
        var reminder = told;

        Assert.Equal((0, 1, 2, 3), (nothingChanged, offline, online, reminder));
    }
}
