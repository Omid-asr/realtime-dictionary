using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The reader's three choices: the Explanation Language (Persian until changed), which the
/// windows, the tray menu and the panel speak too; the model that answers (Sonnet 5.5 until
/// changed, each model with its own tested setup); and the panel's text size. The windows
/// show and change all three; the extension keeps a copy of the language and the text size.
/// </summary>
public class AppChoicesTests
{
    /// <summary>The recorded Lookup's Explanation, as an English one is written: no Persian equivalents.</summary>
    private const string TurnedDownInEnglish = """
        EXPRESSION: turned it down — turn (something) down
        HIGHLIGHT: turned | down
        PRONUNCIATION: /ˌtɜːn ˈdaʊn/
        KIND: phrasal verb
        MEANING: To refuse an offer or a request, usually politely but firmly.
        """;

    // What each place sees

    [Fact]
    public async Task The_choices_are_Persian_Sonnet_and_medium_text_until_the_reader_changes_them()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var window = await tray.WindowSettingsAsync();
        var page = await PageSettingsAsync(tray);

        Assert.Equal(("Persian", "claude-sonnet-5-5", "medium"), Choices(window));
        Assert.Equal(("Persian", "medium"), (page.GetProperty("explanationLanguage").GetString(), page.GetProperty("textSize").GetString()));
        // The page has no use for the model.
        Assert.False(page.TryGetProperty("model", out _));
        Assert.Equal(
            [("claude-haiku-5-5", "Haiku 5.5"), ("claude-sonnet-5-5", "Sonnet 5.5"), ("claude-opus-5-5", "Opus 5.5")],
            window.GetProperty("models").EnumerateArray().Select(m => (m.GetProperty("id").GetString(), m.GetProperty("name").GetString())));
    }

    [Theory]
    [InlineData("explanationLanguage", "English")]
    [InlineData("model", "claude-haiku-5-5")]
    [InlineData("model", "claude-opus-5-5")]
    [InlineData("textSize", "small")]
    [InlineData("textSize", "large")]
    public async Task A_choice_made_in_a_window_stays_after_a_restart(string name, string value)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var answer = await ChangeAsync(tray, new Dictionary<string, string> { [name] = value });

        Assert.Equal(value, answer.GetProperty(name).GetString());
        await tray.RestartAsync();
        Assert.Equal(value, (await tray.WindowSettingsAsync()).GetProperty(name).GetString());
        if (name != "model") Assert.Equal(value, (await PageSettingsAsync(tray)).GetProperty(name).GetString());
    }

    [Theory]
    [InlineData("explanationLanguage", "French")]
    [InlineData("explanationLanguage", "english")]
    [InlineData("model", "claude-sonnet-4-5")]
    [InlineData("model", "")]
    [InlineData("textSize", "huge")]
    public async Task A_value_that_is_not_a_choice_is_refused_and_nothing_asked_with_it_changes(string name, string value)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", new Dictionary<string, object> { [name] = value, ["paused"] = true });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        var settings = await tray.WindowSettingsAsync();
        Assert.Equal(("Persian", "claude-sonnet-5-5", "medium"), Choices(settings));
        Assert.False(settings.GetProperty("paused").GetBoolean());
        Assert.DoesNotContain(tray.Notebook.Rows("setting"), row => (string)row["name"]! is "model" or "explanation-language" or "text-size" or "paused");
    }

    [Fact]
    public async Task The_Notebook_keeps_each_choice_as_a_setting_of_this_PC()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await ChangeAsync(tray, new { explanationLanguage = "English", textSize = "large" });

        var kept = tray.Notebook.Rows("setting").ToDictionary(row => (string)row["name"]!, row => (string?)row["value"]);
        Assert.Equal("English", kept["explanation-language"]);
        Assert.Equal("large", kept["text-size"]);
        // Never changed, the model was never written: it is Sonnet by being unset.
        Assert.False(kept.ContainsKey("model"));
    }

    [Fact]
    public async Task A_model_the_Notebook_names_that_is_no_longer_offered_counts_as_Sonnet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { model = "claude-opus-5-5" });
        await tray.StopAsync();
        tray.Notebook.Change("UPDATE setting SET value = 'claude-opus-4-1' WHERE name = 'model'");

        await tray.StartAgainAsync();

        Assert.Equal("claude-sonnet-5-5", (await tray.WindowSettingsAsync()).GetProperty("model").GetString());
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.Equal("claude-sonnet-5-5", tray.Claude.Requests[0].Json.GetProperty("model").GetString());
    }

    [Fact]
    public async Task A_choice_changed_in_a_window_is_heard_by_the_app_at_once()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.Choices.Changed += () => Interlocked.Increment(ref heard);

        await ChangeAsync(tray, new { explanationLanguage = "English" });
        await ChangeAsync(tray, new { explanationLanguage = "English" });

        // Once: the second asked for what already was.
        Assert.Equal(1, heard);
    }

    // The model

    [Fact]
    public async Task Haiku_is_asked_with_thinking_off_and_no_refusal_fallback()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { model = "claude-haiku-5-5" });
        tray.Claude.PlayBack(TurnedDownAnswer, new() { Model = "claude-haiku-5-5" });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var sent = Assert.Single(tray.Claude.Requests);
        var body = sent.Json;
        Assert.Equal("claude-haiku-5-5", body.GetProperty("model").GetString());
        Assert.Equal("medium", body.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("disabled", body.GetProperty("thinking").GetProperty("type").GetString());
        Assert.False(body.TryGetProperty("fallbacks", out _));
        Assert.False(sent.Headers.ContainsKey("anthropic-beta"));
        // The same instructions, cached, and the same reader's turn as with Sonnet.
        Assert.Equal("1h", body.GetProperty("system")[0].GetProperty("cache_control").GetProperty("ttl").GetString());
        Assert.Equal(3000, body.GetProperty("max_tokens").GetInt32());
    }

    [Fact]
    public async Task Opus_is_asked_with_effort_low_adaptive_thinking_and_the_refusal_fallback()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { model = "claude-opus-5-5" });
        tray.Claude.PlayBack(TurnedDownAnswer, new() { Model = "claude-opus-5-5" });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var sent = Assert.Single(tray.Claude.Requests);
        var body = sent.Json;
        Assert.Equal("claude-opus-5-5", body.GetProperty("model").GetString());
        Assert.Equal("low", body.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("adaptive", body.GetProperty("thinking").GetProperty("type").GetString());
        Assert.Equal("default", body.GetProperty("fallbacks").GetString());
        Assert.Contains("server-side-fallback-2026-07-01", sent.Headers["anthropic-beta"]);
    }

    [Fact]
    public async Task The_saved_answer_and_the_ledger_row_record_the_model_and_its_cost_is_at_that_models_prices()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { model = "claude-haiku-5-5" });
        tray.Claude.PlayBack(TurnedDownAnswer, new() { Model = "claude-haiku-5-5", InputTokens = 62, CacheReadTokens = 5675, OutputTokens = 203 });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var answer = Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(("claude-haiku-5-5", "medium"), ((string?)answer["model"], (string?)answer["effort"]));
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("claude-haiku-5-5", "medium"), ((string?)call["model"], (string?)call["effort"]));
        // Haiku 5.5, per million tokens: input $0.10, cache read $0.01, output $0.50.
        // 62 x $0.10 + 5675 x $0.01 + 203 x $0.50, per million = $0.00016445
        Assert.Equal(164_450L, call["cost_nano_usd"]);
    }

    [Fact]
    public async Task After_a_change_of_model_More_and_Not_this_meaning_use_the_model_chosen_now()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        await ChangeAsync(tray, new { model = "claude-opus-5-5" });
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»\n", new() { Model = "claude-opus-5-5" });
        tray.Claude.PlayBack(AnswerFor("down", "down", "down"), new() { Model = "claude-opus-5-5", InputTokens = 62, CacheReadTokens = 5675, OutputTokens = 203 });

        await tray.MoreAsync(lookupId).ToListAsync();
        await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal(
            ["claude-sonnet-5-5", "claude-opus-5-5", "claude-opus-5-5"],
            tray.Claude.Requests.Select(request => request.Json.GetProperty("model").GetString()));
        Assert.Equal(
            [("explain", "claude-sonnet-5-5"), ("more", "claude-opus-5-5"), ("another-meaning", "claude-opus-5-5")],
            tray.Notebook.Rows("model_call").Select(call => ((string?)call["operation"], (string?)call["model"])));
        // The new answer says which model wrote it; the first still says its own.
        var answers = tray.Notebook.Rows("answer").OrderBy(row => (long)row["position"]!).ToList();
        Assert.Equal(["claude-sonnet-5-5", "claude-opus-5-5"], answers.Select(row => (string?)row["model"]));
        // Opus 5.5, per million tokens: input $4, cache read $0.20, output $20.
        // 62 x $4 + 5675 x $0.20 + 203 x $20, per million = $0.005443
        Assert.Equal(5_443_000L, tray.Notebook.Rows("model_call").Single(call => (string?)call["operation"] == "another-meaning")["cost_nano_usd"]);
    }

    [Fact]
    public async Task A_saved_Lookup_is_replayed_free_whatever_model_wrote_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { model = "claude-haiku-5-5" });
        tray.Claude.PlayBack(TurnedDownAnswer, new() { Model = "claude-haiku-5-5" });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await ChangeAsync(tray, new { model = "claude-opus-5-5" });

        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Single(tray.Claude.Requests);
        Assert.Single(tray.Notebook.Rows("model_call"));
    }

    // The Explanation Language

    [Fact]
    public async Task With_English_chosen_Explain_asks_for_an_English_Explanation_and_saves_it_as_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        tray.Claude.PlayBack(TurnedDownInEnglish);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var body = Assert.Single(tray.Claude.Requests).Json;
        Assert.Equal("Explanation Language: English", body.GetProperty("system")[1].GetProperty("text").GetString());
        Assert.Equal(
            "Operation: Explain\nExplanation Language: English\n<sentence>They offered him the job, but he turned it [[down]].</sentence>",
            ReadersTurn(tray, 0));
        // Complete without Persian equivalents, and the kind as it is written.
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.DoesNotContain(LinesIn(events), line => line.Label == "EQUIVALENTS");
        Assert.Equal("phrasal verb", LineEvent(events, "KIND").GetProperty("shown").GetString());
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("English", lookup["explanation_language"]);
        Assert.StartsWith("Operation: Explain\nExplanation Language: English\n", (string)lookup["sent_text"]!);
    }

    [Fact]
    public async Task With_English_chosen_More_asks_for_the_Example_and_only_the_details_that_matter()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        tray.Claude.PlayBack(TurnedDownInEnglish);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]] twice.\n");

        var events = await tray.MoreAsync(lookupId).ToListAsync();

        Assert.EndsWith(
            "Write EXAMPLE. Add DETAIL or WATCH OUT only if one of the cases listed for it applies; otherwise stop after EXAMPLE.",
            ReadersTurn(tray, 1));
        Assert.Equal([("EXAMPLE", "The bank turned her down twice.")], LinesIn(events));
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
    }

    [Fact]
    public async Task A_Lookup_saved_in_one_language_is_not_served_as_a_repeat_for_the_other()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var inPersian = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString();
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        tray.Claude.PlayBack(TurnedDownInEnglish);

        var inEnglish = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.False(inEnglish[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.NotEqual(inPersian, inEnglish[^1].GetProperty("lookupId").GetString());

        // Back in Persian, the Persian one is the repeat, free.
        await ChangeAsync(tray, new { explanationLanguage = "Persian" });
        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(inPersian, again[^1].GetProperty("lookupId").GetString());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task Every_reply_starts_by_saying_the_language_its_answer_is_in()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        tray.Claude.PlayBack(TurnedDownInEnglish);
        var inEnglish = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.Equal("English", inEnglish[0].GetProperty("language").GetString());

        // More of the English answer on show is in English, whatever is chosen now.
        await ChangeAsync(tray, new { explanationLanguage = "Persian" });
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]] twice.\n");
        var more = await tray.MoreAsync(inEnglish[^1].GetProperty("lookupId").GetString()!).ToListAsync();
        Assert.Equal("English", more[0].GetProperty("language").GetString());

        tray.Claude.PlayBack(TurnedDownAnswer);
        var inPersian = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.Equal("Persian", inPersian[0].GetProperty("language").GetString());
        var repeat = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        Assert.Equal("Persian", repeat[0].GetProperty("language").GetString());
    }

    // The windows in English

    [Theory]
    [InlineData("/app/")]
    [InlineData("/app/small")]
    public async Task The_windows_pages_read_left_to_right_in_English_and_right_to_left_in_Persian(string page)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var persian = await tray.Window.GetStringAsync(page);
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        var english = await tray.Window.GetStringAsync(page);

        Assert.Contains("""<html lang="fa" dir="rtl">""", persian);
        Assert.Contains("""<html lang="en" dir="ltr">""", english);
        Assert.DoesNotContain("""dir="rtl">""", english.Split('\n')[1]);
    }

    [Fact]
    public async Task In_English_the_windows_Save_as_asks_in_English()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeAsync(tray, new { explanationLanguage = "English" });
        tray.ChooseFile = _ => null;

        await tray.BackupAsync();

        var asked = Assert.Single(tray.FilesAsked);
        Assert.Equal("Save the full backup", asked.Title);
        Assert.Equal("Excel file (*.xlsx)|*.xlsx", asked.Filter);
    }

    private static (string?, string?, string?) Choices(JsonElement settings) => (
        settings.GetProperty("explanationLanguage").GetString(),
        settings.GetProperty("model").GetString(),
        settings.GetProperty("textSize").GetString());

    /// <summary>Changes settings as the main window does; gives back the settings it answers with.</summary>
    private static async Task<JsonElement> ChangeAsync(TrayUnderTest tray, object change)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", change);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>The settings as the extension reads them.</summary>
    private static async Task<JsonElement> PageSettingsAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Extension.PostAsync("/settings", null);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }
}
