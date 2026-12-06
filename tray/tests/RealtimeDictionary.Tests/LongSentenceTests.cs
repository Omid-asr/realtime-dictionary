using Microsoft.Data.Sqlite;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The sentence the extension sends, however long, goes to the model whole, and the
/// Notebook keeps it whole as the Lookup's identity. For display, the Notebook also keeps
/// the part of a long one (above about 40 words) around the Expression, cut at clause
/// punctuation.
/// </summary>
public class LongSentenceTests
{
    /// <summary>50 words, in four clauses; "called off" is in the third.</summary>
    private const string RainSentence =
        "After three weeks of heavy rain, with the river rising every night and the fields along the valley already " +
        "under water, the organisers finally called off the summer fair, although many of the stallholders had " +
        "already paid for their pitches and some had travelled from as far away as Scotland.";

    private static string CalledOff(string highlight = "called off") => AnswerFor("called off", "call (something) off", highlight);

    /// <summary>
    /// 53 words. "keep an eye on" is split by a clause of its own; the clause "keep" ends
    /// is 30 words long.
    /// </summary>
    private const string BuildersSentence =
        "While the builders are working on the roof next month, we would ask every resident who lives on the " +
        "ground floor or who uses the back entrance during the day to make absolutely sure at all times that they " +
        "keep, as far as possible, an eye on the children playing in the courtyard.";

    /// <summary>48 words with no clause punctuation: there is nowhere to cut it.</summary>
    private const string CommaFreeSentence =
        "The committee decided after a very long and rather tiresome meeting that went on well into the night and " +
        "left everyone in the room feeling tired and hungry that the summer fair would be called off this year " +
        "because of the endless rain that had flooded every field.";

    [Fact]
    public async Task A_long_sentence_is_sent_to_the_model_whole()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(CalledOff());

        await tray.ExplainAsync(TurnedDown("off", RainSentence)).ToListAsync();

        Assert.Contains($"<sentence>{RainSentence.Replace(" off ", " [[off]] ")}</sentence>", ReadersTurn(tray, 0));
    }

    [Fact]
    public async Task The_Notebook_keeps_the_whole_sentence_and_shows_the_part_around_the_Expression()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(CalledOff());

        await tray.ExplainAsync(TurnedDown("off", RainSentence)).ToListAsync();

        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(RainSentence, lookup["sentence"]);
        // The clause of the Expression, and the clauses next to it while the part stays within 40 words.
        Assert.Equal(
            "After three weeks of heavy rain, with the river rising every night and the fields along the valley already " +
            "under water, the organisers finally called off the summer fair…",
            lookup["shown_part"]);
    }

    [Fact]
    public async Task The_shown_part_is_wide_enough_to_hold_every_HIGHLIGHT_word()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(AnswerFor("keep, as far as possible, an eye on", "keep an eye on (someone)", "keep | an eye on"));

        await tray.ExplainAsync(TurnedDown("eye", BuildersSentence)).ToListAsync();

        Assert.Equal(
            "…we would ask every resident who lives on the ground floor or who uses the back entrance during the day " +
            "to make absolutely sure at all times that they keep, as far as possible, an eye on the children playing " +
            "in the courtyard.",
            Assert.Single(tray.Notebook.Rows("lookup"))["shown_part"]);
    }

    [Fact]
    public async Task A_sentence_of_up_to_40_words_is_shown_whole()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Null(Assert.Single(tray.Notebook.Rows("lookup"))["shown_part"]);
    }

    [Fact]
    public async Task A_long_sentence_that_cannot_be_cut_around_the_Expression_is_shown_whole()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(CalledOff());

        await tray.ExplainAsync(TurnedDown("off", CommaFreeSentence)).ToListAsync();

        Assert.Null(Assert.Single(tray.Notebook.Rows("lookup"))["shown_part"]);
    }

    [Fact]
    public async Task A_Notebook_made_before_the_shown_part_existed_gets_its_place_and_keeps_its_Lookups()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await tray.StopAsync();
        // The file as the app of 5 December 2026 left it: version 2, without the shown part.
        using (var file = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = tray.Notebook.Path, Pooling = false }.ToString()))
        {
            file.Open();
            using var back = file.CreateCommand();
            back.CommandText = $"{NotebookFile.BackToVersion6} DROP TABLE site_off; DROP TABLE known; DROP TABLE setting; ALTER TABLE lookup DROP COLUMN shown_part; PRAGMA user_version = 2;";
            back.ExecuteNonQuery();
        }
        await tray.StartAgainAsync();
        tray.Claude.PlayBack(CalledOff());

        await tray.ExplainAsync(TurnedDown("off", RainSentence)).ToListAsync();

        var lookups = tray.Notebook.Rows("lookup");
        Assert.Equal(2, lookups.Count);
        Assert.Null(lookups[0]["shown_part"]);
        Assert.EndsWith("called off the summer fair…", (string)lookups[1]["shown_part"]!);
    }

    [Fact]
    public async Task The_shown_part_follows_the_Expression_of_another_meaning()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(CalledOff());
        var events = await tray.ExplainAsync(TurnedDown("off", RainSentence)).ToListAsync();
        tray.Claude.PlayBack(AnswerFor("off", "off", "off | Scotland"));

        await tray.AnotherMeaningAsync(events[^1].GetProperty("lookupId").GetString()!).ToListAsync();

        // The new Expression reaches into the last clause, so the part holds it.
        Assert.Equal(
            "…the organisers finally called off the summer fair, although many of the stallholders had already paid " +
            "for their pitches and some had travelled from as far away as Scotland.",
            Assert.Single(tray.Notebook.Rows("lookup"))["shown_part"]);
    }
}
