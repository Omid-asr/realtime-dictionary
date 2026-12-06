using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Translate: the Persian of a stretch of text the reader selected, streamed as it is written.
/// A Translation is not a Lookup: nothing is saved, but its call is in the ledger and counts
/// toward the month's cost, and it is asked of the model the reader chose.
/// </summary>
public class TranslationTests
{
    /// <summary>Two paragraphs the reader selected on the page "A job offer".</summary>
    private const string Selected =
        "Daniel had waited months for the call. They offered him the job, but he turned it down.\n\nNobody understood why.";

    private const string InPersian =
        "دنیل ماه‌ها منتظر آن تماس مانده بود. کار را به او پیشنهاد دادند، ولی او قبول نکرد.\n\nهیچ‌کس نفهمید چرا.";

    /// <summary>What the extension sends for a selection.</summary>
    private static object Selection(string text = Selected, string pageUrl = "https://example.com/stories/job-offer") => new
    {
        text,
        pageTitle = "A job offer | Example Stories",
        pageUrl,
        site = new Uri(pageUrl).Host,
        browser = "Chrome",
    };

    /// <summary>A text of this many words.</summary>
    private static string Words(int count) => string.Join(' ', Enumerable.Repeat("word", count));

    private static async Task<string?> NoticeForAsync(TrayUnderTest tray, object selection)
    {
        var notice = Assert.Single(await tray.TranslateAsync(selection).ToListAsync());
        Assert.Equal("notice", TypeOf(notice));
        return notice.GetProperty("kind").GetString();
    }

    [Fact]
    public async Task A_Translation_streams_a_start_the_Persian_in_pieces_and_an_end_that_is_not_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(InPersian);

        var events = await tray.TranslateAsync(Selection()).ToListAsync();

        Assert.Equal("start", TypeOf(events[0]));
        Assert.False(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal("Persian", events[0].GetProperty("language").GetString());
        var pieces = events.Skip(1).Take(events.Count - 2).ToList();
        Assert.True(pieces.Count > 1);
        Assert.All(pieces, piece => Assert.Equal(("line", "IN PERSIAN"), (TypeOf(piece), piece.GetProperty("label").GetString())));
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(events));
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.False(events[^1].GetProperty("saved").GetBoolean());
        Assert.False(events[^1].TryGetProperty("lookupId", out _));
    }

    [Fact]
    public async Task The_request_has_its_own_short_instructions_and_the_selected_text_as_it_is()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(InPersian);

        // As the page gives it: line ends as Windows writes them, and spaces around it.
        await tray.TranslateAsync(Selection("  " + Selected.Replace("\n", "\r\n") + "\r\n ")).ToListAsync();

        var body = Assert.Single(tray.Claude.Requests).Json;
        // The model the reader chose for Lookups, with its own setup; more room for a long text.
        Assert.Equal("claude-sonnet-5-5", body.GetProperty("model").GetString());
        Assert.Equal("low", body.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("adaptive", body.GetProperty("thinking").GetProperty("type").GetString());
        Assert.Equal("default", body.GetProperty("fallbacks").GetString());
        Assert.Equal(16000, body.GetProperty("max_tokens").GetInt32());

        // One block of instructions, too short to cache, and no Explanation Language: a Translation is always into Persian.
        var system = Assert.Single(body.GetProperty("system").EnumerateArray());
        var instructions = system.GetProperty("text").GetString()!;
        Assert.StartsWith("You translate into Persian for one reader", instructions);
        Assert.Contains("Translate the whole text, from its first word to its last, in its order. Add nothing and leave nothing out", instructions);
        Assert.EndsWith("Answer with the Persian translation only.\n", instructions);
        Assert.DoesNotContain("\r", instructions);
        Assert.False(system.TryGetProperty("cache_control", out _));

        Assert.Equal(
            "<page_title>A job offer | Example Stories</page_title>\n" +
            "<text>\n" + Selected + "\n</text>",
            ReadersTurn(tray, 0));
    }

    [Fact]
    public async Task Nothing_is_saved_and_the_call_is_in_the_ledger_with_its_cost()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(InPersian, new() { InputTokens = 400, CacheReadTokens = 0, OutputTokens = 900 });

        await tray.TranslateAsync(Selection()).ToListAsync();

        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(tray.Notebook.Rows("answer"));
        Assert.DoesNotContain(tray.Notebook.Rows("reading_source"), source => source["address"] is not null);
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("translate", "Anthropic", "claude-sonnet-5-5", "low", "done"),
            ((string)call["operation"]!, (string)call["company"]!, (string)call["model"]!, (string)call["effort"]!, (string)call["outcome"]!));
        // 400 x $2 + 900 x $10, per million = $0.0098
        Assert.Equal(9_800_000L, call["cost_nano_usd"]);
        Assert.Null(call["lookup_id"]);
    }

    [Fact]
    public async Task A_Translation_counts_toward_the_10_dollar_reminder_and_the_20_dollar_stop()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var announced = new ConcurrentQueue<Announcement>();
        tray.Server.Access.Announced += announced.Enqueue;

        tray.Claude.PlayBack(InPersian, new() { OutputTokens = 1_000_000 });
        await tray.TranslateAsync(Selection()).ToListAsync();
        Assert.Equal([Announcement.CostReminder], announced);

        tray.Claude.PlayBack(InPersian, new() { OutputTokens = 1_000_000 });
        await tray.TranslateAsync(Selection()).ToListAsync();
        var asked = tray.Claude.Requests.Count;

        Assert.Equal("month-limit", await NoticeForAsync(tray, Selection()));
        Assert.Equal(asked, tray.Claude.Requests.Count);
        Assert.Equal([Announcement.CostReminder, Announcement.MonthLimit], announced);
    }

    [Fact]
    public async Task Anthropics_spend_limit_and_no_internet_are_told_as_for_a_Lookup()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error",
            "You have reached your specified workspace API usage limits. You will regain access on 2027-01-01 at 00:00 UTC.");
        Assert.Equal("spend-limit", await NoticeForAsync(tray, Selection()));

        tray.Claude.NoInternet = true;
        Assert.Equal("offline", await NoticeForAsync(tray, Selection()));
    }

    [Fact]
    public async Task More_than_1500_words_gets_one_notice_and_no_call()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.Equal("too-long", await NoticeForAsync(tray, Selection(Words(1501))));
        // A text with few spaces is measured in characters: 15,000 at most.
        Assert.Equal("too-long", await NoticeForAsync(tray, Selection(new string('x', 15_001))));

        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task Exactly_1500_words_are_translated()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(InPersian);

        var events = await tray.TranslateAsync(Selection(Words(1500))).ToListAsync();

        Assert.Equal("end", TypeOf(events[^1]));
        Assert.Single(tray.Claude.Requests);
    }

    [Fact]
    public async Task Nothing_is_asked_while_paused_or_on_a_site_turned_off()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        tray.Server.Settings.Switches.Set(paused: true);
        Assert.Equal("paused", await NoticeForAsync(tray, Selection()));
        tray.Server.Settings.Switches.Set(paused: false);
        tray.Server.Settings.SitesOff.TurnOff("example.com");
        Assert.Equal("site-off", await NoticeForAsync(tray, Selection(pageUrl: "https://news.example.com/today")));

        Assert.Empty(tray.Claude.Requests);
    }

    [Fact]
    public async Task With_English_chosen_the_panel_speaks_English_and_the_Translation_is_still_into_Persian()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using (var changed = await tray.Window.PostAsJsonAsync("/app/api/settings", new { explanationLanguage = "English" }))
            changed.EnsureSuccessStatusCode();
        tray.Claude.PlayBack(InPersian);

        var events = await tray.TranslateAsync(Selection()).ToListAsync();

        Assert.Equal("English", events[0].GetProperty("language").GetString());
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(events));
        var system = Assert.Single(tray.Claude.Requests[0].Json.GetProperty("system").EnumerateArray());
        Assert.DoesNotContain("Explanation Language", system.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Closing_the_panel_lets_the_Translation_finish_so_its_whole_cost_is_in_the_ledger()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        // The fake holds back what follows the first sentence: it looks for the text before a colon.
        const string Held = "کار را به او پیشنهاد دادند";
        tray.Claude.PlayBack("دنیل ماه‌ها منتظر آن تماس مانده بود. " + Held + ": ولی او قبول نکرد.", out var rest, pauseBeforeLabel: Held,
            new() { InputTokens = 400, CacheReadTokens = 0, OutputTokens = 900 });
        using var panel = new CancellationTokenSource();

        await using (var reply = tray.TranslateAsync(Selection(), panel.Token).GetAsyncEnumerator())
        {
            while (await reply.MoveNextAsync() && TypeOf(reply.Current) != "line") { }
            // The reader closes the panel: the extension drops its request in the middle of the Translation.
            panel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { while (await reply.MoveNextAsync()) { } });
        }
        Assert.Empty(tray.Notebook.Rows("model_call"));

        rest.SetResult();

        await SavedLookupTests.Eventually(() => Assert.Single(tray.Notebook.Rows("model_call")));
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("translate", "done"), ((string)call["operation"]!, (string)call["outcome"]!));
        Assert.Equal(9_800_000L, call["cost_nano_usd"]);
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task A_Translation_that_reached_the_most_tokens_it_may_use_is_too_long_and_its_cost_is_counted()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(InPersian, new() { InputTokens = 400, CacheReadTokens = 0, OutputTokens = 16_000, StopReason = "max_tokens" });

        var events = await tray.TranslateAsync(Selection()).ToListAsync();

        // The pieces that came are followed by the notice, not by an end: the Translation lost its end.
        Assert.Equal("notice", TypeOf(events[^1]));
        Assert.Equal("too-long", events[^1].GetProperty("kind").GetString());
        Assert.DoesNotContain(events, e => TypeOf(e) == "end");
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal("translate", call["operation"]);
        // 400 x $2 + 16,000 x $10, per million
        Assert.Equal(160_800_000L, call["cost_nano_usd"]);
    }

    [Fact]
    public async Task Another_companys_model_cut_short_by_its_length_limit_is_too_long_as_well()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await OtherCompaniesTests.AddMiniAsync(tray);
        tray.Others.PlayBack(InPersian, new() { Model = OtherCompaniesTests.Mini, FinishReason = "length" });

        var events = await tray.TranslateAsync(Selection()).ToListAsync();

        Assert.Equal("too-long", events[^1].GetProperty("kind").GetString());
        Assert.Equal(("translate", "OpenAI"),
            ((string)tray.Notebook.Rows("model_call")[^1]["operation"]!, (string)tray.Notebook.Rows("model_call")[^1]["company"]!));
    }

    [Fact]
    public async Task A_model_from_another_company_translates_with_the_same_instructions()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await OtherCompaniesTests.AddMiniAsync(tray);
        tray.Others.PlayBack(InPersian, new() { Model = OtherCompaniesTests.Mini });

        var events = await tray.TranslateAsync(Selection()).ToListAsync();

        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(events));
        Assert.Empty(tray.Claude.Requests);
        var messages = tray.Others.Requests[^1].Json.GetProperty("messages");
        Assert.StartsWith("You translate into Persian for one reader", messages[0].GetProperty("content").GetString());
        Assert.EndsWith("Answer with the Persian translation only.\n", messages[0].GetProperty("content").GetString());
        Assert.StartsWith("<page_title>A job offer | Example Stories</page_title>\n<text>\n", messages[1].GetProperty("content").GetString());
        var call = tray.Notebook.Rows("model_call")[^1];
        Assert.Equal(("translate", "OpenAI"), ((string)call["operation"]!, (string)call["company"]!));
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Theory]
    [InlineData("text", "")]
    [InlineData("text", " \n ")]
    [InlineData("text", null)]
    [InlineData("pageUrl", "about:blank")]
    [InlineData("pageUrl", "")]
    [InlineData("browser", "Firefox")]
    [InlineData("browser", null)]
    public async Task A_request_without_text_or_without_where_it_was_read_is_refused(string field, string? value)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var request = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Selection()))!;
        request[field] = value;

        using var response = await tray.Extension.PostAsync("/translate",
            new StringContent(request.ToJsonString(), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(tray.Claude.Requests);
    }
}
