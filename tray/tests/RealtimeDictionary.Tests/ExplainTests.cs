using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

public class ExplainTests
{
    /// <summary>The reader Ctrl+clicked "down" in "They offered him the job, but he turned it down."</summary>
    private static readonly object TurnedDown = Sentences.TurnedDown();

    [Fact]
    public async Task Explain_streams_the_labelled_lines_of_the_Explanation_in_order()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TrayUnderTest.Recording("explain-turned-down-persian.txt"));

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        Assert.Equal("start", TypeOf(events[0]));
        Assert.False(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.Equal(
            [
                ("EXPRESSION", "turned it down — turn (something) down"),
                ("HIGHLIGHT", "turned | down"),
                ("PRONUNCIATION", "/ˌtɜːn ˈdaʊn/"),
                ("KIND", "phrasal verb"),
                ("MEANING", "پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع)."),
                ("EQUIVALENTS", "«رد کردن»، «قبول نکردن»"),
            ],
            LinesIn(events));
    }

    [Fact]
    public async Task The_Explanation_has_no_Persian_version_of_the_sentence_even_when_Claude_writes_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.TrimEnd() + "\nIN THIS SENTENCE: «شغل را به او پیشنهاد دادند، ولی او قبول نکرد.»\n");

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        // Rendering a whole sentence is a Translation, which the reader asks for by selecting text.
        Assert.Equal("EQUIVALENTS", LinesIn(events)[^1].Label);
        Assert.DoesNotContain(LinesIn(events), l => l.Label == "IN THIS SENTENCE");
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.DoesNotContain("IN THIS SENTENCE", (string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!);
    }

    [Fact]
    public async Task The_first_lines_arrive_before_Claude_has_finished_the_answer()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TrayUnderTest.Recording("explain-turned-down-persian.txt"), out var restOfAnswer, pauseBeforeLabel: "EQUIVALENTS");
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(20));

        var arrived = new List<JsonElement>();
        await using var reply = tray.ExplainAsync(TurnedDown, patience.Token).GetAsyncEnumerator();
        // Claude is now stuck before EQUIVALENTS. Everything before it must already come through.
        while (!LinesIn(arrived).Any(l => l.Label == "MEANING" && l.Text.EndsWith("قاطع).")))
        {
            Assert.True(await reply.MoveNextAsync(), "The reply ended before the meaning arrived.");
            arrived.Add(reply.Current);
        }
        Assert.DoesNotContain(arrived, e => TypeOf(e) == "end");
        Assert.DoesNotContain(LinesIn(arrived), l => l.Label == "EQUIVALENTS");

        restOfAnswer.SetResult();
        while (await reply.MoveNextAsync()) arrived.Add(reply.Current);
        Assert.Equal("end", TypeOf(arrived[^1]));
        Assert.Contains(LinesIn(arrived), l => l.Label == "EQUIVALENTS");
    }

    [Fact]
    public async Task Short_lines_arrive_whole_and_the_meaning_arrives_in_pieces()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TrayUnderTest.Recording("explain-turned-down-persian.txt"));

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        int EventsFor(string label) => events.Count(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == label);
        Assert.Equal(1, EventsFor("EXPRESSION"));
        Assert.Equal(1, EventsFor("HIGHLIGHT"));
        Assert.Equal(1, EventsFor("PRONUNCIATION"));
        Assert.Equal(1, EventsFor("KIND"));
        Assert.Equal(1, EventsFor("EQUIVALENTS"));
        Assert.True(EventsFor("MEANING") > 1);
    }

    [Fact]
    public async Task Lines_without_a_known_label_are_left_out()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(
            "Here is the answer you asked for.\n" +
            "EXPRESSION: down — down\n" +
            "HIGHLIGHT: down\n" +
            "Note: this one is easy.\n" +
            "PRONUNCIATION: /daʊn/\n" +
            "KIND: literal\n" +
            "MEANING: پایین.\n" +
            "\n" +
            "EQUIVALENTS: «پایین»\n" +
            "I hope this helps!");

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        // What is shown and what is saved are the same: the labelled lines only.
        Assert.Equal(
            [
                ("EXPRESSION", "down — down"), ("HIGHLIGHT", "down"), ("PRONUNCIATION", "/daʊn/"), ("KIND", "literal"),
                ("MEANING", "پایین."), ("EQUIVALENTS", "«پایین»"),
            ],
            LinesIn(events));
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.Equal(
            "EXPRESSION: down — down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: literal\n" +
            "MEANING: پایین.\nEQUIVALENTS: «پایین»",
            Assert.Single(tray.Notebook.Rows("answer"))["lines"]);
    }

    [Fact]
    public async Task The_request_to_Claude_is_the_setup_that_was_tested()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TrayUnderTest.Recording("explain-turned-down-persian.txt"));

        await tray.ExplainAsync(TurnedDown).ToListAsync();

        var sent = Assert.Single(tray.Claude.Requests);
        Assert.Equal("POST", sent.Method);
        Assert.Equal("https://api.anthropic.com/v1/messages", sent.Uri.ToString());
        Assert.Contains("server-side-fallback-2026-07-01", sent.Headers["anthropic-beta"]);
        Assert.Equal($"Bearer {TrayUnderTest.TestApiKey}", sent.Headers["Authorization"]);

        var body = sent.Json;
        Assert.Equal("claude-sonnet-5-5", body.GetProperty("model").GetString());
        Assert.Equal("low", body.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("adaptive", body.GetProperty("thinking").GetProperty("type").GetString());
        Assert.Equal("default", body.GetProperty("fallbacks").GetString());
        Assert.True(body.GetProperty("stream").GetBoolean());
        Assert.Equal(3000, body.GetProperty("max_tokens").GetInt32());

        // The fixed instructions are one cached block; the Explanation Language is a second, uncached one.
        var system = body.GetProperty("system");
        Assert.Equal(2, system.GetArrayLength());
        var instructions = system[0].GetProperty("text").GetString()!;
        Assert.StartsWith("You explain English to one reader: an advanced learner of English whose first language is Persian.", instructions);
        Assert.EndsWith("the last straw روی همان آخرین اتفاقی تأکید دارد که کار را تمام کرد.\n</example>\n", instructions);
        Assert.DoesNotContain("\r", instructions);
        // Nothing in them asks for the reader's whole sentence in Persian.
        Assert.DoesNotContain("IN THIS SENTENCE", instructions);
        Assert.Equal("ephemeral", system[0].GetProperty("cache_control").GetProperty("type").GetString());
        Assert.Equal("1h", system[0].GetProperty("cache_control").GetProperty("ttl").GetString());
        Assert.Equal("Explanation Language: Persian", system[1].GetProperty("text").GetString());
        Assert.False(system[1].TryGetProperty("cache_control", out _));

        // The user turn names the operation, repeats the language, and marks the pointed word.
        var message = Assert.Single(body.GetProperty("messages").EnumerateArray());
        Assert.Equal("user", message.GetProperty("role").GetString());
        Assert.Equal(
            "Operation: Explain\n" +
            "Explanation Language: Persian\n" +
            "<sentence>They offered him the job, but he turned it [[down]].</sentence>",
            message.GetProperty("content").GetString());
    }

    [Fact]
    public async Task An_answer_without_any_labelled_line_is_reported_as_failed()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack("I'm sorry, I can't help with that.");

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("notice", TypeOf(notice));
        Assert.Equal("failed", notice.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task A_request_Claude_cannot_serve_is_reported_as_failed()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(System.Net.HttpStatusCode.BadRequest, "invalid_request_error", "max_tokens: must be greater than 0");

        var events = await tray.ExplainAsync(TurnedDown).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("failed", notice.GetProperty("kind").GetString());
    }

    [Theory]
    [InlineData("""{"word":"down","wordStart":40,"sentence":"They offered him the job, but he turned it down."}""")]
    [InlineData("""{"word":"","wordStart":0,"sentence":"They offered him the job."}""")]
    [InlineData("""{"word":"down","wordStart":-1,"sentence":"down"}""")]
    [InlineData("""{"word":"down","wordStart":43}""")]
    [InlineData("""{"word":null,"wordStart":0,"sentence":"They offered him the job."}""")]
    [InlineData("""{"word":"down","wordStart":0,"sentence":null}""")]
    [InlineData("""null""")]
    [InlineData("""not json""")]
    public async Task A_request_that_does_not_point_at_a_word_in_its_sentence_is_refused(string body)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        // Everything else a Lookup needs is there: only the word and the sentence are wrong.
        if (body.StartsWith('{')) body = body[..^1] + ""","pageUrl":"https://example.com/a","browser":"Chrome","trigger":"ctrl-click"}""";

        using var response = await tray.Extension.PostAsync("/explain",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(tray.Claude.Requests);
    }

    [Theory]
    [InlineData("pageUrl", "")]                               // no page: nothing to save the Lookup under
    [InlineData("pageUrl", "about:blank")]
    [InlineData("pageUrl", "file:///C:/book.html")]
    [InlineData("pageUrl", "/stories/job-offer")]
    [InlineData("browser", "Firefox")]
    [InlineData("browser", null)]
    [InlineData("trigger", "hover")]
    [InlineData("trigger", null)]
    public async Task A_request_that_does_not_say_where_and_how_the_word_was_read_is_refused(string field, string? value)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var request = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(TurnedDown))!;
        request[field] = value;

        using var response = await tray.Extension.PostAsync("/explain",
            new StringContent(request.ToJsonString(), System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(tray.Claude.Requests);
    }

}
