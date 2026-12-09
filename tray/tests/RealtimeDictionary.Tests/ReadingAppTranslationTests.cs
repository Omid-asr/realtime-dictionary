using System.Drawing;
using System.Text.Json;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Translations in the Windows reading apps: the reader selects text the usual way, then
/// Ctrl+clicks on the selection, and the panel streams its Persian as on a web page. In Word the
/// selection comes from Word itself; elsewhere a selection colour under the click and a sign
/// that the reader made a selection there make the app copy, and put the clipboard back after.
/// </summary>
public class ReadingAppTranslationTests
{
    private const string InPersian = "ازدواج لرد سنت سایمون، و پایان عجیبش.";

    private static readonly ScreenRect WordPlace = new(100, 50, 100 + 1938, 50 + 1038);

    private const string Termination =
        "The Lord St. Simon marriage, and its curious termination, have long ceased to be a subject of interest in those exalted " +
        "circles in which the unfortunate bridegroom moves.";

    private const string Drama =
        "Fresh scandals have eclipsed it, and their more piquant details have drawn the gossips away from this four-year-old drama.";

    /// <summary>Word showing a paragraph of the test book, its window titled as Word titles it, the pointer over it.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeDocument Document)> WordAsync()
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var document = new FakeDocument(new ScreenPoint(WordPlace.Left + 300, WordPlace.Top + 200))
            .Paragraph("The Adventure of the Noble Bachelor")
            .Paragraph($"{Termination} {Drama}");
        desktop.AddWindow("WINWORD.EXE", WordPlace, title: "Noble Bachelor - Word", document: document);
        await PointerOverAsync(tray, WordPlace.Left + 50, WordPlace.Top + 50);
        return (tray, desktop, document);
    }

    private static (HookAnswer Press, HookAnswer Release) CtrlClick(FakeDesktop desktop, ScreenPoint at) => desktop.CtrlClick(at.X, at.Y);

    /// <summary>What the panel's page was told when it opened.</summary>
    private static JsonElement Opened(FakeDesktop desktop) => desktop.SentToPanel.First(m => TypeOf(m) == "open");

    [ReadsTextFact]
    public async Task A_Ctrl_click_inside_a_selection_of_several_words_in_Word_translates_Words_own_selection()
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        document.Select("The Lord St. Simon marriage, and its curious termination");

        var (press, release) = CtrlClick(desktop, document.On("curious", 2));
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(reply));
        // The document's name stands for the page's title.
        Assert.Equal(
            "<page_title>Noble Bachelor</page_title>\n<text>\nThe Lord St. Simon marriage, and its curious termination\n</text>",
            ReadersTurn(tray, 0));
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Equal("The Lord St. Simon marriage, and its curious termination", document.Selected);
        // Word's own text: nothing copied, the clipboard never touched.
        Assert.Empty(desktop.CopiesSent);
        Assert.Equal(0, desktop.ClipboardPutBack);
    }

    /// <summary>A Ctrl+click outside the selection, or inside a selection of one word, is a Lookup of the word there; the selection stays.</summary>
    [ReadsTextTheory]
    [InlineData("its curious termination", "piquant")]   // outside the selection
    [InlineData("termination,", "termination")]          // one word selected, with its comma
    public async Task A_Ctrl_click_in_Word_outside_the_selection_or_on_a_selection_of_one_word_is_a_Lookup(string selected, string clicked)
    {
        var (tray, desktop, document) = await WordAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor(clicked, clicked, clicked));
        document.Select(selected);

        CtrlClick(desktop, document.On(clicked, 2));
        await desktop.ReplyAsync(id: 1);

        Assert.False(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal(clicked, Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
        Assert.Equal(selected, document.Selected);
    }

    /// <summary>"Heavy bands of astrakhan … flaming beryl." on page 6 in Foxit, as its lines are drawn there, in the picture's pixels.</summary>
    private static readonly Rectangle[] AstrakhanSentenceLines = [new(180, 710, 1622, 40), new(180, 750, 1622, 40), new(180, 790, 734, 40)];

    /// <summary>"Boots", just after that sentence on its last line, in the picture's pixels.</summary>
    private const int BootsX = 963, BootsY = 810;

    /// <summary>The reader copied this before, in some program of their own.</summary>
    private static readonly ClipboardContents CopiedBefore = ClipboardContents.OfText("a note copied before");

    /// <summary>
    /// The tray app with Foxit on page 6, the sentence of "astrakhan" selected there in the
    /// selection's colour, and the pointer over it; something the reader copied before is on the clipboard.
    /// </summary>
    /// <param name="copies">What a Ctrl+C in Foxit puts on the clipboard; null for nothing.</param>
    /// <param name="selected">Where the selection's colour is, in the picture's pixels; by default the sentence's lines.</param>
    /// <param name="copiesInSteps">Whether a Ctrl+C writes the copy in steps, as Acrobat does.</param>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> FoxitAsync(
        ClipboardContents? copies, Color? colour = null, Rectangle[]? selected = null, bool copiesInSteps = false)
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.CopiedByTheReader(CopiedBefore);
        var picture = SelectedPictures.Of("foxit-page-6.png", colour ?? SelectedPictures.SelectionBlue, selected ?? AstrakhanSentenceLines);
        var foxit = desktop.AddWindow(
            "FoxitPDFReader.exe", Place, picture, title: "Sherlock Holmes - Foxit PDF Reader", copies: copies, copiesInSteps: copiesInSteps);
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        return (tray, desktop, foxit);
    }

    /// <summary>The reader selects the sentence of "astrakhan" by dragging across it, as Foxit then shows it.</summary>
    private static void DragAcrossTheSentence(FakeDesktop desktop) =>
        desktop.Drag(Place.Left + 190, Place.Top + 725, Place.Left + 1000, Place.Top + 810);

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_text_selected_by_a_drag_translates_its_copy_and_puts_the_clipboard_back()
    {
        var (tray, desktop, foxit) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        DragAcrossTheSentence(desktop);

        var (press, release) = CtrlClickAstrakhan(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(reply));
        Assert.Equal($"<page_title>Sherlock Holmes</page_title>\n<text>\n{AstrakhanSentence}\n</text>", ReadersTurn(tray, 0));
        Assert.Equal([foxit.Handle], desktop.CopiesSent);
        // What the reader copied before is back, and the history holds only it and Foxit's own copy.
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
        Assert.Equal(["a note copied before", AstrakhanSentence], desktop.ClipboardHistory.Select(c => c.Text));
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    /// <summary>
    /// Acrobat writes a copy in steps: it empties the clipboard, and puts its text there about
    /// 50 ms later. The copy is read once the last step is done, and the clipboard is put back after it.
    /// </summary>
    [ReadsTextFact]
    public async Task A_copy_written_in_steps_is_translated_and_the_clipboard_put_back_after_its_last_step()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence), copiesInSteps: true);
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        DragAcrossTheSentence(desktop);

        CtrlClickAstrakhan(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(reply));
        Assert.Equal($"<page_title>Sherlock Holmes</page_title>\n<text>\n{AstrakhanSentence}\n</text>", ReadersTurn(tray, 0));
        // Well after the copy's last step, what the reader copied before is still back.
        await Task.Delay(FakeDesktop.CopyStepGap * 3);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
    }

    /// <summary>The ways a reader selects text, each in Foxit, before the Ctrl+click.</summary>
    public static TheoryData<string> WaysToSelect => ["a double-click", "a triple-click", "Shift with a click", "Shift with an arrow key"];

    private static void Select(FakeDesktop desktop, string how)
    {
        var (x, y) = (Place.Left + AstrakhanX, Place.Top + AstrakhanY);
        switch (how)
        {
            case "a double-click":
                desktop.DoubleClick(x, y);
                break;
            case "a triple-click":
                desktop.DoubleClick(x, y);
                desktop.Click(x, y);
                break;
            case "Shift with a click":
                desktop.Click(Place.Left + 190, Place.Top + 725);
                desktop.Key(FakeDesktop.LeftShift, down: true);
                desktop.Click(Place.Left + 1000, Place.Top + 810);
                desktop.Key(FakeDesktop.LeftShift, down: false);
                break;
            case "Shift with an arrow key":
                desktop.Click(Place.Left + 190, Place.Top + 725);
                desktop.Key(FakeDesktop.LeftShift, down: true);
                desktop.Press(FakeDesktop.DownArrow);
                desktop.Key(FakeDesktop.LeftShift, down: false);
                break;
        }
    }

    [ReadsTextTheory]
    [MemberData(nameof(WaysToSelect))]
    public async Task Each_way_of_selecting_makes_a_Ctrl_click_on_the_selection_its_Translation(string how)
    {
        var (tray, desktop, foxit) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        Select(desktop, how);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal([foxit.Handle], desktop.CopiesSent);
    }

    /// <summary>
    /// The reader's own highlight is coloured too, but they made no selection in the window, or
    /// none since their last plain click there: a Lookup, with no copy and the clipboard left alone.
    /// </summary>
    [ReadsTextTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Ctrl_click_on_a_highlight_with_no_selection_seen_is_a_Lookup_and_nothing_is_copied(bool clickedAfterADrag)
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence), SelectedPictures.HighlightYellow);
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        if (clickedAfterADrag)
        {
            DragAcrossTheSentence(desktop);
            desktop.Click(Place.Left + BootsX, Place.Top + BootsY);
        }

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal("astrakhan", Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
        Assert.Empty(desktop.CopiesSent);
        Assert.Equal(0, desktop.ClipboardPutBack);
    }

    /// <summary>
    /// The reader selected text, turned the page, and Ctrl+clicks a word of their own highlight
    /// there: the copy brings the selection they left behind, which doesn't hold the word. A Lookup.
    /// </summary>
    [ReadsTextFact]
    public async Task A_Ctrl_click_on_colour_whose_copy_does_not_hold_the_word_clicked_is_a_Lookup()
    {
        var (tray, desktop, _) = await FoxitAsync(
            ClipboardContents.OfText("To Sherlock Holmes she is always the woman. I have seldom heard him mention her under any other name."),
            SelectedPictures.HighlightYellow);
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        DragAcrossTheSentence(desktop);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.False(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal("astrakhan", Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_word_outside_the_selection_is_a_Lookup_and_nothing_is_copied()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(AnswerFor("Boots", "boot", "Boots"));
        DragAcrossTheSentence(desktop);

        desktop.CtrlClick(Place.Left + BootsX, Place.Top + BootsY);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal("Boots", Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
        Assert.Empty(desktop.CopiesSent);
    }

    [ReadsTextFact]
    public async Task A_copy_of_one_word_is_a_Lookup_of_the_word_under_the_point()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText("astrakhan"));
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        desktop.DoubleClick(Place.Left + AstrakhanX, Place.Top + AstrakhanY);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.False(Opened(desktop).GetProperty("translation").GetBoolean());
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(("astrakhan", AstrakhanSentence), (lookup["pointed_word"], lookup["sentence"]));
        Assert.Single(desktop.CopiesSent);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
    }

    /// <summary>What a copy brings that holds no text: nothing at all (refused, a locked PDF), or only a picture.</summary>
    public static TheoryData<string> CopiesWithNoText => ["nothing", "a picture"];

    /// <summary>
    /// A copy that is refused (a locked PDF) or brings only a picture (a scanned page): the panel
    /// says at once, in one line, that the text can't be copied and how to draw a box round it. No model call.
    /// </summary>
    [ReadsTextTheory]
    [MemberData(nameof(CopiesWithNoText))]
    public async Task A_copy_with_no_text_gets_the_line_that_the_text_cant_be_copied_and_the_clipboard_is_put_back(string came)
    {
        var picture = new ClipboardContents([new ClipboardFormat(8, new byte[40])]);   // CF_DIB, a picture's header only
        var (tray, desktop, _) = await FoxitAsync(came == "nothing" ? null : picture);
        await using var _ = tray;
        DragAcrossTheSentence(desktop);

        var (press, release) = CtrlClickAstrakhan(desktop);
        var notice = Assert.Single(await desktop.ReplyAsync(id: 1));

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.Equal(("notice", "cant-be-copied"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("model_call"));
        Assert.Single(desktop.CopiesSent);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
        Assert.Equal(1, desktop.ClipboardPutBack);
    }

    /// <summary>
    /// In Word, the reader selects a picture with text in it (page 6 as Foxit drew it) and
    /// Ctrl+clicks on it: Word gives no text for a picture, so the panel says at once that the
    /// text can't be copied, and how to draw a box round it. No model call, nothing copied.
    /// </summary>
    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_picture_selected_in_Word_gets_the_line_that_the_text_cant_be_copied()
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        await using var _ = tray;
        var desktop = tray.Desktop!;
        var document = new FakeDocument(new ScreenPoint(WordPlace.Left + 100, WordPlace.Top + 100)).Picture(1700, 900);
        desktop.AddWindow("WINWORD.EXE", WordPlace, FakeDesktop.Picture("foxit-page-6.png"), title: "Noble Bachelor - Word", document: document);
        await PointerOverAsync(tray, WordPlace.Left + 50, WordPlace.Top + 50);
        document.SelectPicture();

        var (press, release) = CtrlClick(desktop, new ScreenPoint(WordPlace.Left + AstrakhanX, WordPlace.Top + AstrakhanY));
        var notice = Assert.Single(await desktop.ReplyAsync(id: 1));

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.Equal(("notice", "cant-be-copied"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(desktop.CopiesSent);
    }

    /// <summary>The reader selected in Foxit, then went to another program, and Ctrl+clicks Foxit's selection from there.</summary>
    [ReadsTextFact]
    public async Task A_reading_app_not_in_front_is_brought_to_the_front_before_the_copy()
    {
        var (tray, desktop, foxit) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        DragAcrossTheSentence(desktop);
        var notepad = desktop.AddWindow("notepad.exe", new ScreenRect(2100, 50, 2500, 600));
        desktop.ComesToTheFront(notepad);
        desktop.Click(2300, 300);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal([foxit.Handle], desktop.BroughtToFront);
        Assert.Equal([foxit.Handle], desktop.CopiesSent);
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
    }

    /// <summary>Ctrl+C sent with the reader's Ctrl still down might be another shortcut: the copy waits until it is let go.</summary>
    [ReadsTextFact]
    public async Task The_copy_waits_until_the_reader_lets_go_of_Ctrl()
    {
        var (tray, desktop, foxit) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);
        DragAcrossTheSentence(desktop);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, Place.Left + AstrakhanX, Place.Top + AstrakhanY);
        desktop.Mouse(MouseAction.LeftUp, Place.Left + AstrakhanX, Place.Top + AstrakhanY);
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.Empty(desktop.CopiesSent);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal([foxit.Handle], desktop.CopiesSent);
        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
    }

    /// <summary>A key still held long after the click would make Ctrl+C another shortcut: nothing is copied, and nothing starts.</summary>
    [ReadsTextFact]
    public async Task Ctrl_held_long_after_the_click_copies_nothing_and_starts_nothing()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        DragAcrossTheSentence(desktop);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, Place.Left + AstrakhanX, Place.Top + AstrakhanY);
        desktop.Mouse(MouseAction.LeftUp, Place.Left + AstrakhanX, Place.Top + AstrakhanY);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
        Assert.Empty(desktop.CopiesSent);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
    }

    [ReadsTextFact]
    public async Task The_Kindle_apps_citation_is_taken_off_before_translating()
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        await using var _ = tray;
        var desktop = tray.Desktop!;
        tray.Claude.PlayBack(InPersian);
        // Its page drawn as Foxit drew page 6: only where the selection is counts here.
        desktop.AddWindow(
            "Kindle.exe", Place, SelectedPictures.Of("foxit-page-6.png", SelectedPictures.SelectionBlue, AstrakhanSentenceLines),
            title: "Kindle", documentName: "The Adventures of Sherlock Holmes",
            copies: ClipboardContents.OfText(
                $"{AstrakhanSentence}\r\n\r\nDoyle, Arthur Conan. The Adventures of Sherlock Holmes (p. 6). Kindle Edition. "));
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        DragAcrossTheSentence(desktop);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal($"<page_title>The Adventures of Sherlock Holmes</page_title>\n<text>\n{AstrakhanSentence}\n</text>", ReadersTurn(tray, 0));
    }

    [ReadsTextFact]
    public async Task A_Translations_call_is_in_the_ledger_and_nothing_is_saved()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian, new() { InputTokens = 400, CacheReadTokens = 0, OutputTokens = 900 });
        DragAcrossTheSentence(desktop);

        CtrlClickAstrakhan(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.False(reply[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("translate", "done"), ((string)call["operation"]!, (string)call["outcome"]!));
        // 400 x $2 + 900 x $10, per million = $0.0098
        Assert.Equal(9_800_000L, call["cost_nano_usd"]);
    }

    [ReadsTextFact]
    public async Task A_selection_too_long_to_translate_gets_its_line_and_no_call()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText($"{AstrakhanSentence} {string.Join(' ', Enumerable.Repeat("word", 1501))}"));
        await using var _ = tray;
        DragAcrossTheSentence(desktop);

        CtrlClickAstrakhan(desktop);
        var notice = Assert.Single(await desktop.ReplyAsync(id: 1));

        Assert.Equal(("notice", "too-long"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.Empty(tray.Claude.Requests);
        Assert.Equal("a note copied before", desktop.Clipboard.Text);
    }

    /// <summary>"Couldn't translate this, click to try again" asks again for the same text, with no second copy.</summary>
    [ReadsTextFact]
    public async Task Try_again_after_a_failed_Translation_translates_the_same_text_with_no_second_copy()
    {
        var (tray, desktop, _) = await FoxitAsync(ClipboardContents.OfText(AstrakhanSentence));
        await using var _ = tray;
        tray.Claude.FailWith(System.Net.HttpStatusCode.BadRequest, "invalid_request_error", "messages: text content blocks must be non-empty");
        DragAcrossTheSentence(desktop);
        CtrlClickAstrakhan(desktop);
        Assert.Equal("failed", (await desktop.ReplyAsync(id: 1))[^1].GetProperty("kind").GetString());
        tray.Claude.PlayBack(InPersian);

        desktop.FromPanel(new { type = "retry", id = 1 });
        var again = await desktop.ReplyAsync(id: 2);

        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(again));
        Assert.Equal(ReadersTurn(tray, 0), ReadersTurn(tray, 1));
        Assert.True(desktop.SentToPanel.Last(m => TypeOf(m) == "open").GetProperty("translation").GetBoolean());
        Assert.Single(desktop.CopiesSent);
    }
}
