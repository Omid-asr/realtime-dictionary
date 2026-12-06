using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Lookups whose word is not an ordinary English Expression in an English sentence. Only a
/// real Explanation is saved: a plain name gets a short answer that is not saved, and a
/// text that isn't English, or is no language at all, gets one line that is not saved.
/// Both are remembered until the tray app closes, so pointing at them again is free.
/// A foreign word inside an English sentence, an abbreviation, and a name with a meaning
/// of its own are Expressions, saved like any other.
/// </summary>
public class NamesAndTextThatIsNotEnglishTests
{
    private const string WavedSentence = "Daniel waved at us from the top of the stairs.";

    private const string DanielIsAName =
        "EXPRESSION: Daniel — Daniel\n" +
        "HIGHLIGHT: Daniel\n" +
        "PRONUNCIATION: /ˈdænjəl/\n" +
        "KIND: name\n" +
        "MEANING: نامِ کوچکِ مردانه؛ اینجا نامِ کسی است که از بالای پله‌ها دست تکان می‌دهد.\n" +
        "EQUIVALENTS: «دنیل»";

    private const string PetalsSentence = "Rose petals covered the path to the door.";

    private const string RoseIsAName =
        "EXPRESSION: Rose — Rose\n" +
        "HIGHLIGHT: Rose\n" +
        "PRONUNCIATION: /rəʊz/\n" +
        "KIND: name\n" +
        "MEANING: نامِ کوچکِ زنانه.\n" +
        "EQUIVALENTS: «رز»";

    private const string RoseIsAFlower =
        "EXPRESSION: Rose — rose\n" +
        "HIGHLIGHT: Rose\n" +
        "PRONUNCIATION: /rəʊz/\n" +
        "KIND: word\n" +
        "MEANING: گلِ رز؛ اینجا گلبرگ‌های گلِ رز.\n" +
        "EQUIVALENTS: «رز»، «گل سرخ»";

    private const string GermanSentence = "Wir treffen uns morgen früh am Bahnhof.";
    private const string NotEnglish = "NO EXPLANATION: این جمله انگلیسی نیست.";

    // A plain name

    [Fact]
    public async Task A_name_gets_its_short_answer_and_the_kind_name_in_Persian()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);

        var events = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();

        Assert.Equal(
            [
                ("EXPRESSION", "Daniel — Daniel"),
                ("HIGHLIGHT", "Daniel"),
                ("PRONUNCIATION", "/ˈdænjəl/"),
                ("KIND", "name"),
                ("MEANING", "نامِ کوچکِ مردانه؛ اینجا نامِ کسی است که از بالای پله‌ها دست تکان می‌دهد."),
                ("EQUIVALENTS", "«دنیل»"),
            ],
            LinesIn(events));
        Assert.Equal("نام", LineEvent(events, "KIND").GetProperty("shown").GetString());
        Assert.Equal("[[0,6]]", LineEvent(events, "HIGHLIGHT").GetProperty("spans").GetRawText());
    }

    [Fact]
    public async Task A_name_is_not_saved_but_its_call_is_in_the_ledger()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);

        var events = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();

        Assert.Equal("end", TypeOf(events[^1]));
        Assert.False(events[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(tray.Notebook.Rows("answer"));
        Assert.DoesNotContain(tray.Notebook.Rows("reading_source"), source => source["address"] is not null);
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("explain", "done"), (call["operation"], call["outcome"]));
        Assert.True((long)call["cost_nano_usd"]! > 0);
        Assert.Null(call["lookup_id"]);
    }

    [Fact]
    public async Task Pointing_at_the_name_again_is_free_until_the_tray_app_closes()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);
        var first = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();

        Assert.Single(tray.Claude.Requests);
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(LinesIn(first), LinesIn(again));
        Assert.Equal("[[0,6]]", LineEvent(again, "HIGHLIGHT").GetProperty("spans").GetRawText());
        Assert.False(again[^1].GetProperty("saved").GetBoolean());
        Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Empty(tray.Notebook.Rows("repeat"));

        // Once the tray app has closed, the name is asked for again.
        await tray.RestartAsync();
        tray.Claude.PlayBack(DanielIsAName);
        var afterRestart = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();
        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.False(afterRestart[0].GetProperty("repeat").GetBoolean());
    }

    [Fact]
    public async Task Another_word_of_the_same_sentence_is_not_the_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);
        await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();
        tray.Claude.PlayBack(AnswerFor("waved", "wave", "waved"));

        var waved = await tray.ExplainAsync(TurnedDown("waved", WavedSentence)).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.False(waved[0].GetProperty("repeat").GetBoolean());
        Assert.True(waved[^1].GetProperty("saved").GetBoolean());
        Assert.Equal("waved", Assert.Single(tray.Notebook.Rows("lookup"))["expression"]);
    }

    [Fact]
    public async Task The_end_of_a_names_answer_carries_the_id_that_Not_this_meaning_asks_by()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);

        var first = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();
        var again = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();

        var id = first[^1].GetProperty("lookupId").GetString();
        Assert.True(Guid.TryParse(id, out _));
        Assert.Equal(id, again[^1].GetProperty("lookupId").GetString());
        // More is not asked of a name.
        using var more = await tray.Extension.PostAsJsonAsync("/more", new { lookupId = id });
        Assert.Equal(HttpStatusCode.NotFound, more.StatusCode);
    }

    [Fact]
    public async Task Not_this_meaning_on_a_name_sends_the_name_answer_as_rejected()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(RoseIsAName);
        var name = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        tray.Claude.PlayBack(RoseIsAFlower);

        await tray.AnotherMeaningAsync(name[^1].GetProperty("lookupId").GetString()!).ToListAsync();

        Assert.Equal(
            "Operation: Another meaning\n" +
            "Explanation Language: Persian\n" +
            "<sentence>[[Rose]] petals covered the path to the door.</sentence>\n" +
            "<rejected>\n" +
            RoseIsAName + "\n" +
            "</rejected>",
            ReadersTurn(tray, 1));
    }

    [Fact]
    public async Task Not_this_meaning_on_a_name_saves_the_Explanation_it_brings_with_the_name_rejected_before_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(RoseIsAName);
        var name = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        var nameId = name[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack(RoseIsAFlower);

        var another = await tray.AnotherMeaningAsync(nameId).ToListAsync();

        Assert.Equal(("KIND", "word"), LinesIn(another)[3]);
        Assert.True(another[^1].GetProperty("saved").GetBoolean());
        var lookupId = another[^1].GetProperty("lookupId").GetString()!;
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(lookupId, lookup["id"]);
        Assert.Equal(("Rose", "rose", PetalsSentence), (lookup["expression"], lookup["dictionary_form"], lookup["sentence"]));
        Assert.Equal("Explanation Language: Persian", ((string)lookup["sent_text"]!).Split('\n')[1]);
        var answers = tray.Notebook.Rows("answer");
        Assert.Equal(2, answers.Count);
        Assert.Equal((1L, 1L, RoseIsAName), (answers[0]["position"], answers[0]["rejected"], answers[0]["lines"]));
        Assert.Equal((2L, 0L, RoseIsAFlower), (answers[1]["position"], answers[1]["rejected"], answers[1]["lines"]));
        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(("explain", null), (calls[0]["operation"], calls[0]["lookup_id"]));
        Assert.Equal(("another-meaning", lookupId), (calls[1]["operation"], calls[1]["lookup_id"]));

        // From now on the saved Lookup is what pointing at the word shows.
        var again = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(("KIND", "word"), LinesIn(again)[3]);
        Assert.Equal(lookupId, again[^1].GetProperty("lookupId").GetString());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task Not_this_meaning_on_a_name_that_brings_another_name_saves_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(RoseIsAFlower.Replace("KIND: word", "KIND: name"));
        var name = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        var nameId = name[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack(RoseIsAName);

        var another = await tray.AnotherMeaningAsync(nameId).ToListAsync();

        Assert.False(another[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(nameId, another[^1].GetProperty("lookupId").GetString());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Equal(["explain", "another-meaning"], tray.Notebook.Rows("model_call").Select(call => call["operation"]));

        // The new name is the one remembered; asking again sends both.
        var again = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        Assert.Equal(("MEANING", "نامِ کوچکِ زنانه."), LinesIn(again)[4]);
        tray.Claude.PlayBack(RoseIsAFlower);
        await tray.AnotherMeaningAsync(nameId).ToListAsync();
        Assert.Contains(RoseIsAName, ReadersTurn(tray, 2));
        Assert.Contains("KIND: name\nMEANING: گلِ رز", ReadersTurn(tray, 2));
    }

    [Fact]
    public async Task When_a_name_allows_no_other_reading_it_stays_as_it_was()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(DanielIsAName);
        var name = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();
        tray.Claude.PlayBack("NO OTHER READING: اینجا فقط نامِ یک نفر است.");

        var another = await tray.AnotherMeaningAsync(name[^1].GetProperty("lookupId").GetString()!).ToListAsync();

        Assert.Equal([("NO OTHER READING", "اینجا فقط نامِ یک نفر است.")], LinesIn(another));
        Assert.False(another[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Equal(2, tray.Notebook.Rows("model_call").Count);
        var again = await tray.ExplainAsync(TurnedDown("Daniel", WavedSentence)).ToListAsync();
        Assert.Equal(LinesIn(name), LinesIn(again));
    }

    [Fact]
    public async Task Not_this_meaning_on_a_saved_word_that_brings_a_name_shows_the_name_as_a_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(RoseIsAFlower);
        var word = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        var lookupId = word[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack(RoseIsAName);

        var another = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal(("KIND", "name"), LinesIn(another)[3]);
        Assert.False(another[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(lookupId, another[^1].GetProperty("lookupId").GetString());
        // More is not asked of a name.
        using var more = await tray.Extension.PostAsJsonAsync("/more", new { lookupId });
        Assert.Equal(HttpStatusCode.NotFound, more.StatusCode);
        // The Lookup keeps every answer it got; the one on show is the name.
        var answers = tray.Notebook.Rows("answer");
        Assert.Equal([(RoseIsAFlower, 1L), (RoseIsAName, 0L)], answers.Select(answer => (answer["lines"], answer["rejected"])));

        // Pointing at the word again shows the name, free.
        var again = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(LinesIn(another), LinesIn(again));
        Assert.False(again[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(lookupId, again[^1].GetProperty("lookupId").GetString());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    // A text that isn't English, or is no language at all

    [Fact]
    public async Task A_text_the_model_does_not_explain_gets_its_one_line_and_is_not_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(NotEnglish);

        var events = await tray.ExplainAsync(TurnedDown("morgen", GermanSentence)).ToListAsync();

        Assert.Equal("start", TypeOf(events[0]));
        Assert.Equal([("NO EXPLANATION", "این جمله انگلیسی نیست.")], LinesIn(events));
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.False(events[^1].GetProperty("saved").GetBoolean());
        Assert.False(events[^1].TryGetProperty("lookupId", out _));
        Assert.Empty(tray.Notebook.Rows("lookup"));
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("explain", "done"), (call["operation"], call["outcome"]));
        Assert.Null(call["lookup_id"]);
    }

    [Fact]
    public async Task Any_word_of_a_text_the_model_did_not_explain_is_free_until_the_tray_app_closes()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(NotEnglish);
        await tray.ExplainAsync(TurnedDown("morgen", GermanSentence)).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown("Bahnhof", GermanSentence)).ToListAsync();

        Assert.Single(tray.Claude.Requests);
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal([("NO EXPLANATION", "این جمله انگلیسی نیست.")], LinesIn(again));
        Assert.False(again[^1].GetProperty("saved").GetBoolean());
        Assert.Single(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task Lines_the_model_writes_after_saying_it_will_not_explain_are_not_shown_again()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(NotEnglish + "\n" + AnswerFor("morgen", "morgen", "morgen"));
        await tray.ExplainAsync(TurnedDown("morgen", GermanSentence)).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown("morgen", GermanSentence)).ToListAsync();

        Assert.Equal([("NO EXPLANATION", "این جمله انگلیسی نیست.")], LinesIn(again));
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task A_word_saved_before_the_model_left_its_sentence_unexplained_still_shows_its_saved_answer()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(RoseIsAFlower);
        await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();
        tray.Claude.PlayBack(NotEnglish);
        await tray.ExplainAsync(TurnedDown("path", PetalsSentence)).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown("Rose", PetalsSentence)).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(("KIND", "word"), LinesIn(again)[3]);
        Assert.True(again[^1].GetProperty("saved").GetBoolean());
    }

    // Expressions all the same

    [Theory]
    [InlineData("KIND: fixed phrase, French", "عبارت ثابت، فرانسوی")]
    [InlineData("KIND: abbreviation", "مخفف")]
    [InlineData("KIND: idiom", "اصطلاح")]
    public async Task A_foreign_phrase_an_abbreviation_and_a_name_with_a_meaning_of_its_own_are_saved_like_any_Expression(
        string kindLine, string shown)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(AnswerFor("offered", "offer", "offered").Replace("KIND: word", kindLine));

        var events = await tray.ExplainAsync(TurnedDown("offered")).ToListAsync();

        Assert.Equal(shown, LineEvent(events, "KIND").GetProperty("shown").GetString());
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(kindLine, ((string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!).Split('\n')[3]);
    }

    // The instructions

    [Fact]
    public async Task The_instructions_ask_for_the_name_answer_the_language_of_a_foreign_word_and_the_line_for_text_not_explained()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var instructions = tray.Claude.Requests[0].Json.GetProperty("system")[0].GetProperty("text").GetString()!;
        Assert.Contains("| abbreviation | name>", instructions);
        Assert.Contains("NO EXPLANATION: <", instructions);
        Assert.Contains("fixed phrase, Latin", instructions);
        Assert.Equal("v4", Assert.Single(tray.Notebook.Rows("answer"))["prompt_version"]);
    }
}
