using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Dictionary Mode in a Windows reading app, when the reader has turned it on: the pointer moves
/// and then rests about 0.7 s on a word, and the word is looked up. The test's clock says when
/// the pointer has rested long enough.
/// </summary>
public class ReadingAppDictionaryModeTests
{
    private static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(700);

    private static readonly int X = Place.Left + AstrakhanX, Y = Place.Top + AstrakhanY;

    [ReadsTextFact]
    public async Task A_rest_on_a_word_looks_it_up()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        Assert.Equal(HookAnswer.LetThrough, desktop.MoveTo(X, Y));
        tray.Clock.Advance(Rest);

        await desktop.ReplyAsync(id: 1);
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("astrakhan", lookup["pointed_word"]);
        Assert.Equal("dictionary-mode", lookup["started_by"]);
    }

    [ReadsTextFact]
    public async Task A_rest_shorter_than_that_starts_nothing_yet()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest - TimeSpan.FromMilliseconds(100));
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.Equal(0, desktop.PicturesTaken);

        tray.Clock.Advance(TimeSpan.FromMilliseconds(100));
        await desktop.ReplyAsync(id: 1);
    }

    [ReadsTextFact]
    public async Task A_drift_of_a_few_pixels_is_still_a_rest_and_a_move_further_starts_it_again()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(400));
        desktop.MoveTo(X + 4, Y - 4);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(300));
        await desktop.ReplyAsync(id: 1);

        // Further on the same word, after an empty space: the rest counts from there.
        desktop.MoveTo(EmptyX, EmptyY);
        tray.Clock.Advance(Rest);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(400));
        desktop.MoveTo(X + 5, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(400));
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.Single(desktop.SentToPanel, IsOpen);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(300));
        await desktop.ReplyAsync(id: 2);
    }

    [ReadsTextFact]
    public async Task A_rest_on_empty_space_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;

        desktop.MoveTo(EmptyX, EmptyY);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_second_rest_on_the_same_word_starts_nothing_until_the_pointer_rested_elsewhere()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await desktop.ReplyAsync(id: 1);

        // Off the word for a moment, too short to rest, and back on another letter of it.
        desktop.MoveTo(X + 40, Y + 30);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(200));
        desktop.MoveTo(X + 20, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.Single(desktop.SentToPanel, IsOpen);

        // After a rest on empty space, the word is looked up again: a repeat, with no new call.
        desktop.MoveTo(EmptyX, EmptyY);
        tray.Clock.Advance(Rest);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        var repeat = await desktop.ReplyAsync(id: 2);
        Assert.True(repeat[0].GetProperty("repeat").GetBoolean());
        Assert.Single(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task A_rest_on_the_same_place_after_the_text_moved_looks_up_what_is_there_now()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await desktop.ReplyAsync(id: 1);

        // The down arrow may have scrolled another word under the pointer (here the page stays as it was).
        desktop.Press(FakeDesktop.DownArrow);
        desktop.MoveTo(X + 10, Y);
        tray.Clock.Advance(Rest);

        await desktop.ReplyAsync(id: 2);
    }

    [ReadsTextFact]
    public async Task A_rest_on_the_word_of_a_Ctrl_click_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        desktop.MoveTo(X + 10, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Single(desktop.SentToPanel, IsOpen);
    }

    [ReadsTextFact]
    public async Task A_rest_on_the_panel_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await desktop.ReplyAsync(id: 1);
        desktop.MoveTo(EmptyX, EmptyY);
        tray.Clock.Advance(Rest);
        // The panel stands over the word, as a card may.
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 200, left = AstrakhanX - 100, top = AstrakhanY - 50 });
        Assert.True(desktop.PanelAt?.Contains(new ScreenPoint(X, Y)));

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Single(desktop.SentToPanel, IsOpen);
        Assert.True(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task A_rest_over_a_reading_app_that_is_not_in_front_looks_the_word_up()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        // Notepad, in front, beside Foxit.
        desktop.AddWindow("notepad.exe", new ScreenRect(2100, 50, 2500, 400));

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);

        await desktop.ReplyAsync(id: 1);
    }

    [ReadsTextFact]
    public async Task A_button_held_down_is_no_rest()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;

        // The reader drags across the text to select it, and holds still at its end.
        desktop.Mouse(MouseAction.LeftDown, X - 60, Y);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        desktop.Mouse(MouseAction.LeftUp, X, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_button_let_go_where_the_hooks_never_heard_it_holds_no_rest_off()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        // Pressed, then let go on the lock screen (Win+L), where the hooks hear nothing.
        desktop.Mouse(MouseAction.LeftDown, EmptyX, EmptyY);
        desktop.LetGoUnheard(0x01);
        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);

        await desktop.ReplyAsync(id: 1);
    }

    [ReadsTextTheory]
    [InlineData("key")]
    [InlineData("wheel")]
    [InlineData("click")]
    public async Task A_key_the_wheel_or_a_click_ends_the_rest(string what)
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(300));
        switch (what)
        {
            case "key": desktop.Press(FakeDesktop.DownArrow); break;
            case "wheel": desktop.Mouse(MouseAction.Wheel, X, Y); break;
            case "click": desktop.Click(X, Y); break;
        }
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task Nothing_starts_with_Dictionary_Mode_turned_off()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task Nothing_starts_once_the_app_is_paused_while_the_pointer_rests()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;

        desktop.MoveTo(X, Y);
        tray.Server.Settings.Switches.Set(paused: true);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task Nothing_starts_in_a_reading_app_turned_off()
    {
        var (tray, desktop, _) = await StartWithDictionaryModeAsync();
        await using var _ = tray;
        tray.Server.Settings.ReadingApps.Switch("FoxitPDFReader.exe", on: false);

        desktop.MoveTo(X, Y);
        tray.Clock.Advance(Rest);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    /// <summary>A margin of the Foxit page: no word there.</summary>
    private static readonly int EmptyX = Place.Left + 1780, EmptyY = Place.Top + 600;

    private static bool IsOpen(System.Text.Json.JsonElement message) => message.GetProperty("type").GetString() == "open";

    /// <summary>The tray app with Foxit on page 6, the pointer over it, and Dictionary Mode turned on.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> StartWithDictionaryModeAsync()
    {
        var started = await StartAsync();
        started.Tray.Server.Settings.Switches.Set(dictionaryMode: true);
        return started;
    }
}
