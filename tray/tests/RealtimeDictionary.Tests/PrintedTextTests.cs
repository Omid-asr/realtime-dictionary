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
    private static ReadLine Line(string text, int row = 0)
    {
        var words = new List<ReadWord>();
        var x = Left;
        var top = Top + row * LinePitch;
        foreach (var word in text.Split(' '))
        {
            var width = word.Length * LetterWidth;
            words.Add(new ReadWord(word, new TextBox(x, top, x + width, top + LineHeight)));
            x += width + Space;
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

    private sealed class SpellsFactAttribute : FactAttribute
    {
        public SpellsFactAttribute()
        {
            if (Spelling is null) Skip = "Windows here has no English spell checker.";
        }
    }
}
