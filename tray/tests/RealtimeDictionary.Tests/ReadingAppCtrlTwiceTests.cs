using System.Text.RegularExpressions;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Ctrl pressed twice, alone, while a Windows reading app is in front: Dictionary Mode turns on
/// or off, and a short notice by the pointer says so, in the Explanation Language, with the
/// page's own words. Ctrl always reaches the reading app. The test's clock says how quick the
/// presses are.
/// </summary>
public class ReadingAppCtrlTwiceTests
{
    /// <summary>Where the pointer is: <see cref="FoxitOnPage6.StartAsync"/> brings it over Foxit there.</summary>
    private static readonly ScreenPoint Pointer = new(Place.Left + 400, Place.Top + 400);

    [ReadsTextFact]
    public async Task Ctrl_twice_turns_Dictionary_Mode_on_and_says_so_by_the_pointer()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        var answers = CtrlTwice(tray);

        Assert.All(answers, answer => Assert.Equal(HookAnswer.LetThrough, answer));
        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.True(tray.Server.Settings.Switches.DictionaryMode);
        Assert.Equal(new PointerNotice("حالت دیکشنری روشن شد", RightToLeft: true, Pointer), Assert.Single(desktop.Notices));
        Assert.Contains(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "dictionary-mode" && (string?)row["value"] == "true");
    }

    [ReadsTextFact]
    public async Task Ctrl_twice_again_turns_it_off_and_says_so_where_the_pointer_is_now()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(dictionaryMode: true);
        desktop.MoveTo(900, 300);

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.False(tray.Server.Settings.Switches.DictionaryMode);
        Assert.Equal(new PointerNotice("حالت دیکشنری خاموش شد", RightToLeft: true, new ScreenPoint(900, 300)), Assert.Single(desktop.Notices));
    }

    [ReadsTextFact]
    public async Task The_notice_is_in_the_Explanation_Language()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Choices.Set(explanationLanguage: "English");

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.Equal(new PointerNotice("Dictionary Mode is on", RightToLeft: false, Pointer), Assert.Single(desktop.Notices));
    }

    [ReadsTextFact]
    public async Task While_paused_it_turns_on_all_the_same_and_the_notice_says_the_dictionary_is_paused()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(paused: true);

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.True(tray.Server.Settings.Switches.DictionaryMode);
        Assert.Equal("حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است", Assert.Single(desktop.Notices).Text);
    }

    /// <summary>The notice by the pointer has the words of the page's own notice (the extension's main.js), in each Explanation Language.</summary>
    [ReadsTextTheory]
    [InlineData("Persian", "on")]
    [InlineData("Persian", "onButPaused")]
    [InlineData("Persian", "off")]
    [InlineData("English", "on")]
    [InlineData("English", "onButPaused")]
    [InlineData("English", "off")]
    public async Task The_notices_words_are_the_pages(string language, string notice)
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Choices.Set(explanationLanguage: language);
        tray.Server.Settings.Switches.Set(paused: notice == "onButPaused", dictionaryMode: notice == "off");

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        var shown = Assert.Single(desktop.Notices);
        Assert.Equal(PagesNotice(language, notice), shown.Text);
        Assert.Equal(language == "Persian", shown.RightToLeft);
    }

    [ReadsTextTheory]
    [InlineData("Ctrl+C")]
    [InlineData("Ctrl+wheel")]
    [InlineData("Ctrl+right-click")]
    public async Task Ctrl_held_for_a_key_the_wheel_or_a_click_reaches_the_reading_app_and_flips_nothing(string with)
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        // Ctrl tapped once, then held with something else, then tapped once more: no two taps in a row.
        var answers = new List<HookAnswer>();
        answers.AddRange(Tap(desktop));
        tray.Clock.Advance(TimeSpan.FromMilliseconds(100));
        answers.Add(desktop.Key(FakeDesktop.LeftCtrl, down: true));
        switch (with)
        {
            case "Ctrl+C":
                answers.AddRange(Tap(desktop, 'C'));
                break;
            case "Ctrl+wheel":
                answers.Add(desktop.Mouse(MouseAction.Wheel, Pointer.X, Pointer.Y));
                break;
            case "Ctrl+right-click":
                answers.Add(desktop.Mouse(MouseAction.RightDown, Pointer.X, Pointer.Y));
                answers.Add(desktop.Mouse(MouseAction.RightUp, Pointer.X, Pointer.Y));
                break;
        }
        answers.Add(desktop.Key(FakeDesktop.LeftCtrl, down: false));
        tray.Clock.Advance(TimeSpan.FromMilliseconds(100));
        answers.AddRange(Tap(desktop));

        Assert.All(answers, answer => Assert.Equal(HookAnswer.LetThrough, answer));
        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task A_key_between_the_two_taps_flips_nothing()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        Tap(desktop);
        Tap(desktop, FakeDesktop.DownArrow);
        Tap(desktop);

        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task A_second_Ctrl_later_than_the_double_click_time_flips_nothing()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        Tap(desktop);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(501));
        Tap(desktop);

        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task Ctrl_held_longer_than_the_double_click_time_is_no_tap()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(501));
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(100));
        Tap(desktop);

        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task Two_taps_as_slow_as_the_double_click_time_allows_flip_it()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        // As a double-click is counted: the second pressed 500 ms after the first, and each let go
        // within 500 ms of its press, the second held long enough for Windows to repeat it.
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(200));
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(300));
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(200));
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(100));
        desktop.Key(FakeDesktop.LeftCtrl, down: false);

        await WaitUntilAsync(() => tray.Server.Settings.Switches.DictionaryMode);
    }

    [ReadsTextTheory]
    [InlineData("chrome.exe")]     // the extension has its own Ctrl twice there
    [InlineData("explorer.exe")]   // no reading app
    public async Task Ctrl_twice_in_front_of_any_other_program_flips_nothing(string programFile)
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        var other = desktop.AddWindow(programFile, new ScreenRect(2100, 50, 2500, 400));
        desktop.ComesToTheFront(other);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        CtrlTwice(tray);

        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task Ctrl_twice_in_front_of_a_reading_app_turned_off_flips_nothing()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.ReadingApps.Switch("FoxitPDFReader.exe", on: false);

        CtrlTwice(tray);

        await AssertNothingFlippedAsync(tray);
    }

    [ReadsTextFact]
    public async Task A_reading_app_that_came_to_the_front_where_the_pointer_never_was_hears_Ctrl_twice()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var thorium = desktop.AddWindow("Thorium.exe", new ScreenRect(0, 0, 1200, 900));
        desktop.ComesToTheFront(thorium);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.True(tray.Server.Settings.Switches.DictionaryMode);
        // The hooks never heard the mouse: the notice stands in the middle of the window.
        Assert.Equal(new ScreenPoint(600, 450), Assert.Single(desktop.Notices).Pointer);
    }

    [ReadsTextFact]
    public async Task A_reading_app_in_front_where_the_pointer_never_was_and_no_word_of_it_came_hears_Ctrl_twice()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        // In front before the app was listening: Windows never said it came to the front.
        desktop.AddWindow("Thorium.exe", new ScreenRect(0, 0, 1200, 900));

        desktop.Press(FakeDesktop.LeftCtrl);
        await tray.Server.ReadingApps!.WorkDoneAsync();
        tray.Clock.Advance(TimeSpan.FromMilliseconds(150));
        desktop.Press(FakeDesktop.LeftCtrl);

        await WaitUntilAsync(() => !desktop.Notices.IsEmpty);
        Assert.True(tray.Server.Settings.Switches.DictionaryMode);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_let_go_where_the_hooks_never_heard_it_is_no_Ctrl_held()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;

        // Pressed, then let go on the lock screen (Win+L), where the hooks hear nothing.
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.LetGoUnheard(FakeDesktop.LeftCtrl);
        tray.Clock.Advance(TimeSpan.FromSeconds(5));
        CtrlTwice(tray);

        await WaitUntilAsync(() => tray.Server.Settings.Switches.DictionaryMode);
    }

    [ReadsTextFact]
    public async Task Turning_it_off_closes_the_panel()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(dictionaryMode: true);
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 200, left = 1572, top = 16 });
        Assert.True(desktop.PanelShown);

        CtrlTwice(tray);

        await WaitUntilAsync(() => !desktop.PanelShown);
        Assert.False(tray.Server.Settings.Switches.DictionaryMode);
    }

    /// <summary>A key pressed and let go at once; what the hooks answered to each.</summary>
    private static HookAnswer[] Tap(FakeDesktop desktop, int key = FakeDesktop.LeftCtrl)
    {
        var (down, up) = desktop.Press(key);
        return [down, up];
    }

    /// <summary>Dictionary Mode is as it was, and no notice was shown, once the reading side has done all it was handed.</summary>
    private static async Task AssertNothingFlippedAsync(TrayUnderTest tray)
    {
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.False(tray.Server.Settings.Switches.DictionaryMode);
        Assert.Empty(tray.Desktop!.Notices);
    }

    /// <summary>The page's own notice, as the extension's main.js has it: DICTIONARY_MODE_NOTICES[language][notice].</summary>
    private static string PagesNotice(string language, string notice)
    {
        var mainJs = File.ReadAllText(Path.Combine(RepoFolder.Root, "extension", "src", "content", "main.js"));
        var notices = Regex.Match(mainJs, @"const DICTIONARY_MODE_NOTICES = .*?\n\}\);", RegexOptions.Singleline).Value;
        var inLanguage = Regex.Match(notices, $@"\b{language}: \{{(?<words>.*?)\}}", RegexOptions.Singleline).Groups["words"].Value;
        var words = Regex.Match(inLanguage, $@"\b{notice}: '(?<text>[^']*)'").Groups["text"];
        Assert.True(words.Success, $"main.js has no {language} {notice} notice.");
        return words.Value;
    }

    /// <summary>Ctrl pressed and let go twice, quickly; what the hooks answered to each press and release.</summary>
    private static HookAnswer[] CtrlTwice(TrayUnderTest tray)
    {
        var desktop = tray.Desktop!;
        var first = desktop.Press(FakeDesktop.LeftCtrl);
        tray.Clock.Advance(TimeSpan.FromMilliseconds(150));
        var second = desktop.Press(FakeDesktop.LeftCtrl);
        return [first.Down, first.Up, second.Down, second.Up];
    }
}
