using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The model's rare format slips are put right before the answer is shown or saved, so
/// the panel and the Notebook always hold the same thing.
/// </summary>
public class FormatGuardTests
{
    [Fact]
    public async Task The_marks_around_the_pointed_word_are_taken_out_of_HIGHLIGHT()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.Replace("HIGHLIGHT: turned | down", "HIGHLIGHT: turned | [[down]]"));

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Contains(("HIGHLIGHT", "turned | down"), LinesIn(events));
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("turned | down", lookup["highlight"]);
        Assert.Equal("[[33,6],[43,4]]", lookup["highlight_spans"]);
        Assert.Contains("\nHIGHLIGHT: turned | down\n", (string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!);
    }

    [Fact]
    public async Task A_Persian_equivalent_with_Latin_letters_in_it_is_dropped()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.Replace(
            "EQUIVALENTS: «رد کردن»، «قبول نکردن»",
            "EQUIVALENTS: «رد کردن»، «turn down کردن»، «قبول نکردن»"));

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Contains(("EQUIVALENTS", "«رد کردن»، «قبول نکردن»"), LinesIn(events));
        Assert.Contains("\nEQUIVALENTS: «رد کردن»، «قبول نکردن»\n", (string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!);
    }

    [Fact]
    public async Task When_every_equivalent_has_Latin_letters_the_Explanation_is_shown_and_saved_without_that_line()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer.Replace("EQUIVALENTS: «رد کردن»، «قبول نکردن»", "EQUIVALENTS: «reject کردن»"));

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("end", TypeOf(events[^1]));
        Assert.DoesNotContain(LinesIn(events), line => line.Label == "EQUIVALENTS");
        Assert.DoesNotContain("EQUIVALENTS", (string)Assert.Single(tray.Notebook.Rows("answer"))["lines"]!);
    }

    [Fact]
    public async Task When_the_model_writes_its_answer_twice_the_later_one_is_shown_and_saved()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var first = TurnedDownAnswer.ReplaceLineEndings("\n").Trim();
        var second = first.Replace("«رد کردن»، «قبول نکردن»", "«نپذیرفتن»");
        tray.Claude.PlayBack(first + "\n\n" + second);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        // The panel is told to start over, then gets the second answer.
        Assert.Single(events, e => TypeOf(e) == "restart");
        Assert.Contains(("EQUIVALENTS", "«نپذیرفتن»"), LinesIn(events));
        Assert.Equal(7, LinesIn(events).Count);
        Assert.Equal(second, Assert.Single(tray.Notebook.Rows("answer"))["lines"]);
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task When_the_model_starts_again_and_stops_halfway_the_complete_answer_is_kept()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var complete = TurnedDownAnswer.ReplaceLineEndings("\n").Trim();
        var halfOfASecond = string.Join("\n", complete.Replace("phrasal verb", "idiom").Split('\n')[..4]);
        tray.Claude.PlayBack(complete + "\n" + halfOfASecond);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        // The panel ends up showing the complete answer again, and that is the one saved.
        Assert.Equal("end", TypeOf(events[^1]));
        Assert.Equal(
            complete.Split('\n').Select(line => (line[..line.IndexOf(": ")], line[(line.IndexOf(": ") + 2)..])),
            LinesIn(events));
        Assert.Equal(complete, Assert.Single(tray.Notebook.Rows("answer"))["lines"]);
    }
}
