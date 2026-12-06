using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

public class SavedLookupTests
{
    [Fact]
    public async Task A_Lookup_that_gets_an_Explanation_is_saved_with_everything_needed_to_review_and_re_run_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var end = events[^1];
        Assert.Equal("end", TypeOf(end));
        Assert.True(end.GetProperty("saved").GetBoolean());

        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(end.GetProperty("lookupId").GetString(), lookup["id"]);
        Assert.Equal("down", lookup["pointed_word"]);
        Assert.Equal(43L, lookup["pointed_word_start"]);
        Assert.Equal("turned it down", lookup["expression"]);
        Assert.Equal("turn (something) down", lookup["dictionary_form"]);
        Assert.Equal("turned | down", lookup["highlight"]);
        Assert.Equal("[[33,6],[43,4]]", lookup["highlight_spans"]);
        Assert.Equal(TurnedDownSentence, lookup["sentence"]);
        Assert.Equal(
            "Operation: Explain\n" +
            "Explanation Language: Persian\n" +
            "<sentence>They offered him the job, but he turned it [[down]].</sentence>",
            lookup["sent_text"]);
        Assert.Equal("Chrome", lookup["reading_app"]);
        Assert.Equal("ctrl-click", lookup["started_by"]);
        Assert.Equal("Persian", lookup["explanation_language"]);
        Assert.Equal(0L, lookup["flagged"]);
        Assert.Null(lookup["flag_note"]);
        Assert.Equal(0L, lookup["sent_to_anki"]);

        var answer = Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(lookup["id"], answer["lookup_id"]);
        Assert.Equal(1L, answer["position"]);
        Assert.Equal(TurnedDownAnswer.ReplaceLineEndings("\n").Trim(), answer["lines"]);
        Assert.Equal("claude-sonnet-5-5", answer["model"]);
        Assert.Equal("low", answer["effort"]);
        Assert.Equal("v4", answer["prompt_version"]);
        Assert.Equal(0L, answer["rejected"]);
    }

    [Theory]
    [InlineData("double-click")]
    [InlineData("dictionary-mode")]
    public async Task A_Lookup_started_by_a_double_click_or_in_Dictionary_Mode_is_saved_with_what_started_it(string trigger)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown(trigger: trigger)).ToListAsync();

        Assert.Equal(trigger, Assert.Single(tray.Notebook.Rows("lookup"))["started_by"]);
    }

    [Fact]
    public async Task The_Lookup_belongs_to_a_Reading_Source_named_by_the_page_title_with_its_website()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown(
            pageTitle: "A job offer | Example Stories",
            pageUrl: "https://example.com/stories/job-offer?id=7&utm_source=newsletter&fbclid=abc#chapter-2")).ToListAsync();

        var page = tray.Notebook.Rows("reading_source").Single(source => source["address"] is not null);
        Assert.Equal("A job offer | Example Stories", page["name"]);
        Assert.Equal("example.com", page["website"]);
        // The page's identity: its address without the part after "#" and without tracking parameters.
        Assert.Equal("https://example.com/stories/job-offer?id=7", page["address"]);
        Assert.Equal(page["id"], Assert.Single(tray.Notebook.Rows("lookup"))["reading_source_id"]);
    }

    [Fact]
    public async Task A_second_Lookup_on_the_same_page_joins_the_same_Reading_Source()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        tray.Claude.PlayBack(AnswerFor("offered", "offer", "offered"));
        tray.Claude.PlayBack(AnswerFor("job", "job", "job"));

        await tray.ExplainAsync(TurnedDown("down", pageUrl: "https://example.com/stories/job-offer")).ToListAsync();
        await tray.ExplainAsync(TurnedDown("offered", pageUrl: "https://example.com/stories/job-offer?utm_medium=email#end")).ToListAsync();
        await tray.ExplainAsync(TurnedDown("job", pageUrl: "https://example.com/stories/another-story")).ToListAsync();

        var lookups = tray.Notebook.Rows("lookup");
        Assert.Equal(3, lookups.Count);
        Assert.Equal(lookups[0]["reading_source_id"], lookups[1]["reading_source_id"]);
        Assert.NotEqual(lookups[0]["reading_source_id"], lookups[2]["reading_source_id"]);
        Assert.Equal(2, tray.Notebook.Rows("reading_source").Count(source => source["address"] is not null));
    }

    [Fact]
    public async Task A_page_without_a_title_is_named_by_its_address()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown(pageTitle: "  ", pageUrl: "https://example.com/stories/job-offer#top")).ToListAsync();

        var page = tray.Notebook.Rows("reading_source").Single(source => source["address"] is not null);
        Assert.Equal("https://example.com/stories/job-offer", page["name"]);
    }

    [Fact]
    public async Task General_exists_from_the_start_with_its_fixed_id_and_no_web_Lookup_goes_there()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        var general = Assert.Single(tray.Notebook.Rows("reading_source"));
        Assert.Equal("00000000-0000-7000-8000-000000000001", general["id"]);
        Assert.Equal("General", general["name"]);

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.NotEqual(general["id"], Assert.Single(tray.Notebook.Rows("lookup"))["reading_source_id"]);
    }

    [Fact]
    public async Task Every_record_is_ready_for_syncing_and_accounts()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        tray.Clock.Now = new DateTimeOffset(2026, 12, 5, 21, 15, 30, 250, TimeSpan.FromHours(3.5));   // 17:45:30.250 UTC

        var first = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await tray.ExplainAsync(TurnedDown()).ToListAsync();   // a repeat
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(first[^1].GetProperty("lookupId").GetString()!).ToListAsync();

        var device = Assert.Single(tray.Notebook.Rows("this_device"))["id"];
        var tables = new[] { "reading_source", "lookup", "answer", "more", "repeat", "model_call" };
        // The settings table is checked in MainWindowTests, the Known marks in NotebookTests and the sites turned off in SitesOffTests.
        Assert.Equal([.. tables.Append("this_device").Append("setting").Append("known").Append("site_off").Order()], tray.Notebook.Tables());
        foreach (var table in tables)
        {
            var rows = tray.Notebook.Rows(table).Where(row => (string)row["id"]! != "00000000-0000-7000-8000-000000000001").ToList();
            Assert.NotEmpty(rows);
            foreach (var row in rows)
            {
                // An id made on this device that begins with the time it was made (UUIDv7).
                var id = Guid.Parse((string)row["id"]!);
                Assert.Equal(7, id.Version);
                Assert.Equal("01a2474f-9f8a", ((string)row["id"]!)[..13]);   // 2026-12-05T17:45:30.250Z in milliseconds
                Assert.Equal("2026-12-05T17:45:30.250Z", row["created_at"]);
                Assert.Equal("2026-12-05T17:45:30.250Z", row["changed_at"]);
                Assert.Equal(device, row["device_id"]);
                Assert.Equal(0L, row["deleted"]);
                Assert.Null(row["owner_id"]);
            }
        }
    }

    [Fact]
    public async Task The_Notebook_is_still_there_after_the_app_restarts()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var first = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var device = Assert.Single(tray.Notebook.Rows("this_device"))["id"];

        await tray.RestartAsync();

        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(first[^1].GetProperty("lookupId").GetString(), again[^1].GetProperty("lookupId").GetString());
        Assert.Equal(device, Assert.Single(tray.Notebook.Rows("this_device"))["id"]);
        Assert.Single(tray.Notebook.Rows("reading_source"), source => (string)source["name"]! == "General");
    }

    [Fact]
    public async Task A_Lookup_whose_answer_fails_is_not_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new() { BreakAfter = 120 });   // the connection breaks inside MEANING

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("notice", TypeOf(events[^1]));
        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(tray.Notebook.Rows("answer"));
        Assert.DoesNotContain(tray.Notebook.Rows("reading_source"), source => source["address"] is not null);
    }

    [Fact]
    public async Task An_answer_that_lacks_a_line_of_the_Explanation_is_not_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var withoutTheLastLine = string.Join("\n", TurnedDownAnswer.ReplaceLineEndings("\n").Trim().Split('\n')[..^1]);
        tray.Claude.PlayBack(withoutTheLastLine);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("notice", TypeOf(events[^1]));
        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task Closing_the_panel_before_the_answer_finishes_still_saves_the_Lookup()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, out var restOfAnswer, pauseBeforeLabel: "EQUIVALENTS");
        using var panel = new CancellationTokenSource();

        await using (var reply = tray.ExplainAsync(TurnedDown(), panel.Token).GetAsyncEnumerator())
        {
            while (await reply.MoveNextAsync() && TypeOf(reply.Current) != "line") { }
            // The reader closes the panel: the extension drops its request in the middle of the answer.
            panel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { while (await reply.MoveNextAsync()) { } });
        }
        Assert.Empty(tray.Notebook.Rows("lookup"));

        restOfAnswer.SetResult();

        await Eventually(() => Assert.Single(tray.Notebook.Rows("lookup")));
        Assert.Equal(TurnedDownAnswer.ReplaceLineEndings("\n").Trim(), Assert.Single(tray.Notebook.Rows("answer"))["lines"]);
        Assert.Single(tray.Notebook.Rows("model_call"));
    }

    /// <summary>Waits until the app, working on its own, has got so far.</summary>
    internal static async Task Eventually(Action check)
    {
        for (var tries = 0; ; tries++)
        {
            try
            {
                check();
                return;
            }
            catch (Xunit.Sdk.XunitException) when (tries < 100)
            {
                await Task.Delay(50);
            }
        }
    }
}
