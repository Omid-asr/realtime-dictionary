using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The capture test's rules for the word and its sentence, on lines laid out here as text
/// recognition would give them: what the fixture pictures of the test book don't hold.
/// </summary>
public class PrintedTextTests
{
    private const int LetterWidth = 9, Space = 8, LineHeight = 20, LinePitch = 26, Left = 100, Top = 300;

    /// <summary>One printed line of these words, each with its box, as text recognition reads it.</summary>
    /// <param name="row">Which line of the paragraph it is, from 0.</param>
    /// <param name="height">How tall text recognition read its words' boxes.</param>
    /// <param name="letterWidth">How wide its letters are: the text's size across.</param>
    private static ReadLine Line(string text, int row = 0, int height = LineHeight, int letterWidth = LetterWidth)
    {
        var words = new List<ReadWord>();
        var x = Left;
        var top = Top + row * LinePitch;
        foreach (var word in text.Split(' '))
        {
            var width = word.Length * letterWidth;
            words.Add(new ReadWord(word, new TextBox(x, top, x + width, top + height)));
            x += width + Space * letterWidth / LetterWidth;
        }
        return new ReadLine(words);
    }

    /// <summary>The middle of a word's box.</summary>
    private static ScreenPoint On(ReadLine line, string word)
    {
        var box = line.Words.First(w => w.Text == word).Box;
        return new ScreenPoint((int)((box.Left + box.Right) / 2), (int)((box.Top + box.Bottom) / 2));
    }

    /// <summary>Windows' own spell checker in English; the tests that need it are skipped without one.</summary>
    private static readonly Spelling? Spelling = Spelling.InEnglish();

    /// <summary>The word and sentence at the middle of a word of the line (the first word with that text).</summary>
    private static PointedText? PointAt(string text, string word)
    {
        var line = Line(text);
        return PrintedText.Find([line], On(line, word));
    }

    [Theory]
    [InlineData("The coat in Fig. 3 was trimmed with astrakhan at the cuffs.")]
    [InlineData("Hats, gloves, etc. and a coat trimmed with astrakhan at the cuffs.")]
    [InlineData("See no. 5 of the list: a coat trimmed with astrakhan at the cuffs.")]
    [InlineData("As pp. 12 shows, the coat was trimmed with astrakhan at the cuffs.")]
    [InlineData("The coat of A. Conan Doyle's visitor was trimmed with astrakhan at the cuffs.")]
    public void A_full_stop_after_an_abbreviation_or_an_initial_does_not_end_the_sentence(string sentence)
    {
        var found = PointAt($"It was cold. {sentence} He came in.", "astrakhan");

        Assert.NotNull(found);
        Assert.Equal("astrakhan", found.Word);
        Assert.Equal(sentence, found.Sentence);
        Assert.Equal("It was cold.", found.Before);
        Assert.Equal("He came in.", found.After);
    }

    [Fact]
    public void An_address_joined_to_a_word_by_a_dash_is_skipped_and_the_word_is_not()
    {
        const string text = "The full text is online—example.com has it.";

        Assert.Null(PointAt(text, "online—example.com"));

        var line = Line(text);
        var joined = line.Words.First(w => w.Text == "online—example.com").Box;
        var onOnline = new ScreenPoint((int)joined.Left + 2 * LetterWidth, (int)(joined.Top + LineHeight / 2));
        Assert.Equal("online", PrintedText.Find([line], onOnline)?.Word);
    }

    [SpellsFact]
    public void A_word_broken_by_a_hyphen_at_a_line_end_is_joined_and_a_compound_keeps_its_hyphen()
    {
        var first = Line("At the end the systems operate with con-");
        var second = Line("siderably greater nuance. I passed the well-", row: 1);
        var third = Line("remembered door in the dark.", row: 2);
        ReadLine[] lines = [first, second, third];

        var broken = PrintedText.Find(lines, On(second, "siderably"), Spelling!.Knows);
        var compound = PrintedText.Find(lines, On(third, "remembered"), Spelling.Knows);

        Assert.Equal("considerably", broken?.Word);
        Assert.Equal("At the end the systems operate with considerably greater nuance.", broken?.Sentence);
        Assert.Equal("well-remembered", compound?.Word);
        Assert.Equal("I passed the well-remembered door in the dark.", compound?.Sentence);
    }

    [SpellsFact]
    public void A_boxs_paragraph_joins_a_word_broken_at_a_line_end_and_a_compound_keeps_its_hyphen()
    {
        ReadLine[] lines =
        [
            Line("At the end the systems operate with con-"),
            Line("siderably greater nuance. I passed the well-", row: 1),
            Line("remembered door in the dark.", row: 2),
        ];

        Assert.Equal(
            "At the end the systems operate with considerably greater nuance. I passed the well-remembered door in the dark.",
            PrintedText.Paragraphs(lines, Spelling!.Knows));
    }

    [Fact]
    public void A_stretch_of_the_sentence_is_found_on_the_screen_a_word_broken_at_a_line_end_in_two_pieces()
    {
        var first = Line("At the end the systems operate with con-");
        var second = Line("siderably greater nuance. I passed the door.", row: 1);
        var found = PrintedText.Find([first, second], On(second, "siderably"))!;
        TextBox BoxOf(ReadLine line, string word) => line.Words.First(w => w.Text == word).Box;
        IReadOnlyList<TextBox> Find(string stretch) => found.Place.SentenceWords.BoxesOf(found.Sentence.IndexOf(stretch, StringComparison.Ordinal), stretch.Length);

        // "con" on the first line, without the hyphen read after it; "siderably" on the second.
        var con = BoxOf(first, "con-");
        Assert.Equal([con with { Right = con.Left + 3 * LetterWidth }, BoxOf(second, "siderably")], Find("considerably"));
        // A word read with its full stop, without it; two words on one line, as one, the space between too.
        var nuance = BoxOf(second, "nuance.");
        Assert.Equal([BoxOf(second, "greater") with { Right = nuance.Left + 6 * LetterWidth }], Find("greater nuance"));
        Assert.Empty(found.Place.SentenceWords.BoxesOf(found.Sentence.Length, 4));
    }

    [Fact]
    public void A_line_whose_boxes_were_read_shorter_stays_in_its_sentence()
    {
        // Text recognition gives a line of the same print shorter boxes now and then (a line of a
        // book in the Kindle app: 21 pixels high among lines of 28), and a last line of one short
        // word has no tall letter ("street.", 26 among 38 in Foxit).
        var first = Line("Irene Adler, as I will still call her, had hurried up");
        var second = Line("the steps; but she stood at the top with her superb", row: 1, height: 14);
        var third = Line("figure outlined against the lights of the hall, looking", row: 2);
        var fourth = Line("back into the", row: 3);
        var fifth = Line("street.", row: 4, height: 13);
        ReadLine[] lines = [first, second, third, fourth, fifth];

        const string sentence = "Irene Adler, as I will still call her, had hurried up the steps; but she stood at the top with " +
            "her superb figure outlined against the lights of the hall, looking back into the street.";
        Assert.Equal(sentence, PrintedText.Find(lines, On(second, "superb"))?.Sentence);
        Assert.Equal(sentence, PrintedText.Find(lines, On(third, "outlined"))?.Sentence);
    }

    [Fact]
    public void A_last_line_of_a_word_too_short_to_measure_across_stays_in_its_sentence()
    {
        // "me." has no tall letter, and too few letters for their width to tell its size.
        var first = Line("He shook his head and turned back to");
        var second = Line("me.", row: 1, height: 13);
        ReadLine[] lines = [first, second];

        Assert.Equal("He shook his head and turned back to me.", PrintedText.Find(lines, On(first, "shook"))?.Sentence);
        Assert.Equal("He shook his head and turned back to me.", PrintedText.Find(lines, On(second, "me."))?.Sentence);
    }

    [Fact]
    public void A_line_of_another_text_size_is_left_out_of_the_sentence()
    {
        // A heading above the paragraph and a caption under it: larger and smaller print, with no
        // full stop between. A number alone on a line in larger print is a heading too.
        var heading = Line("A Scandal in Bohemia", height: 30, letterWidth: 14);
        var first = Line("In his eyes she eclipses and predominates", row: 1);
        var second = Line("the whole of her sex", row: 2);
        var caption = Line("Illustration by Sidney Paget", row: 3, height: 12, letterWidth: 5);
        ReadLine[] lines = [heading, first, second, caption];
        ReadLine[] numbered = [Line("IV", height: 30, letterWidth: 14), first, second];

        Assert.Equal("In his eyes she eclipses and predominates the whole of her sex", PrintedText.Find(lines, On(first, "eclipses"))?.Sentence);
        Assert.Equal("In his eyes she eclipses and predominates the whole of her sex", PrintedText.Find(numbered, On(first, "eclipses"))?.Sentence);
    }

    private sealed class SpellsFactAttribute : FactAttribute
    {
        public SpellsFactAttribute()
        {
            if (Spelling is null) Skip = "Windows here has no English spell checker.";
        }
    }
}
