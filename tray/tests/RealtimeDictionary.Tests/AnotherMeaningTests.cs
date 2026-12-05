using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Another meaning: the reader clicked «این معنی نیست؟» under a saved Lookup. The answer
/// on show is marked rejected, and the next most likely reading comes back in its place,
/// or one line saying the sentence allows no other.
/// </summary>
public class AnotherMeaningTests
{
    /// <summary>The first answer, as it is saved and as it is sent back to the model.</summary>
    private static string FirstAnswer => TurnedDownAnswer.ReplaceLineEndings("\n").Trim();

    /// <summary>Another reading of "down" in "he turned it down": a smaller Expression.</summary>
    private const string OtherReading =
        "EXPRESSION: down — down\n" +
        "HIGHLIGHT: down\n" +
        "PRONUNCIATION: /daʊn/\n" +
        "KIND: word\n" +
        "MEANING: به سمتِ پایین.\n" +
        "EQUIVALENTS: «پایین»";

    private const string NoOtherReading = "NO OTHER READING: در این جمله فقط همین معنی ممکن است.";

    /// <summary>A tray app with "turned it down" looked up and saved.</summary>
    private static async Task<(TrayUnderTest Tray, string LookupId)> WithASavedLookupAsync()
    {
        var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        return (tray, events[^1].GetProperty("lookupId").GetString()!);
    }

    private static string ReadersTurn(TrayUnderTest tray, int request) =>
        Assert.Single(tray.Claude.Requests[request].Json.GetProperty("messages").EnumerateArray()).GetProperty("content").GetString()!;

    [Fact]
    public async Task Another_meaning_streams_a_new_Explanation_for_the_same_Lookup()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading);

        var events = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal("start", TypeOf(events[0]));
        Assert.False(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(
            [
                ("EXPRESSION", "down — down"),
                ("HIGHLIGHT", "down"),
                ("PRONUNCIATION", "/daʊn/"),
                ("KIND", "word"),
                ("MEANING", "به سمتِ پایین."),
                ("EQUIVALENTS", "«پایین»"),
            ],
            LinesIn(events));
        // The lines carry what the lines of a first view carry: where to light up, and the kind in Persian.
        var highlight = events.First(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == "HIGHLIGHT");
        Assert.Equal("[[43,4]]", highlight.GetProperty("spans").GetRawText());
        var kind = events.First(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == "KIND");
        Assert.Equal("کلمه", kind.GetProperty("shown").GetString());
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(lookupId, events[^1].GetProperty("lookupId").GetString());
    }

    [Fact]
    public async Task The_request_is_the_one_that_was_tested_with_the_rejected_answer_inside_it()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading);

        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        var explain = tray.Claude.Requests[0].Json;
        var another = tray.Claude.Requests[1].Json;
        // The same model, setup and instructions as Explain, so the cached instructions are used again.
        foreach (var same in new[] { "model", "max_tokens", "thinking", "output_config", "fallbacks", "system", "stream" })
            Assert.Equal(explain.GetProperty(same).GetRawText(), another.GetProperty(same).GetRawText());
        Assert.Equal(
            "Operation: Another meaning\n" +
            "Explanation Language: Persian\n" +
            "<sentence>They offered him the job, but he turned it [[down]].</sentence>\n" +
            "<rejected>\n" +
            FirstAnswer + "\n" +
            "</rejected>",
            ReadersTurn(tray, 1));
    }

    [Fact]
    public async Task The_first_answer_is_kept_and_marked_rejected_and_the_new_one_is_the_Lookups_answer_now()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading);
        tray.Clock.Now += TimeSpan.FromMinutes(1);

        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        var answers = tray.Notebook.Rows("answer");
        Assert.Equal(2, answers.Count);
        Assert.All(answers, answer => Assert.Equal(lookupId, answer["lookup_id"]));
        Assert.Equal((1L, 1L, FirstAnswer), (answers[0]["position"], answers[0]["rejected"], answers[0]["lines"]));
        Assert.NotEqual(answers[0]["created_at"], answers[0]["changed_at"]);   // the mark is a change to the record
        Assert.Equal((2L, 0L, OtherReading), (answers[1]["position"], answers[1]["rejected"], answers[1]["lines"]));
        Assert.Equal(("v3", "claude-sonnet-5-5", "low"), (answers[1]["prompt_version"], answers[1]["model"], answers[1]["effort"]));

        // The Lookup stays one Lookup, and names the Expression of the answer on show.
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(lookupId, lookup["id"]);
        Assert.Equal("down", lookup["expression"]);
        Assert.Equal("down", lookup["dictionary_form"]);
        Assert.Equal("down", lookup["highlight"]);
        Assert.Equal("[[43,4]]", lookup["highlight_spans"]);
        Assert.Equal("down", lookup["pointed_word"]);
        Assert.NotEqual(lookup["created_at"], lookup["changed_at"]);
    }

    [Fact]
    public async Task A_repeat_of_the_Lookup_shows_the_answer_that_was_not_rejected()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading);
        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(("EXPRESSION", "down — down"), LinesIn(again)[0]);
        Assert.Equal(("MEANING", "به سمتِ پایین."), LinesIn(again)[4]);
        Assert.Equal(lookupId, again[^1].GetProperty("lookupId").GetString());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task Every_click_is_a_new_model_call_that_names_all_the_answers_rejected_so_far()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading);
        tray.Claude.PlayBack(AnswerFor("turned", "turn", "turned"));

        await tray.AnotherMeaningAsync(lookupId).ToListAsync();
        var second = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal(3, tray.Claude.Requests.Count);
        Assert.False(second[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(
            "Operation: Another meaning\n" +
            "Explanation Language: Persian\n" +
            "<sentence>They offered him the job, but he turned it [[down]].</sentence>\n" +
            "<rejected>\n" +
            FirstAnswer + "\n" +
            "\n" +
            OtherReading + "\n" +
            "</rejected>",
            ReadersTurn(tray, 2));
        Assert.Equal([(1L, 1L), (2L, 1L), (3L, 0L)], tray.Notebook.Rows("answer").Select(a => ((long)a["position"]!, (long)a["rejected"]!)));
    }

    [Fact]
    public async Task An_Another_meaning_call_has_its_own_ledger_row_and_cost()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading, new() { InputTokens = 180, CacheReadTokens = 5675, OutputTokens = 90 });

        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(["explain", "another-meaning"], calls.Select(call => call["operation"]));
        Assert.Equal(lookupId, calls[1]["lookup_id"]);
        Assert.Equal("done", calls[1]["outcome"]);
        // 180 x $2 + 5675 x $0.10 + 90 x $10, per million = $0.0018275
        Assert.Equal(1_827_500L, calls[1]["cost_nano_usd"]);
    }

    [Fact]
    public async Task When_the_sentence_allows_no_other_reading_the_reply_is_that_one_line()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(NoOtherReading);

        var events = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal(["start", "line", "end"], events.Select(TypeOf));
        Assert.Equal("NO OTHER READING", events[1].GetProperty("label").GetString());
        Assert.Equal("در این جمله فقط همین معنی ممکن است.", events[1].GetProperty("text").GetString());
        Assert.Equal(lookupId, events[2].GetProperty("lookupId").GetString());

        // The click is the reader's judgement: the answer stays marked rejected, and no answer takes its place.
        var answer = Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(1L, answer["rejected"]);
        Assert.Equal("turned it down", Assert.Single(tray.Notebook.Rows("lookup"))["expression"]);
        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(["explain", "another-meaning"], calls.Select(call => call["operation"]));
        Assert.Equal((lookupId, "done"), (calls[1]["lookup_id"], calls[1]["outcome"]));
    }

    [Fact]
    public async Task A_Lookup_whose_every_answer_is_rejected_still_shows_its_last_one_free()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(NoOtherReading);
        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        // The reader looks the word up again later.
        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.Contains(("EXPRESSION", "turned it down — turn (something) down"), LinesIn(again));
        Assert.Equal(lookupId, again[^1].GetProperty("lookupId").GetString());
        Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal([(1L, 1L)], tray.Notebook.Rows("answer").Select(a => ((long)a["position"]!, (long)a["rejected"]!)));
        Assert.Single(tray.Notebook.Rows("repeat"));

        // And its Example can still be asked for.
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        var more = await tray.MoreAsync(lookupId).ToListAsync();
        Assert.Contains(("TRANSLATION", "«بانک درخواستش را رد کرد.»"), LinesIn(more));
        Assert.Contains("<explanation>\n" + FirstAnswer + "\n</explanation>", ReadersTurn(tray, 2));
    }

    [Fact]
    public async Task While_another_meaning_is_being_written_a_repeat_of_the_Lookup_is_still_free()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading, out var restOfAnswer, pauseBeforeLabel: "MEANING");
        await using var another = tray.AnotherMeaningAsync(lookupId).GetAsyncEnumerator();
        do Assert.True(await another.MoveNextAsync());
        while (TypeOf(another.Current) != "line");

        var meanwhile = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(meanwhile[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(("EXPRESSION", "turned it down — turn (something) down"), LinesIn(meanwhile));
        Assert.Equal(2, tray.Claude.Requests.Count);
        restOfAnswer.SetResult();
        while (await another.MoveNextAsync()) { }
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task A_word_that_only_the_rejected_answer_covered_is_not_a_repeat_of_the_new_one()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        // "turned" is a word of "turned it down": a repeat of that Lookup.
        var before = await tray.ExplainAsync(TurnedDown(word: "turned")).ToListAsync();
        Assert.True(before[0].GetProperty("repeat").GetBoolean());
        tray.Clock.Now += TimeSpan.FromMinutes(2);
        tray.Claude.PlayBack(OtherReading);
        await tray.AnotherMeaningAsync(lookupId).ToListAsync();
        tray.Claude.PlayBack(AnswerFor("turned", "turn", "turned"));

        // The Lookup is about "down" alone now.
        var after = await tray.ExplainAsync(TurnedDown(word: "turned")).ToListAsync();

        Assert.False(after[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(("EXPRESSION", "turned — turn"), LinesIn(after));
        Assert.Equal(3, tray.Claude.Requests.Count);
        Assert.Equal(2, tray.Notebook.Rows("lookup").Count);

        // "down" itself is still a repeat of the first Lookup, with its new answer.
        var down = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.True(down[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(("EXPRESSION", "down — down"), LinesIn(down));
    }

    [Theory]
    [InlineData("EXPRESSION: down — down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: word\nMEANING: به سمتِ پایین.")]   // no EQUIVALENTS
    [InlineData("I'm sorry, I can't help with that.")]
    public async Task An_answer_that_is_neither_is_reported_as_failed_and_the_next_click_asks_again(string answer)
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(answer);

        var events = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal("notice", TypeOf(events[^1]));
        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        var only = Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(1L, only["rejected"]);   // the reader did reject it
        Assert.Equal(["explain", "another-meaning"], tray.Notebook.Rows("model_call").Select(call => call["operation"]));

        tray.Claude.PlayBack(OtherReading);
        var retry = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal("end", TypeOf(retry[^1]));
        Assert.EndsWith("<rejected>\n" + FirstAnswer + "\n</rejected>", ReadersTurn(tray, 2));
        Assert.Equal([(1L, 1L), (2L, 0L)], tray.Notebook.Rows("answer").Select(a => ((long)a["position"]!, (long)a["rejected"]!)));
    }

    [Fact]
    public async Task More_opened_under_the_rejected_answer_does_not_come_with_the_new_one()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(lookupId).ToListAsync();
        tray.Claude.PlayBack(OtherReading);
        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.DoesNotContain(LinesIn(again), line => line.Label is "EXAMPLE" or "TRANSLATION");

        // More for the new answer is a new call, about the new answer.
        tray.Claude.PlayBack("EXAMPLE: The lift went [[down]].\nTRANSLATION: «آسانسور پایین رفت.»");
        var more = await tray.MoreAsync(lookupId).ToListAsync();
        Assert.False(more[0].GetProperty("repeat").GetBoolean());
        Assert.Contains("<explanation>\n" + OtherReading + "\n</explanation>", ReadersTurn(tray, 3));
        Assert.Equal(2, tray.Notebook.Rows("more").Count);
    }

    [Fact]
    public async Task Two_clicks_at_once_make_one_model_call()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(OtherReading, out var restOfAnswer, pauseBeforeLabel: "EQUIVALENTS");

        await using var first = tray.AnotherMeaningAsync(lookupId).GetAsyncEnumerator();
        var firstEvents = new List<JsonElement>();
        while (!firstEvents.Exists(e => TypeOf(e) == "line"))
        {
            Assert.True(await first.MoveNextAsync());
            firstEvents.Add(first.Current);
        }
        await using var second = tray.AnotherMeaningAsync(lookupId).GetAsyncEnumerator();
        Assert.True(await second.MoveNextAsync());
        var secondEvents = new List<JsonElement> { second.Current };
        restOfAnswer.SetResult();
        while (await first.MoveNextAsync()) firstEvents.Add(first.Current);
        while (await second.MoveNextAsync()) secondEvents.Add(second.Current);

        Assert.Equal(firstEvents.Select(e => e.GetRawText()), secondEvents.Select(e => e.GetRawText()));
        Assert.Equal("end", TypeOf(secondEvents[^1]));
        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.Equal(2, tray.Notebook.Rows("answer").Count);
    }

    [Fact]
    public async Task Without_an_API_key_it_says_so_and_calls_nobody()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        File.Delete(Path.Combine(tray.DataFolder, "api-key.bin"));

        var events = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("key-missing", notice.GetProperty("kind").GetString());
        Assert.Single(tray.Claude.Requests);
        // The click is the reader's judgement of the answer, also when nobody could be asked.
        Assert.Equal(1L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
    }

    [Theory]
    [InlineData("""{"lookupId":"01a2474f-9f8a-7b3c-8d4e-5f6071829304"}""", HttpStatusCode.NotFound)]   // no such Lookup
    [InlineData("""{"lookupId":"not an id"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{}""", HttpStatusCode.BadRequest)]
    [InlineData("""not json""", HttpStatusCode.BadRequest)]
    public async Task Another_meaning_for_something_that_is_not_a_saved_Lookup_is_refused(string body, HttpStatusCode expected)
    {
        var (tray, _) = await WithASavedLookupAsync();
        await using var __ = tray;

        using var response = await tray.Extension.PostAsync("/another-meaning",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
        Assert.Single(tray.Claude.Requests);
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
    }

    [Fact]
    public async Task Another_meaning_answers_only_the_extension()
    {
        var (tray, lookupId) = await WithASavedLookupAsync();
        await using var _ = tray;
        using var webPage = tray.CallerFrom("https://example.com");

        using var response = await webPage.PostAsync("/another-meaning", JsonContent.Create(new { lookupId }));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(tray.Claude.Requests);
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
    }
}
