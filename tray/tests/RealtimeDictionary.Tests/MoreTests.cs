using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// More: the reader clicked «مثال و توضیح بیشتر» under a saved Lookup. One Example with
/// its Persian version comes back, and Details only when the model wrote them.
/// </summary>
public class MoreTests
{
    private const string Example = "She applied for the loan twice, but the bank [[turned]] her [[down]] both times.";
    private const string ExampleAsShown = "She applied for the loan twice, but the bank turned her down both times.";
    private const string ExampleInPersian = "«دو بار درخواست وام داد، ولی بانک هر دو بار درخواستش را رد کرد.»";

    /// <summary>A More answer in the shape the instructions ask for.</summary>
    private const string MoreAnswer = $"EXAMPLE: {Example}\nTRANSLATION: {ExampleInPersian}\n";

    /// <summary>A tray app with "turned it down" looked up and saved.</summary>
    private static async Task<(TrayUnderTest Tray, string LookupId)> WithASavedLookupAsync()
    {
        var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        return (tray, events[^1].GetProperty("lookupId").GetString()!);
    }

    [Fact]
    public async Task More_streams_one_Example_and_its_Persian_version()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal("start", TypeOf(events[0]));
        Assert.False(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal([("EXAMPLE", ExampleAsShown), ("TRANSLATION", ExampleInPersian)], LinesIn(events));
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(lookupId, events[^1].GetProperty("lookupId").GetString());
    }

    [Fact]
    public async Task The_Example_says_where_the_Expression_is_in_it()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        // One event, whole: the marks are taken out and given as places, like the HIGHLIGHT words.
        var example = Assert.Single(events, e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == "EXAMPLE");
        Assert.Equal(ExampleAsShown, example.GetProperty("text").GetString());
        Assert.Equal("[[45,6],[56,4]]", example.GetProperty("spans").GetRawText());
        Assert.Equal("turned", ExampleAsShown.Substring(45, 6));
        Assert.Equal("down", ExampleAsShown.Substring(56, 4));
        var translation = events.First(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == "TRANSLATION");
        Assert.False(translation.TryGetProperty("spans", out var none), none.ToString());
    }

    [Fact]
    public async Task Details_come_only_when_the_model_wrote_them()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer +
            "DIFFERENCE: «دست رد به سینه‌ی کسی زدن» تندتر است.\n" +
            "Some remark the instructions never asked for.\n" +
            "WATCH OUT: با turn down به معنی «کم کردن صدا» اشتباه نشود.\n");

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal(
            [
                ("EXAMPLE", ExampleAsShown),
                ("TRANSLATION", ExampleInPersian),
                ("DIFFERENCE", "«دست رد به سینه‌ی کسی زدن» تندتر است."),
                ("WATCH OUT", "با turn down به معنی «کم کردن صدا» اشتباه نشود."),
            ],
            LinesIn(events));
    }

    [Fact]
    public async Task A_Details_line_that_belongs_to_English_answers_is_left_out_of_a_Persian_one()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer +
            "DETAIL: The phrase is polite but final.\n" +
            "WATCH OUT: با turn down به معنی «کم کردن صدا» اشتباه نشود.\n");

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal(
            [
                ("EXAMPLE", ExampleAsShown),
                ("TRANSLATION", ExampleInPersian),
                ("WATCH OUT", "با turn down به معنی «کم کردن صدا» اشتباه نشود."),
            ],
            LinesIn(events));
        Assert.DoesNotContain("DETAIL", (string)Assert.Single(tray.Notebook.Rows("more"))["lines"]!);
    }

    [Fact]
    public async Task The_More_request_is_the_one_that_was_tested_and_ends_with_the_reminder()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);

        await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        var explain = tray.Claude.Requests[0].Json;
        var more = tray.Claude.Requests[1].Json;

        // The same model, setup and instructions as Explain, so the cached instructions are used again.
        foreach (var same in new[] { "model", "max_tokens", "thinking", "output_config", "fallbacks", "system", "stream" })
            Assert.Equal(explain.GetProperty(same).GetRawText(), more.GetProperty(same).GetRawText());
        Assert.Contains("server-side-fallback-2026-07-01", tray.Claude.Requests[1].Headers["anthropic-beta"]);

        var message = Assert.Single(more.GetProperty("messages").EnumerateArray());
        Assert.Equal(
            "Operation: More\n" +
            "Explanation Language: Persian\n" +
            "<sentence>They offered him the job, but he turned it [[down]].</sentence>\n" +
            "<explanation>\n" +
            TurnedDownAnswer.ReplaceLineEndings("\n").Trim() + "\n" +
            "</explanation>\n" +
            "Write EXAMPLE and TRANSLATION. Add DIFFERENCE or WATCH OUT only if one of the cases listed for it applies; otherwise stop after TRANSLATION.",
            message.GetProperty("content").GetString());

        // Explain gets no reminder.
        Assert.EndsWith("</sentence>", explain.GetProperty("messages")[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task More_is_saved_with_the_Lookup_as_the_model_wrote_it()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);

        await tray.MoreAsync(lookupId).ToListAsync();

        var more = Assert.Single(tray.Notebook.Rows("more"));
        Assert.Equal(lookupId, more["lookup_id"]);
        Assert.Equal(Assert.Single(tray.Notebook.Rows("answer"))["id"], more["answer_id"]);
        Assert.Equal($"EXAMPLE: {Example}\nTRANSLATION: {ExampleInPersian}", more["lines"]);
        Assert.Equal("v4", more["prompt_version"]);
        Assert.Equal("claude-sonnet-5-5", more["model"]);
        Assert.Equal("low", more["effort"]);
        Assert.Equal(0L, more["deleted"]);
        Assert.Equal(more["created_at"], more["changed_at"]);
        Assert.NotNull(more["device_id"]);
    }

    [Fact]
    public async Task A_More_call_has_its_own_ledger_row_and_cost()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer, new() { InputTokens = 180, CacheReadTokens = 5675, OutputTokens = 90 });

        await tray.MoreAsync(lookupId).ToListAsync();

        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(["explain", "more"], calls.Select(call => call["operation"]));
        Assert.Equal(lookupId, calls[1]["lookup_id"]);
        Assert.Equal("done", calls[1]["outcome"]);
        // 180 x $2 + 5675 x $0.10 + 90 x $10, per million = $0.0018275
        Assert.Equal(1_827_500L, calls[1]["cost_nano_usd"]);
    }

    [Fact]
    public async Task A_saved_More_is_shown_again_free()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);
        var first = await tray.MoreAsync(lookupId).ToListAsync();

        var again = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);   // Explain and the first More
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(LinesIn(first), LinesIn(again));
        // A saved More arrives whole, a line at a time, with the Expression's places in the Example.
        Assert.Equal(2, again.Count(e => TypeOf(e) == "line"));
        Assert.Equal("[[45,6],[56,4]]", again[1].GetProperty("spans").GetRawText());
        Assert.True(again[^1].GetProperty("saved").GetBoolean());
        Assert.Single(tray.Notebook.Rows("more"));
        Assert.Equal(2, tray.Notebook.Rows("model_call").Count);
    }

    [Fact]
    public async Task A_repeat_of_the_Lookup_shows_its_saved_More_with_the_Explanation()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer);
        await tray.MoreAsync(lookupId).ToListAsync();
        await tray.RestartAsync();

        var again = await tray.ExplainAsync(TurnedDown("turned")).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(
            ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS", "EXAMPLE", "TRANSLATION"],
            LinesIn(again).Select(line => line.Label));
        var example = again.Single(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == "EXAMPLE");
        Assert.Equal(ExampleAsShown, example.GetProperty("text").GetString());
        Assert.Equal("[[45,6],[56,4]]", example.GetProperty("spans").GetRawText());
        Assert.Equal("end", TypeOf(again[^1]));
    }

    [Fact]
    public async Task Two_clicks_at_once_make_one_model_call()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(MoreAnswer, out var restOfAnswer, pauseBeforeLabel: "TRANSLATION");

        // The first click's answer is on its way, stopped after the Example, when the second click arrives.
        await using var first = tray.MoreAsync(lookupId).GetAsyncEnumerator();
        var firstEvents = new List<JsonElement>();
        while (!firstEvents.Exists(e => TypeOf(e) == "line"))
        {
            Assert.True(await first.MoveNextAsync());
            firstEvents.Add(first.Current);
        }
        await using var second = tray.MoreAsync(lookupId).GetAsyncEnumerator();
        Assert.True(await second.MoveNextAsync());
        var secondEvents = new List<JsonElement> { second.Current };
        restOfAnswer.SetResult();
        while (await first.MoveNextAsync()) firstEvents.Add(first.Current);
        while (await second.MoveNextAsync()) secondEvents.Add(second.Current);

        Assert.False(secondEvents[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(firstEvents.Select(e => e.GetRawText()), secondEvents.Select(e => e.GetRawText()));
        Assert.Equal("end", TypeOf(secondEvents[^1]));
        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.Single(tray.Notebook.Rows("more"));
    }

    [Theory]
    [InlineData("TRANSLATION: «فقط ترجمه، بدون مثال.»")]                       // no Example
    [InlineData("EXAMPLE: The bank [[turned]] her [[down]] both times.")]      // Persian, but no Persian version
    [InlineData("I'm sorry, I can't help with that.")]
    public async Task An_answer_that_is_not_an_Example_with_its_Persian_version_is_reported_as_failed_and_not_saved(string answer)
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(answer);

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal("notice", TypeOf(events[^1]));
        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("more"));
        // The call was made, so it is in the ledger; and the next click asks again.
        Assert.Equal(["explain", "more"], tray.Notebook.Rows("model_call").Select(call => call["operation"]));
        tray.Claude.PlayBack(MoreAnswer);
        Assert.Equal("end", TypeOf((await tray.MoreAsync(lookupId).ToListAsync())[^1]));
    }

    [Fact]
    public async Task When_the_model_writes_its_More_answer_twice_the_later_one_is_shown_and_saved()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        var second = "EXAMPLE: The council [[turned down]] the plan.\nTRANSLATION: «شورا طرح را رد کرد.»";
        tray.Claude.PlayBack(MoreAnswer + second);

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Single(events, e => TypeOf(e) == "restart");
        Assert.Equal([("EXAMPLE", "The council turned down the plan."), ("TRANSLATION", "«شورا طرح را رد کرد.»")], LinesIn(events));
        Assert.Equal(second, Assert.Single(tray.Notebook.Rows("more"))["lines"]);
    }

    [Fact]
    public async Task More_without_an_API_key_says_so_and_calls_nobody()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        File.Delete(Path.Combine(tray.DataFolder, "api-key.bin"));

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("key-missing", notice.GetProperty("kind").GetString());
        Assert.Single(tray.Claude.Requests);
    }

    [Theory]
    [InlineData("""{"lookupId":"01a2474f-9f8a-7b3c-8d4e-5f6071829304"}""", HttpStatusCode.NotFound)]   // no such Lookup
    [InlineData("""{"lookupId":"not an id"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"lookupId":null}""", HttpStatusCode.BadRequest)]
    [InlineData("""{}""", HttpStatusCode.BadRequest)]
    [InlineData("""not json""", HttpStatusCode.BadRequest)]
    public async Task More_for_something_that_is_not_a_saved_Lookup_is_refused(string body, HttpStatusCode expected)
    {
        var (tray, _) = await WithASavedLookupAsync();
        await using var __ = tray;

        using var response = await tray.Extension.PostAsync("/more",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
        Assert.Single(tray.Claude.Requests);
    }

    [Fact]
    public async Task More_answers_only_the_extension()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        using var webPage = tray.CallerFrom("https://example.com");

        using var response = await webPage.PostAsync("/more", JsonContent.Create(new { lookupId }));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(tray.Claude.Requests);
    }

    [Fact]
    public async Task A_Notebook_made_before_More_existed_gets_its_place_for_More_and_keeps_its_Lookups()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        await tray.StopAsync();
        // The file as the app of 5 December 2026 left it: version 1, without the "more" table.
        using (var file = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = tray.Notebook.Path, Pooling = false }.ToString()))
        {
            file.Open();
            using var back = file.CreateCommand();
            back.CommandText = $"{NotebookFile.BackToVersion6} DROP TABLE site_off; DROP TABLE known; DROP TABLE setting; ALTER TABLE lookup DROP COLUMN shown_part; DROP TABLE more; PRAGMA user_version = 1;";
            back.ExecuteNonQuery();
        }
        await tray.StartAgainAsync();
        tray.Claude.PlayBack(MoreAnswer);

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.Equal("end", TypeOf(events[^1]));
        Assert.Single(tray.Notebook.Rows("more"));
        Assert.Equal(lookupId, Assert.Single(tray.Notebook.Rows("lookup"))["id"]);
        Assert.Single(tray.Notebook.Rows("answer"));
    }
}
