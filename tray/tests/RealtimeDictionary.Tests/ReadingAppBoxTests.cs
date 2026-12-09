using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The box, for text that can't be copied: in a reading app, the reader holds Ctrl and drags a
/// box round the text, sees its outline while dragging, and on release the text in the box is
/// read off the screen and translated. Esc while dragging cancels it; a drag too small to be a
/// box is a Ctrl+click.
/// </summary>
public class ReadingAppBoxTests
{
    [ReadsTextFact]
    public async Task A_Ctrl_drag_in_a_reading_app_is_swallowed_and_its_outline_follows_the_pointer()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        var from = new ScreenPoint(Place.Left + 300, Place.Top + 400);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        var press = desktop.Mouse(MouseAction.LeftDown, from.X, from.Y);
        var moved = desktop.MoveTo(from.X + 200, from.Y + 60);
        var outlined = desktop.BoxAt;
        desktop.MoveTo(from.X - 50, from.Y + 120);
        var outlinedThen = desktop.BoxAt;
        var release = desktop.Mouse(MouseAction.LeftUp, from.X - 50, from.Y + 120);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        // The pointer's moves reach the reading app, as ever.
        Assert.Equal(HookAnswer.LetThrough, moved);
        Assert.Equal(new ScreenRect(from.X, from.Y, from.X + 200, from.Y + 60), outlined);
        Assert.Equal(new ScreenRect(from.X - 50, from.Y, from.X, from.Y + 120), outlinedThen);
        // Let go, the outline goes.
        Assert.Null(desktop.BoxAt);
    }

    [ReadsTextFact]
    public async Task Esc_while_dragging_cancels_the_box_and_its_release_starts_nothing()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        var from = new ScreenPoint(Place.Left + 300, Place.Top + 400);
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, from.X, from.Y);
        desktop.MoveTo(from.X + 400, from.Y + 100);

        var esc = desktop.Press(FakeDesktop.Esc);
        var outlined = desktop.BoxAt;
        desktop.MoveTo(from.X + 500, from.Y + 150);
        var outlinedAfter = desktop.BoxAt;
        var release = desktop.Mouse(MouseAction.LeftUp, from.X + 500, from.Y + 150);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        // Esc is the box's: the reading app sees neither its press nor its release.
        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), esc);
        Assert.Equal(HookAnswer.Swallow, release);
        Assert.Null(outlined);
        Assert.Null(outlinedAfter);
        AssertNothingStarted(tray);
    }

    private const string InPersian = "«ولش کن. شاید به کمکت نیاز داشته باشم.»";

    /// <summary>The two paragraphs on page 6 in Foxit before "Come in!", as printed; Windows reads the curly quotes as straight ones.</summary>
    private const string TwoParagraphs =
        "\"Never mind him. I may want your help, and so may he. Here he comes. Sit down in that armchair, Doctor, and give us " +
        "your best attention.\"\n\n" +
        "A slow and heavy step, which had been heard upon the stairs and in the passage, paused immediately outside the door. " +
        "Then there was a loud and authoritative tap.";

    /// <summary>Holds Ctrl and drags a box in Foxit between two corners, in the picture's pixels; what the hooks answered to the press and the release.</summary>
    private static (HookAnswer Press, HookAnswer Release) CtrlDrag(FakeDesktop desktop, int fromX, int fromY, int toX, int toY)
    {
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        var press = desktop.Mouse(MouseAction.LeftDown, Place.Left + fromX, Place.Top + fromY);
        desktop.MoveTo(Place.Left + (fromX + toX) / 2, Place.Top + (fromY + toY) / 2);
        desktop.MoveTo(Place.Left + toX, Place.Top + toY);
        var release = desktop.Mouse(MouseAction.LeftUp, Place.Left + toX, Place.Top + toY);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        return (press, release);
    }

    /// <summary>The text the first request to Claude asked to translate.</summary>
    private static string TextSent(TrayUnderTest tray)
    {
        var turn = ReadersTurn(tray, 0);
        var start = turn.IndexOf("<text>\n", StringComparison.Ordinal) + "<text>\n".Length;
        return turn[start..turn.LastIndexOf("\n</text>", StringComparison.Ordinal)];
    }

    /// <summary>What the panel's page was told when it opened.</summary>
    private static System.Text.Json.JsonElement Opened(FakeDesktop desktop) => desktop.SentToPanel.First(m => TypeOf(m) == "open");

    [ReadsTextFact]
    public async Task The_text_in_a_box_over_two_paragraphs_is_read_joined_as_printed_and_translated()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(InPersian);

        CtrlDrag(desktop, 175, 398, 1810, 577);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal([("IN PERSIAN", InPersian)], LinesIn(reply));
        Assert.Equal(TwoParagraphs, TextSent(tray));
        // A Translation: nothing saved, nothing copied.
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(desktop.CopiesSent);
    }

    /// <summary>
    /// A paragraph on page 6 in Foxit at 150%, selected from the start of its first line's text
    /// (after the indent) to the end of its last, as the real Foxit drew it with a locked PDF.
    /// </summary>
    private const string SelectedParagraph =
        "\"Not at all. The 'G' with the small 't' stands for 'Gesellschaft,' which is the German for 'Company.' It is a " +
        "customary contraction like our 'Co.' 'P,' of course, stands for 'Papier.' Now for the 'Eg.' Let us glance at our " +
        "Continental Gazetteer.\" He took down a heavy brown volume from his shelves. \"Eglow, Eglonitz—here we are, " +
        "Egria. It is in a German-speaking country—in Bohemia, not far from Carlsbad. 'Remarkable as being the scene " +
        "of the death of Wallenstein, and for its numerous glass-factories and paper-mills.' Ha, ha, my boy, what do you " +
        "make of that?\" His eyes sparkled, and he sent up a great blue triumphant cloud from his cigarette.";

    /// <summary>
    /// The reader Ctrl+clicked a selection that couldn't be copied, and drags a box round it: the
    /// selection's colour, behind only part of the first and last lines, made text recognition
    /// drop the first line's tall letters and run the last line's words together. Read on an even
    /// ground, it is the paragraph as printed.
    /// </summary>
    [ReadsTextFact]
    public async Task A_box_over_a_selection_is_read_as_printed()
    {
        var tray = await TrayUnderTest.StartAsync(apiKey: TrayUnderTest.TestApiKey, desktop: true);
        await using var _ = tray;
        var desktop = tray.Desktop!;
        var place = new ScreenRect(100, 50, 100 + 1820, 50 + 420);
        desktop.AddWindow("FoxitPDFReader.exe", place, FakeDesktop.Picture("foxit-page-6-selected-at-150.png"));
        await PointerOverAsync(tray, place.Left + 900, place.Top + 200);
        tray.Claude.PlayBack(InPersian);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, place.Left + 87, place.Top + 86);
        desktop.MoveTo(place.Left + 900, place.Top + 200);
        desktop.MoveTo(place.Left + 1741, place.Top + 325);
        desktop.Mouse(MouseAction.LeftUp, place.Left + 1741, place.Top + 325);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal(SelectedParagraph, TextSent(tray));
    }

    /// <summary>A box over the page's empty margin: one line in the panel, and nothing asked.</summary>
    [ReadsTextFact]
    public async Task A_box_with_no_text_gets_its_line_and_no_call()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        var (press, release) = CtrlDrag(desktop, 1820, 300, 1890, 600);
        var notice = Assert.Single(await desktop.ReplyAsync(id: 1));

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.Equal(("notice", "no-text-in-box"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("model_call"));
    }

    /// <summary>The box is only for Translation: a box round one word translates it, and no Lookup starts.</summary>
    [ReadsTextFact]
    public async Task A_box_round_one_word_is_its_Translation_not_a_Lookup()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack("پوست قره‌کل");

        CtrlDrag(desktop, AstrakhanX - 82, AstrakhanY - 16, AstrakhanX + 88, AstrakhanY + 19);
        await desktop.ReplyAsync(id: 1);

        Assert.True(Opened(desktop).GetProperty("translation").GetBoolean());
        Assert.Equal("astrakhan", TextSent(tray));
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    /// <summary>A slightly shaky Ctrl+click, the pointer moving a few pixels between press and release, is a click: a Lookup of the word.</summary>
    [ReadsTextFact]
    public async Task A_drag_too_small_to_be_a_box_is_a_Ctrl_click()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        var (x, y) = (Place.Left + AstrakhanX, Place.Top + AstrakhanY);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        var press = desktop.Mouse(MouseAction.LeftDown, x, y);
        desktop.MoveTo(x + 3, y - 2);
        var outlined = desktop.BoxAt;
        var release = desktop.Mouse(MouseAction.LeftUp, x + 4, y - 4);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.Null(outlined);
        Assert.Equal("astrakhan", Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
    }
}
