using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The Notebook is the cache: the same Expression in the same sentence again shows the
/// saved answer at once, without asking Claude.
/// </summary>
public class RepeatTests
{
    [Theory]
    [InlineData("down")]     // the word pointed at the first time
    [InlineData("turned")]   // the other HIGHLIGHT word of "turned ... down"
    public async Task Pointing_again_at_a_word_of_a_saved_Expression_shows_the_saved_answer_without_a_model_call(string word)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var first = await tray.ExplainAsync(TurnedDown("down")).ToListAsync();

        var again = await tray.ExplainAsync(TurnedDown(word)).ToListAsync();

        Assert.Single(tray.Claude.Requests);
        Assert.Equal("start", TypeOf(again[0]));
        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.False(first[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(LinesIn(first), LinesIn(again));
        Assert.Equal("end", TypeOf(again[^1]));
        Assert.True(again[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(first[^1].GetProperty("lookupId").GetString(), again[^1].GetProperty("lookupId").GetString());
        // A saved answer arrives whole, a line at a time.
        Assert.Equal(7, again.Count(e => TypeOf(e) == "line"));
    }

    [Fact]
    public async Task Each_repeat_is_counted_and_makes_no_second_Lookup()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var first = await tray.ExplainAsync(TurnedDown("down")).ToListAsync();
        tray.Clock.Now += TimeSpan.FromDays(7);

        await tray.ExplainAsync(TurnedDown("down")).ToListAsync();
        await tray.ExplainAsync(TurnedDown("turned")).ToListAsync();

        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Single(tray.Notebook.Rows("answer"));
        var repeats = tray.Notebook.Rows("repeat");
        Assert.Equal(2, repeats.Count);
        Assert.All(repeats, repeat => Assert.Equal(lookup["id"], repeat["lookup_id"]));
        Assert.All(repeats, repeat => Assert.Equal("2026-12-12T10:30:00.000Z", repeat["created_at"]));
        Assert.Equal(["down", "turned"], repeats.Select(repeat => repeat["pointed_word"]));
        Assert.Equal(first[^1].GetProperty("lookupId").GetString(), lookup["id"]);
    }

    [Fact]
    public async Task Pointing_at_another_word_in_the_same_sentence_makes_a_new_call_and_a_new_Lookup()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        tray.Claude.PlayBack(AnswerFor("offered", "offer", "offered"));
        await tray.ExplainAsync(TurnedDown("down")).ToListAsync();

        var other = await tray.ExplainAsync(TurnedDown("offered")).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.False(other[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Notebook.Rows("lookup").Count);
        Assert.Empty(tray.Notebook.Rows("repeat"));
    }

    [Fact]
    public async Task The_same_word_elsewhere_in_the_sentence_is_not_a_repeat()
    {
        const string sentence = "I think it is late, so let's call it a day.";
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(AnswerFor("call it a day", "call it a day", "call it a day"));
        tray.Claude.PlayBack(AnswerFor("it", "it", "it"));
        await tray.ExplainAsync(TurnedDown("day", sentence)).ToListAsync();

        // The first "it" is not part of "call it a day"; the second one is.
        var firstIt = await tray.ExplainAsync(TurnedDown("it", sentence, wordStart: sentence.IndexOf("it is"))).ToListAsync();
        var secondIt = await tray.ExplainAsync(TurnedDown("it", sentence, wordStart: sentence.IndexOf("it a day"))).ToListAsync();

        Assert.False(firstIt[0].GetProperty("repeat").GetBoolean());
        Assert.True(secondIt[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task The_same_sentence_in_another_place_is_a_new_Lookup_only_when_its_words_differ()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.Replace("turned it down", "turned it down"));
        tray.Claude.PlayBack(TurnedDownAnswer);
        const string plain = "\"I'm sure,\" she said, and turned it down.";
        const string curly = "  “I’m sure,” she said, and turned it down. ";

        var first = await tray.ExplainAsync(TurnedDown("down", plain)).ToListAsync();
        // Spaces at the ends and curly quotes don't make it another sentence, also on another page.
        var again = await tray.ExplainAsync(TurnedDown("down", curly, pageUrl: "https://other.example/copy")).ToListAsync();
        // One more word does.
        var other = await tray.ExplainAsync(TurnedDown("down", plain.Replace("she said", "she then said"))).ToListAsync();

        Assert.True(again[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(first[^1].GetProperty("lookupId").GetString(), again[^1].GetProperty("lookupId").GetString());
        Assert.False(other[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Notebook.Rows("lookup").Count);
    }

    [Fact]
    public async Task A_new_call_that_returns_an_Expression_already_saved_for_the_sentence_counts_as_a_repeat()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        // Pointing at "it" is no repeat (it is not a HIGHLIGHT word), so Claude is asked, and names the same Expression.
        tray.Claude.PlayBack(TurnedDownAnswer.Replace("turned | down", "turned it down"));
        var first = await tray.ExplainAsync(TurnedDown("down")).ToListAsync();

        var onIt = await tray.ExplainAsync(TurnedDown("it")).ToListAsync();

        Assert.Equal(2, tray.Claude.Requests.Count);
        Assert.False(onIt[0].GetProperty("repeat").GetBoolean());
        Assert.True(onIt[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(first[^1].GetProperty("lookupId").GetString(), onIt[^1].GetProperty("lookupId").GetString());
        // No duplicate: one Lookup with its one answer, and one repeat of it.
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(lookup["id"], Assert.Single(tray.Notebook.Rows("repeat"))["lookup_id"]);
        // The second call was paid for, so it stays in the ledger, under the same Lookup.
        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(2, calls.Count);
        Assert.All(calls, call => Assert.Equal(lookup["id"], call["lookup_id"]));
        Assert.All(calls, call => Assert.Equal(2_721_500L, call["cost_nano_usd"]));

        // And the money was not spent for nothing: that word is now a free repeat.
        var onItAgain = await tray.ExplainAsync(TurnedDown("it")).ToListAsync();
        Assert.True(onItAgain[0].GetProperty("repeat").GetBoolean());
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task The_same_word_with_another_meaning_elsewhere_in_the_sentence_is_its_own_Lookup()
    {
        const string sentence = "She can open the can.";
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(AnswerFor("can", "can", "can").Replace("KIND: word", "KIND: modal verb"));
        tray.Claude.PlayBack(AnswerFor("can", "can", "can").Replace("KIND: word", "KIND: noun"));
        var theVerb = await tray.ExplainAsync(TurnedDown("can", sentence, wordStart: sentence.IndexOf("can open"))).ToListAsync();

        // Both are written "can — can", but they are two Expressions: they stand in two places.
        var theNoun = await tray.ExplainAsync(TurnedDown("can", sentence, wordStart: sentence.IndexOf("can."))).ToListAsync();

        Assert.NotEqual(theVerb[^1].GetProperty("lookupId").GetString(), theNoun[^1].GetProperty("lookupId").GetString());
        Assert.Equal(2, tray.Notebook.Rows("lookup").Count);
        Assert.Empty(tray.Notebook.Rows("repeat"));

        // And each is repeated with its own answer.
        var theNounAgain = await tray.ExplainAsync(TurnedDown("can", sentence, wordStart: sentence.IndexOf("can."))).ToListAsync();
        Assert.True(theNounAgain[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(("KIND", "noun"), LinesIn(theNounAgain));
        Assert.Equal(2, tray.Claude.Requests.Count);
    }

    [Fact]
    public async Task A_second_trigger_for_a_Lookup_that_is_still_streaming_joins_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, out var restOfAnswer, pauseBeforeLabel: "EQUIVALENTS");
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(20));

        // The first trigger has shown the meaning; Claude is still writing.
        var first = new List<JsonElement>();
        await using var firstReply = tray.ExplainAsync(TurnedDown(), patience.Token).GetAsyncEnumerator();
        while (!LinesIn(first).Any(line => line.Label == "MEANING" && line.Text.EndsWith("قاطع).")))
        {
            Assert.True(await firstReply.MoveNextAsync());
            first.Add(firstReply.Current);
        }

        // A second trigger for the same word (a double click, say) gets what was shown so far...
        var second = new List<JsonElement>();
        await using var secondReply = tray.ExplainAsync(TurnedDown(), patience.Token).GetAsyncEnumerator();
        while (second.Count < first.Count)
        {
            Assert.True(await secondReply.MoveNextAsync());
            second.Add(secondReply.Current);
        }
        Assert.Equal(first.Select(e => e.GetRawText()), second.Select(e => e.GetRawText()));

        // ...and both get the rest, from the one call.
        restOfAnswer.SetResult();
        while (await firstReply.MoveNextAsync()) first.Add(firstReply.Current);
        while (await secondReply.MoveNextAsync()) second.Add(secondReply.Current);

        Assert.Single(tray.Claude.Requests);
        Assert.Equal(first.Select(e => e.GetRawText()), second.Select(e => e.GetRawText()));
        Assert.Equal("end", TypeOf(second[^1]));
        Assert.Equal(7, LinesIn(second).Count);
        Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Empty(tray.Notebook.Rows("repeat"));
    }

    [Fact]
    public async Task A_saved_answer_is_shown_again_even_when_Claude_cannot_be_asked()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var first = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        // The key is gone: a new Lookup can't be answered...
        File.Delete(Path.Combine(tray.DataFolder, "api-key.bin"));
        Assert.Equal("key-missing", (await tray.ExplainAsync(TurnedDown("offered")).ToListAsync())[^1].GetProperty("kind").GetString());

        // ...but a saved one still is.
        var again = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal(LinesIn(first), LinesIn(again));
        Assert.Equal("end", TypeOf(again[^1]));
    }
}
