using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Lookups in Word, on a fake desktop whose Word window gives its document's text through UI
/// Automation's text pattern as the real Word does (<see cref="FakeDocument"/>): the word and its
/// sentence come from Word's own text, not from reading the screen, and where Word gives no
/// text at the point (a picture), the screen is read as in any reading app. The document is
/// made from the test book, as the one the real Word was tried with.
/// </summary>
public class ReadingAppWordTests
{
    private static readonly ScreenRect WordPlace = new(100, 50, 100 + 1938, 50 + 1038);

    private const string Termination =
        "The Lord St. Simon marriage, and its curious termination, have long ceased to be a subject of interest in those exalted " +
        "circles in which the unfortunate bridegroom moves.";

    private const string Drama =
        "Fresh scandals have eclipsed it, and their more piquant details have drawn the gossips away from this four-year-old drama.";

    private const string BakerStreet =
        "It was a few weeks before my own marriage, during the days when I was still sharing rooms with Holmes in Baker Street, " +
        "that he came home from an afternoon stroll to find a letter on the table waiting for him.";

    /// <summary>The test document: a heading, two paragraphs (one with a link), a picture, a table's first row and a last paragraph.</summary>
    private static FakeDocument TestDocument() => new FakeDocument(new ScreenPoint(WordPlace.Left + 300, WordPlace.Top + 200))
        .Paragraph("The Adventure of the Noble Bachelor")
        .Paragraph($"{Termination} {Drama}")
        .Paragraph(BakerStreet).Link("Baker Street")
        .Picture(600, 120)
        .Paragraph("The jezail bullet throbbed with dull persistence.", end: "\a")
        .Paragraph("Here is a very fashionable epistle, I remarked.", end: "\a\a");

    /// <summary>The tray app with a fake desktop that shows Word with a document, the pointer already over it.</summary>
    /// <param name="picture">What the window shows, for the screen to be read where Word gives no text; none by default.</param>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeDocument Document)> WordAsync(
        FakeDocument? document = null, string? picture = null)
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        document ??= TestDocument();
        desktop.AddWindow("WINWORD.EXE", WordPlace, picture, title: "Noble Bachelor - Word", document: document);
        await PointerOverAsync(tray, WordPlace.Left + 50, WordPlace.Top + 50);
        return (tray, desktop, document);
    }

    private static (HookAnswer Press, HookAnswer Release) CtrlClick(FakeDesktop desktop, ScreenPoint at) => desktop.CtrlClick(at.X, at.Y);

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_word_in_Word_is_swallowed_and_looked_up_in_its_sentence_as_Words_own_text_has_it()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor("termination", "termination", "termination"));

        var (press, release) = CtrlClick(desktop, document.On("termination", 4));
        await desktop.ReplyAsync(id: 1);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        // The window shows no picture: the sentence is Word's own text. "St." ends no sentence.
        Assert.EndsWith($"<sentence>{Marked(Termination, "termination")}</sentence>", ReadersTurn(tray, 0));
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("Word", lookup["reading_app"]);
        Assert.Equal("termination", lookup["pointed_word"]);
    }

    /// <summary>
    /// Word's text is exact, so its sentences end as the extension ends a page's: at a full stop
    /// before a word that doesn't start in lower case, but not after a title or an initial.
    /// </summary>
    [ReadsTextTheory]
    [InlineData("Tuesday", "Mr. Holmes came home at five p.m. on Tuesday.")]
    [InlineData("no", "He said no.")]
    [InlineData("pears", "She bought pears, apples, etc. at the market.")]
    [InlineData("Street", "Lord St. Simon lived in Baker Street.")]
    public async Task Words_sentences_end_as_the_extension_ends_a_pages(string word, string sentence)
    {
        var document = new FakeDocument(new ScreenPoint(WordPlace.Left + 300, WordPlace.Top + 200)).Paragraph(
            "Mr. Holmes came home at five p.m. on Tuesday. He said no. She bought pears, apples, etc. at the market. " +
            "Lord St. Simon lived in Baker Street. Nobody knew why.");
        var (tray, desktop, _) = await WordAsync(document);
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor(word, word, word));

        CtrlClick(desktop, document.On(word));
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith($"<sentence>{Marked(sentence, word)}</sentence>", ReadersTurn(tray, 0));
    }

    /// <summary>A double-click, when on, takes Word's own text too. The window shows no picture, so none is read.</summary>
    [ReadsTextFact]
    public async Task A_double_click_on_a_word_in_Word_looks_it_up_in_Words_own_text()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(doubleClick: true);
        tray.Claude.PlayBack(AnswerFor("termination", "termination", "termination"));

        var at = document.On("termination", 4);
        var answers = desktop.DoubleClick(at.X, at.Y);
        await desktop.ReplyAsync(id: 1);

        Assert.All(answers, answer => Assert.Equal(HookAnswer.LetThrough, answer));
        Assert.EndsWith($"<sentence>{Marked(Termination, "termination")}</sentence>", ReadersTurn(tray, 0));
        Assert.Equal("double-click", Assert.Single(tray.Notebook.Rows("lookup"))["started_by"]);
    }

    /// <summary>A rest on a word in Dictionary Mode takes Word's own text too.</summary>
    [ReadsTextFact]
    public async Task A_rest_on_a_word_in_Word_in_Dictionary_Mode_looks_it_up_in_Words_own_text()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(dictionaryMode: true);
        tray.Claude.PlayBack(AnswerFor("termination", "termination", "termination"));

        var at = document.On("termination", 4);
        desktop.MoveTo(at.X, at.Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(700));
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith($"<sentence>{Marked(Termination, "termination")}</sentence>", ReadersTurn(tray, 0));
        Assert.Equal("dictionary-mode", Assert.Single(tray.Notebook.Rows("lookup"))["started_by"]);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_word_in_a_link_looks_it_up_and_the_link_does_not_open_nor_Word_select_its_sentence()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor("Baker", "Baker Street", "Baker Street"));

        CtrlClick(desktop, document.On("Baker Street", 2));
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith($"<sentence>{Marked(BakerStreet, "Baker")}</sentence>", ReadersTurn(tray, 0));
        Assert.Equal(0, document.LinksOpened);
        Assert.Null(document.Selected);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_leaves_what_the_reader_selected_in_Word_as_it_was()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor("piquant", "piquant", "piquant"));
        document.Select("an afternoon stroll");

        CtrlClick(desktop, document.On("piquant"));
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith($"<sentence>{Marked(Drama, "piquant")}</sentence>", ReadersTurn(tray, 0));
        Assert.Equal("an afternoon stroll", document.Selected);
    }

    /// <summary>
    /// Word gives no text on a picture: the screen is read there, as in any reading app. The
    /// window shows page 6 as Foxit drew it, as if it were a picture in the document.
    /// </summary>
    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_picture_in_Word_reads_the_word_off_the_screen()
    {
        var document = new FakeDocument(new ScreenPoint(WordPlace.Left + 100, WordPlace.Top + 100)).Picture(1700, 900);
        var (tray, desktop, _) = await WordAsync(document, FakeDesktop.Picture("foxit-page-6.png"));
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClick(desktop, new ScreenPoint(WordPlace.Left + AstrakhanX, WordPlace.Top + AstrakhanY));
        await desktop.ReplyAsync(id: 1);

        Assert.Equal(1, desktop.DocumentTextsAsked);
        Assert.EndsWith($"<sentence>{Marked(AstrakhanSentence, "astrakhan")}</sentence>", ReadersTurn(tray, 0));
    }

    /// <summary>Word busy for longer than the Lookup waits (a dialog of its own open, say): the screen is read.</summary>
    [ReadsTextFact]
    public async Task Word_too_busy_to_give_its_text_in_time_has_the_screen_read()
    {
        // "termination" is laid out where the window's picture shows "astrakhan".
        var astrakhan = new ScreenPoint(WordPlace.Left + AstrakhanX, WordPlace.Top + AstrakhanY);
        var column = Termination.IndexOf("termination", StringComparison.Ordinal);
        var document = new FakeDocument(new ScreenPoint(
            astrakhan.X - column * FakeDocument.CharacterWidth - FakeDocument.CharacterWidth / 2, astrakhan.Y - FakeDocument.LineHeight / 2))
            .Paragraph(Termination);
        document.Busy = TimeSpan.FromSeconds(3);
        var (tray, desktop, _) = await WordAsync(document, FakeDesktop.Picture("foxit-page-6.png"));
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClick(desktop, astrakhan);
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith($"<sentence>{Marked(AstrakhanSentence, "astrakhan")}</sentence>", ReadersTurn(tray, 0));
    }

    [ReadsTextTheory]
    [InlineData("home.", 4)]        // a full stop
    [InlineData("home.", 5)]        // the paragraph's end mark, just after its last word
    [InlineData("Room 1234", 4)]    // a space
    [InlineData("1234", 1)]         // a number
    public async Task A_Ctrl_click_on_Words_text_but_on_no_word_starts_nothing_and_the_screen_there_is_not_read(string text, int character)
    {
        const string Paragraph = "Room 1234, then home.";
        // The paragraph is laid out so that the character stands where the window's picture shows
        // "astrakhan": were the screen read there, that word would be looked up.
        var astrakhan = new ScreenPoint(WordPlace.Left + AstrakhanX, WordPlace.Top + AstrakhanY);
        var column = Paragraph.IndexOf(text, StringComparison.Ordinal) + character;
        var document = new FakeDocument(new ScreenPoint(
            astrakhan.X - column * FakeDocument.CharacterWidth - FakeDocument.CharacterWidth / 2, astrakhan.Y - FakeDocument.LineHeight / 2))
            .Paragraph(Paragraph);
        var (tray, desktop, _) = await WordAsync(document, FakeDesktop.Picture("foxit-page-6.png"));
        await using var _ = tray;
        Assert.Equal(astrakhan, document.On(text, character));

        var (press, release) = CtrlClick(desktop, astrakhan);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_split_Expression_lights_up_where_Word_draws_its_words()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack("""
            EXPRESSION: drawn away — draw someone away
            HIGHLIGHT: drawn | away
            PRONUNCIATION: /drɔː əˈweɪ/
            KIND: phrasal verb
            MEANING: توجه کسی را از چیزی برگرداندن.
            EQUIVALENTS: «دور کردن»
            """);
        CtrlClick(desktop, document.On("drawn"));
        var reply = await desktop.ReplyAsync(id: 1);

        // The panel's page lights up what the HIGHLIGHT line names in the sentence it was sent.
        desktop.FromPanel(new { type = "light-up", id = 1, spans = LineEvent(reply, "HIGHLIGHT").GetProperty("spans") });
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal([.. document.PlacesOf("drawn"), .. document.PlacesOf("away")], desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task Only_Word_is_asked_for_its_text()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal(0, desktop.DocumentTextsAsked);
    }

    private static string Marked(string sentence, string word)
    {
        var at = sentence.IndexOf(word, StringComparison.Ordinal);
        return $"{sentence[..at]}[[{word}]]{sentence[(at + word.Length)..]}";
    }
}
