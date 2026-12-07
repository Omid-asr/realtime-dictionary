using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The capture test's rules for the word and its sentence, on lines laid out here as text
/// recognition would give them: what the fixture pictures of the test book don't hold.
/// </summary>
public class PrintedTextTests
{
    private const int LetterWidth = 9, Space = 8, LineHeight = 20, Left = 100, Top = 300;

    /// <summary>One printed line of these words, each with its box, as text recognition reads it.</summary>
    private static ReadLine Line(string text)
    {
        var words = new List<ReadWord>();
        var x = Left;
        foreach (var word in text.Split(' '))
        {
            var width = word.Length * LetterWidth;
            words.Add(new ReadWord(word, new TextBox(x, Top, x + width, Top + LineHeight)));
            x += width + Space;
        }
        return new ReadLine(words);
    }

    /// <summary>The word and sentence at the middle of a word of the line (the first word with that text).</summary>
    private static PointedText? PointAt(string text, string word)
    {
        var line = Line(text);
        var box = line.Words.First(w => w.Text == word).Box;
        var point = new ScreenPoint((int)((box.Left + box.Right) / 2), (int)((box.Top + box.Bottom) / 2));
        return PrintedText.Find([line], point, new ScreenRect(0, 0, 1900, 1000));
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
        Assert.Equal("online", PrintedText.Find([line], onOnline, new ScreenRect(0, 0, 1900, 1000))?.Word);
    }
}
