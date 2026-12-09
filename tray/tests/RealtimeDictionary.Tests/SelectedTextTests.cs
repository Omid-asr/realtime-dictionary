using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests;

/// <summary>The Kindle app's citation, taken off a copy, and a reader's own text, kept.</summary>
public class SelectedTextTests
{
    private const string Passage = "To Sherlock Holmes she is always the woman.";

    [Fact]
    public void A_citation_naming_the_Kindle_Edition_is_taken_off()
    {
        var copied = $"{Passage}\r\n\r\nDoyle, Arthur Conan. The Adventures of Sherlock Holmes (p. 6). Kindle Edition. ";

        Assert.Equal(Passage, SelectedText.WithoutKindleCitation(copied));
    }

    [Theory]
    [InlineData("He turned to the note (p. 12) and read it again.")]
    [InlineData("It was at Location 345, as the map showed.")]
    public void A_last_paragraph_with_a_page_or_a_location_and_no_Kindle_Edition_is_kept(string lastParagraph)
    {
        var copied = $"{Passage}\r\n\r\n{lastParagraph}";

        Assert.Equal(copied, SelectedText.WithoutKindleCitation(copied));
    }
}
