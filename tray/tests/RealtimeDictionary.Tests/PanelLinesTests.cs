using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Two lines of the reply carry what the panel needs beside the model's own words: where
/// the Expression's words are in the reader's sentence, and its kind in the Explanation Language.
/// </summary>
public class PanelLinesTests
{
    [Fact]
    public async Task The_HIGHLIGHT_line_says_where_its_words_are_in_the_sentence()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        // "They offered him the job, but he turned it down.": "turned" and "down".
        Assert.Equal("[[33,6],[43,4]]", LineEvent(events, "HIGHLIGHT").GetProperty("spans").GetRawText());
    }

    [Fact]
    public async Task The_places_are_counted_in_the_sentence_as_it_was_sent()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown(sentence: "  " + TurnedDownSentence)).ToListAsync();

        Assert.Equal("[[35,6],[45,4]]", LineEvent(events, "HIGHLIGHT").GetProperty("spans").GetRawText());
    }

    [Theory]
    [InlineData("phrasal verb", "فعل عبارتی")]
    [InlineData("idiom, British", "اصطلاح، بریتانیایی")]
    [InlineData("sarcasm, informal", "طعنه، محاوره‌ای")]
    [InlineData("literal", "معنای واقعی")]
    [InlineData("fixed phrase, French", "عبارت ثابت، فرانسوی")]
    [InlineData("word, Klingon", "کلمه، Klingon")]
    public async Task The_KIND_line_carries_the_kind_in_Persian(string kind, string inPersian)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.Replace("KIND: phrasal verb", "KIND: " + kind));

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var line = LineEvent(events, "KIND");
        Assert.Equal(kind, line.GetProperty("text").GetString());   // as the model wrote it, and as it is saved
        Assert.Equal(inPersian, line.GetProperty("shown").GetString());
        Assert.Contains($"\nKIND: {kind}\n", (string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!);
    }

    [Fact]
    public async Task A_repeat_carries_the_same_places_and_the_same_kind()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var events = await tray.ExplainAsync(TurnedDown(word: "turned")).ToListAsync();

        Assert.True(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal("[[33,6],[43,4]]", LineEvent(events, "HIGHLIGHT").GetProperty("spans").GetRawText());
        Assert.Equal("فعل عبارتی", LineEvent(events, "KIND").GetProperty("shown").GetString());
    }

    [Fact]
    public async Task Only_those_two_lines_carry_anything_beside_their_text()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        foreach (var line in events.Where(e => TypeOf(e) == "line"))
        {
            var label = line.GetProperty("label").GetString();
            Assert.Equal(label == "HIGHLIGHT", line.TryGetProperty("spans", out _));
            Assert.Equal(label == "KIND", line.TryGetProperty("shown", out _));
        }
    }

    private static JsonElement LineEvent(IEnumerable<JsonElement> events, string label) =>
        events.Last(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == label);
}
