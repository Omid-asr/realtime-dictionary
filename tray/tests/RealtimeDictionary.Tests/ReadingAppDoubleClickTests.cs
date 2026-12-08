using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// A double-click on a word in a Windows reading app, when the reader has turned double-click
/// on: the reading app gets both clicks and selects the word as usual, and the word is looked
/// up from the window's picture taken at the first click, before the selection's colour came.
/// </summary>
public class ReadingAppDoubleClickTests
{
    private static readonly int X = Place.Left + AstrakhanX, Y = Place.Top + AstrakhanY;

    [ReadsTextFact]
    public async Task A_double_click_on_a_word_reaches_the_reading_app_and_looks_the_word_up()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        var answers = desktop.DoubleClick(X, Y);

        Assert.All(answers, answer => Assert.Equal(HookAnswer.LetThrough, answer));
        await desktop.ReplyAsync(id: 1);
        Assert.EndsWith($"<sentence>{AstrakhanSentence.Replace("astrakhan", "[[astrakhan]]")}</sentence>", ReadersTurn(tray, 0));
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("double-click", lookup["started_by"]);
        Assert.Equal("Foxit", lookup["reading_app"]);
    }

    /// <summary>
    /// Foxit shows the word selected once the second click reaches it; its colour made text
    /// recognition misread 3 words of 8. The picture taken at the first click has none.
    /// </summary>
    [ReadsTextFact]
    public async Task The_word_is_read_off_the_picture_taken_at_the_first_click()
    {
        var (tray, desktop, foxit) = await StartWithDoubleClickAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.Click(X, Y);
        await WaitUntilAsync(() => desktop.PicturesTaken == 1);
        // From here on Foxit shows another page: a reading of it now finds no word under the pointer.
        desktop.Redrawn(foxit, FakeDesktop.Picture("foxit-cover.png"));
        desktop.Click(X, Y);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal("astrakhan", Assert.Single(tray.Notebook.Rows("lookup"))["pointed_word"]);
        Assert.Equal(1, desktop.PicturesTaken);
    }

    [ReadsTextFact]
    public async Task A_click_with_no_second_soon_enough_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;

        desktop.Click(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(501));
        desktop.Click(X, Y);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_second_click_soon_enough_but_too_far_from_the_first_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;

        desktop.Click(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(200));
        desktop.Click(X + 3, Y);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_double_click_as_slow_and_as_far_apart_as_Windows_allows_looks_the_word_up()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.Click(X, Y);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(500));
        desktop.Click(X + 2, Y - 2);

        await desktop.ReplyAsync(id: 1);
        Assert.Equal("double-click", Assert.Single(tray.Notebook.Rows("lookup"))["started_by"]);
    }

    [ReadsTextFact]
    public async Task A_double_click_on_empty_space_starts_nothing()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;

        desktop.DoubleClick(Place.Left + 1780, Place.Top + 600);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task With_double_click_turned_off_a_double_click_is_only_the_reading_apps()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        Assert.All(desktop.DoubleClick(X, Y), answer => Assert.Equal(HookAnswer.LetThrough, answer));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task Nothing_starts_while_the_app_is_paused()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(paused: true);

        desktop.DoubleClick(X, Y);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task Nothing_starts_in_a_reading_app_turned_off()
    {
        var (tray, desktop, _) = await StartWithDoubleClickAsync();
        await using var _ = tray;
        tray.Server.Settings.ReadingApps.Switch("FoxitPDFReader.exe", on: false);

        Assert.All(desktop.DoubleClick(X, Y), answer => Assert.Equal(HookAnswer.LetThrough, answer));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    [ReadsTextFact]
    public async Task A_double_click_in_any_other_program_is_its_own()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        tray.Server.Settings.Switches.Set(doubleClick: true);
        desktop.AddWindow("explorer.exe", Place, FakeDesktop.Picture("foxit-page-6.png"));
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);

        desktop.DoubleClick(X, Y);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        AssertNothingStarted(tray);
    }

    /// <summary>The tray app with Foxit on page 6, the pointer over it, and double-click turned on.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> StartWithDoubleClickAsync()
    {
        var started = await StartAsync();
        started.Tray.Server.Settings.Switches.Set(doubleClick: true);
        return started;
    }
}
