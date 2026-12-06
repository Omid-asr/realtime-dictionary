using RealtimeDictionary.MeaningEngine;

namespace RealtimeDictionary.Tests;

public class TranslationReaderTests
{
    private static List<string> Read(TranslationReader reader, params string[] pieces) =>
        [.. pieces.SelectMany(reader.Read).Cast<AnswerLine>().Select(line => line.Text)];

    [Fact]
    public void Every_piece_is_given_out_as_it_comes_with_its_line_ends()
    {
        var reader = new TranslationReader();

        var shown = Read(reader, "دنیل ماه‌ها", " منتظر ماند.\n\nهیچ", "‌کس نفهمید.");
        reader.Finish();

        Assert.Equal(["دنیل ماه‌ها", " منتظر ماند.\n\nهیچ", "‌کس نفهمید."], shown);
        Assert.Equal([(TranslationReader.Label, "دنیل ماه‌ها منتظر ماند.\n\nهیچ‌کس نفهمید.")], reader.Result!.Lines);
    }

    [Fact]
    public void Spaces_and_line_ends_before_the_first_word_and_after_the_last_are_left_out()
    {
        var reader = new TranslationReader();

        var shown = Read(reader, "\n  ", " دنیل  ", "\n", "ماند.\n", " \n");
        reader.Finish();

        Assert.Equal(["دنیل", "  \nماند."], shown);
        Assert.Equal("دنیل  \nماند.", reader.Result!.Line(TranslationReader.Label));
    }

    [Fact]
    public void An_answer_with_no_words_is_no_Translation()
    {
        var reader = new TranslationReader();

        Assert.Empty(Read(reader, " ", "\n\n"));
        reader.Finish();

        Assert.Null(reader.Result);
    }
}
