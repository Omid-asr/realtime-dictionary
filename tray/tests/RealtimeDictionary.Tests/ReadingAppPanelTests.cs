using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The panel in the Windows reading apps, on a fake desktop: where it stands, the reader
/// dragging it, and the ways it closes. The panel's page is played by the test: what the
/// reading side sends it is recorded, and what it would send back is sent by hand.
/// </summary>
public class ReadingAppPanelTests
{
    /// <summary>Foxit on page 6 with the Lookup of "astrakhan" open in the panel, its answer whole.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> PanelOpenAsync()
    {
        var (tray, desktop, foxit) = await StartAsync();
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        return (tray, desktop, foxit);
    }

    private static bool IsClose(JsonElement message) => message.GetProperty("type").GetString() == "close";

    private static bool IsOpen(JsonElement message) => message.GetProperty("type").GetString() == "open";

    /// <summary>The panel's width in CSS pixels at the medium text size, and its gap from the window's edges and the text (panel.js, panel-position.js).</summary>
    private const double PanelWidth = 350, Gap = 16;

    /// <summary>
    /// Where the browser's rule (placePanel in panel-position.js, which the panel's page runs)
    /// puts a panel the reader never dragged, for what the page was told: by the right edge when
    /// that misses the clicked column, else by the left edge, else as a card by the sentence.
    /// </summary>
    private static string PlaceForTheRule(JsonElement around)
    {
        var column = around.GetProperty("column");
        if (around.GetProperty("width").GetDouble() - Gap - PanelWidth - Gap >= column.GetProperty("right").GetDouble()) return "right";
        if (Gap + PanelWidth + Gap <= column.GetProperty("left").GetDouble()) return "left";
        return "card";
    }

    private static (double Left, double Top, double Right, double Bottom) BoxOf(JsonElement box) =>
        (box.GetProperty("left").GetDouble(), box.GetProperty("top").GetDouble(), box.GetProperty("right").GetDouble(), box.GetProperty("bottom").GetDouble());

    private static bool Holds((double Left, double Top, double Right, double Bottom) outer, (double Left, double Top, double Right, double Bottom) inner) =>
        outer.Left <= inner.Left && outer.Top <= inner.Top && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    /// <summary>
    /// The pages of the test book as the reading apps showed them, and where the panel goes by
    /// each: Acrobat's page stands in the middle of a wide window, with room on its right;
    /// Thorium shows two pages side by side, and the right one is clicked; Foxit's text runs
    /// across the whole window.
    /// </summary>
    [ReadsTextTheory]
    [InlineData("acrobat-page-6.png", "Acrobat.exe", 962, 646, "right")]
    [InlineData("thorium-two-pages.png", "Thorium.exe", 1130, 229, "left")]
    [InlineData("foxit-page-6.png", "FoxitPDFReader.exe", AstrakhanX, AstrakhanY, "card")]
    public async Task The_page_is_told_where_the_clicked_column_sentence_and_word_are_so_that_the_panel_misses_them(
        string picture, string programFile, int x, int y, string place)
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var window = new ScreenRect(200, 100, 200 + 1938, 100 + 1038);
        desktop.AddWindow(programFile, window, FakeDesktop.Picture(picture));
        await PointerOverAsync(tray, window.Left + 400, window.Top + 400);
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.CtrlClick(window.Left + x, window.Top + y);
        await desktop.ReplyAsync(id: 1);

        // In CSS pixels from the reading app's window's top left, as the browser's rule counts in a page.
        var around = desktop.SentToPanel.First(IsOpen).GetProperty("around");
        Assert.Equal((1938.0, 1038.0), (around.GetProperty("width").GetDouble(), around.GetProperty("height").GetDouble()));
        var (word, sentence, column) = (BoxOf(around.GetProperty("word")), BoxOf(around.GetProperty("sentence")), BoxOf(around.GetProperty("column")));
        Assert.True(Holds(word, (x, y, x, y)), $"The word {word} doesn't hold the click.");
        Assert.True(Holds(sentence, word) && Holds(column, sentence), $"{column} ⊇ {sentence} ⊇ {word} doesn't hold.");
        Assert.Equal(place, PlaceForTheRule(around));
    }

    [ReadsTextFact]
    public async Task The_panel_stands_where_its_page_says_in_the_reading_apps_window_and_shows_then()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;
        Assert.False(desktop.PanelShown);   // until the page has measured what it shows

        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 420, left = 1572, top = 16 });

        var at = Place;
        Assert.True(desktop.PanelShown);
        Assert.Equal(new ScreenRect(at.Left + 1572, at.Top + 16, at.Left + 1572 + 350, at.Top + 16 + 420), desktop.PanelAt);
    }

    [ReadsTextFact]
    public async Task On_a_monitor_scaled_to_150_percent_the_page_counts_in_its_CSS_pixels_and_the_panel_is_put_in_the_screens()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 2880, 1752), 1.5)];
        var window = new ScreenRect(300, 150, 300 + 1938, 150 + 1038);
        desktop.AddWindow("FoxitPDFReader.exe", window, FakeDesktop.Picture("foxit-page-6.png"));
        await PointerOverAsync(tray, window.Left + 400, window.Top + 400);
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.CtrlClick(window.Left + AstrakhanX, window.Top + AstrakhanY);
        await desktop.ReplyAsync(id: 1);
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 300, left = 100, top = 500 });

        var around = desktop.SentToPanel.First(IsOpen).GetProperty("around");
        Assert.Equal((1292.0, 692.0), (around.GetProperty("width").GetDouble(), around.GetProperty("height").GetDouble()));
        Assert.InRange(around.GetProperty("word").GetProperty("left").GetDouble(), (AstrakhanX - 80) / 1.5, AstrakhanX / 1.5);
        Assert.Equal(new ScreenRect(300 + 150, 150 + 750, 300 + 150 + 525, 150 + 750 + 450), desktop.PanelAt);
    }

    [ReadsTextFact]
    public async Task The_panel_is_kept_whole_on_its_monitor()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        // Foxit's window runs past the monitor's right edge; the page counts in the part of it on the monitor.
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 1920, 1040), 1)];
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        Assert.Equal(1820.0, desktop.SentToPanel.First(IsOpen).GetProperty("around").GetProperty("width").GetDouble());

        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 2000, left = 1600, top = 16 });

        Assert.Equal(new ScreenRect(1920 - 350, 0, 1920, 1040), desktop.PanelAt);
    }

    /// <summary><see cref="PanelOpenAsync"/>, with the panel standing where its page put it: by the right edge of Foxit's window.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> PanelOnScreenAsync()
    {
        var (tray, desktop, foxit) = await PanelOpenAsync();
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 420, left = 1572, top = 16 });
        return (tray, desktop, foxit);
    }

    [ReadsTextTheory]
    [InlineData(MouseAction.LeftDown, MouseAction.LeftUp)]
    [InlineData(MouseAction.RightDown, MouseAction.RightUp)]
    [InlineData(MouseAction.MiddleDown, MouseAction.MiddleUp)]
    public async Task A_click_outside_the_panel_closes_it_and_reaches_the_window_clicked(MouseAction press, MouseAction release)
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;

        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(press, 700, 500));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(release, 700, 500));

        Assert.False(desktop.PanelShown);
        await desktop.SentAsync(IsClose);
    }

    [ReadsTextFact]
    public async Task A_click_on_the_panel_leaves_it_open()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var on = desktop.PanelAt!.Value;

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Click(on.Left + 100, on.Top + 200));
        // Ctrl with a click there is no Lookup of the reading app's text under it either.
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.CtrlClick(on.Left + 100, on.Top + 200));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.True(desktop.PanelShown);
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
        Assert.Single(desktop.SentToPanel, IsOpen);
    }

    [ReadsTextFact]
    public async Task The_wheel_scrolls_the_reading_app_and_leaves_the_panel_open_where_it_stands()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var at = desktop.PanelAt;

        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.Wheel, 700, 500));

        // The text moves under it; a card stays where it opened, as the reading app's text can't be followed.
        Assert.Equal(at, desktop.PanelAt);
        Assert.Single(desktop.SentToPanel, IsOpen);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_empty_space_in_the_reading_app_closes_the_panel_as_any_click_outside_it_does()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;

        desktop.CtrlClick(Place.Left + 1780, Place.Top + 600);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.False(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task A_new_Lookup_takes_the_open_panels_place()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer.Replace("astrakhan", "Heavy"));

        desktop.CtrlClick(Place.Left + 216, Place.Top + 727);   // "Heavy", at the start of the line
        await desktop.ReplyAsync(id: 2);

        // Never closed in between: the page shows the new Lookup in place of the old.
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
        Assert.True(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task Another_program_coming_to_the_front_closes_the_panel()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var explorer = desktop.AddWindow("explorer.exe", new ScreenRect(300, 300, 1300, 900));

        desktop.ComesToTheFront(explorer);

        Assert.False(desktop.PanelShown);
        await desktop.SentAsync(IsClose);
    }

    [ReadsTextFact]
    public async Task Another_window_of_the_reading_app_coming_to_the_front_leaves_the_panel_open()
    {
        var (tray, desktop, foxit) = await PanelOnScreenAsync();
        await using var _ = tray;
        // Foxit's own dialog, as its Find opens one.
        var dialog = desktop.AddWindow("FoxitPDFReader.exe", new ScreenRect(800, 300, 1300, 600), processId: foxit.ProcessId);

        desktop.ComesToTheFront(dialog);
        desktop.ComesToTheFront(foxit);

        Assert.True(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task The_reading_apps_window_minimized_or_closed_closes_the_panel()
    {
        var (tray, desktop, foxit) = await PanelOnScreenAsync();
        await using var _ = tray;
        var other = desktop.AddWindow("FoxitPDFReader.exe", new ScreenRect(800, 300, 1300, 600), processId: foxit.ProcessId);

        desktop.Minimized(other);
        Assert.True(desktop.PanelShown);
        desktop.Minimized(foxit);
        Assert.False(desktop.PanelShown);

        // Open again, and Foxit's window is closed.
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);
        desktop.FromPanel(new { type = "size", id = 2, width = 350, height = 420, left = 1572, top = 16 });
        Assert.True(desktop.PanelShown);
        desktop.Closed(foxit);
        Assert.False(desktop.PanelShown);
    }

    /// <summary>
    /// The reader presses on the panel where it is no button, and moves the pointer by so much:
    /// the hooks hear the press first, then the page says the press may become a drag, as its
    /// pointerdown does.
    /// </summary>
    private static ScreenPoint DragPanel(FakeDesktop desktop, int id, int across, int down)
    {
        var from = desktop.PanelAt!.Value;
        var (x, y) = (from.Left + 100, from.Top + 10);
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.LeftDown, x, y));
        desktop.FromPanel(new { type = "drag", id });
        Assert.Equal(HookAnswer.LetThrough, desktop.MoveTo(x + across / 2, y + down / 2));
        Assert.Equal(HookAnswer.LetThrough, desktop.MoveTo(x + across, y + down));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.LeftUp, x + across, y + down));
        return new ScreenPoint(x + across, y + down);
    }

    [ReadsTextFact]
    public async Task The_reader_drags_the_panel_and_it_stays_where_it_was_left_as_its_answer_grows()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;

        DragPanel(desktop, id: 1, across: -600, down: 300);

        var left = new ScreenRect(from.Left - 600, from.Top + 300, from.Right - 600, from.Bottom + 300);
        Assert.Equal(left, desktop.PanelAt);
        // The page is told: a card dragged away from its sentence may grow as tall as any panel, and needs no place of its own.
        await desktop.SentAsync(m => m.GetProperty("type").GetString() == "placed" && m.GetProperty("id").GetInt32() == 1);
        // The page measures it again as More comes: it grows where it was left, not back by the window's edge.
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 500, left = 1572, top = 16 });
        Assert.Equal(left with { Bottom = left.Top + 500 }, desktop.PanelAt);
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
    }

    [ReadsTextFact]
    public async Task The_next_panel_in_the_reading_apps_opens_where_the_reader_left_the_last_one_also_after_a_restart()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;
        DragPanel(desktop, id: 1, across: -600, down: 300);
        var (left, top) = (from.Left - 600, from.Top + 300);
        desktop.Press(FakeDesktop.Esc);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);

        // The page isn't told where the text is: the panel has its place. It may be as tall as the monitor allows.
        var open = desktop.SentToPanel.Last(IsOpen);
        Assert.Equal(JsonValueKind.Null, open.GetProperty("around").ValueKind);
        Assert.Equal(1400 - 32, open.GetProperty("tallest").GetDouble());
        desktop.FromPanel(new { type = "size", id = 2, width = 350, height = 300 });
        Assert.Equal(new ScreenRect(left, top, left + 350, top + 300), desktop.PanelAt);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
        desktop.Press(FakeDesktop.Esc);

        await tray.RestartAsync();
        desktop.SentToPanel.Clear();
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 300 });

        Assert.Equal(new ScreenRect(left, top, left + 350, top + 300), desktop.PanelAt);
    }

    [ReadsTextFact]
    public async Task The_Notebook_keeps_the_place_in_the_reading_apps_as_a_setting_of_this_PC_in_screen_pixels()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;

        DragPanel(desktop, id: 1, across: -600, down: 300);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        var row = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "reading-apps-panel-place");
        Assert.Equal($$"""{"left":{{from.Left - 600}},"top":{{from.Top + 300}}}""", row["value"]);
        Assert.Equal(Assert.Single(tray.Notebook.Rows("this_device"))["id"], row["device_id"]);
        Assert.Equal(0L, row["deleted"]);

        using (var back = await tray.Window.PostAsync("/app/api/panel/back", null)) back.EnsureSuccessStatusCode();

        row = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "reading-apps-panel-place");
        Assert.Equal(1L, row["deleted"]);
    }

    [ReadsTextFact]
    public async Task A_press_on_the_panel_that_hardly_moves_is_a_click_and_moves_nothing()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;

        DragPanel(desktop, id: 1, across: 2, down: 1);

        Assert.Equal(from, desktop.PanelAt);
        Assert.DoesNotContain(desktop.SentToPanel, m => m.GetProperty("type").GetString() == "placed");
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
    }

    [ReadsTextFact]
    public async Task A_press_let_go_before_the_page_says_it_may_be_a_drag_moves_nothing()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;

        desktop.Click(from.Left + 100, from.Top + 10);
        desktop.FromPanel(new { type = "drag", id = 1 });
        desktop.MoveTo(from.Left - 500, from.Top + 300);

        Assert.Equal(from, desktop.PanelAt);
    }

    [ReadsTextFact]
    public async Task A_dragged_panel_is_kept_whole_on_the_monitor()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var from = desktop.PanelAt!.Value;

        DragPanel(desktop, id: 1, across: 2560 - (from.Left + 100) - 5, down: 0);

        Assert.Equal(new ScreenRect(2560 - 350, from.Top, 2560, from.Bottom), desktop.PanelAt);
    }

    [ReadsTextFact]
    public async Task A_place_no_monitor_shows_any_more_is_let_be_and_the_panel_finds_its_own()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        DragPanel(desktop, id: 1, across: -600, down: 300);   // its left edge at 1072
        desktop.Press(FakeDesktop.Esc);
        // The big monitor is gone: the one left ends before the place.
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 1024, 1040), 1)];

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);

        Assert.Equal(JsonValueKind.Object, desktop.SentToPanel.Last(IsOpen).GetProperty("around").ValueKind);
    }

    [ReadsTextFact]
    public async Task Put_the_panel_back_forgets_the_place_in_the_reading_apps_too()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        DragPanel(desktop, id: 1, across: -600, down: 300);
        desktop.Press(FakeDesktop.Esc);

        using (var back = await tray.Window.PostAsync("/app/api/panel/back", null)) back.EnsureSuccessStatusCode();
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);

        Assert.False((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
        Assert.Equal(JsonValueKind.Object, desktop.SentToPanel.Last(IsOpen).GetProperty("around").ValueKind);
    }

    [ReadsTextFact]
    public async Task The_place_in_the_browser_and_the_place_in_the_reading_apps_are_kept_apart()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        using (var onPage = await tray.Extension.PostAsJsonAsync("/settings/change", new { panelPosition = new { side = "left", inset = 20, top = 300 } }))
            onPage.EnsureSuccessStatusCode();

        // Left on a page: the reading apps' panel still finds its own place.
        desktop.Press(FakeDesktop.Esc);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);
        Assert.Equal(JsonValueKind.Object, desktop.SentToPanel.Last(IsOpen).GetProperty("around").ValueKind);

        // Left in a reading app: the pages keep theirs.
        desktop.FromPanel(new { type = "size", id = 2, width = 350, height = 420, left = 1572, top = 16 });
        DragPanel(desktop, id: 2, across: -600, down: 300);
        using var pageSettings = await tray.Extension.PostAsync("/settings", null);
        var onPages = (await pageSettings.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("panelPosition");
        Assert.Equal(("left", 20.0, 300.0), (onPages.GetProperty("side").GetString(), onPages.GetProperty("inset").GetDouble(), onPages.GetProperty("top").GetDouble()));
    }

    [Fact]
    public async Task The_panels_page_and_every_script_it_loads_are_served_as_the_extension_has_them()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var page = await tray.Window.GetStringAsync("/app/panel");
        var scripts = System.Text.RegularExpressions.Regex.Matches(page, "<script src=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();

        Assert.Contains("explanation.js", scripts);
        foreach (var script in scripts)
        {
            var served = await tray.Window.GetStringAsync($"/app/{script}");
            var extensions = Path.Combine(RepoFolder.Root, "extension", "src", "content", script);
            // The extension's own scripts are built into the app from its folder: one copy, never two.
            if (File.Exists(extensions)) Assert.Equal(File.ReadAllText(extensions), served);
            else Assert.NotEmpty(served);
        }
    }

    [ReadsTextFact]
    public async Task What_the_page_says_about_a_panel_it_no_longer_shows_moves_nothing()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;
        desktop.Press(FakeDesktop.Esc);

        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 420, left = 1572, top = 16 });

        Assert.False(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task Esc_closes_the_panel_and_the_reading_app_never_sees_it()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), desktop.Press(FakeDesktop.Esc));

        Assert.False(desktop.PanelShown);
        await desktop.SentAsync(IsClose);
    }

    [ReadsTextFact]
    public async Task With_no_panel_open_Esc_reaches_the_reading_app()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;
        desktop.Press(FakeDesktop.Esc);

        // The panel is closed now: the next Esc is the reading app's, to leave full screen or close a dialog.
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Press(FakeDesktop.Esc));
    }

    [ReadsTextFact]
    public async Task Esc_held_down_closes_the_panel_once_and_none_of_its_repeats_reach_the_reading_app()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;

        desktop.Key(FakeDesktop.Esc, down: true);
        // Windows repeats a key held down: the repeats belong to the press that closed the panel.
        Assert.Equal(HookAnswer.Swallow, desktop.Key(FakeDesktop.Esc, down: true));
        Assert.Equal(HookAnswer.Swallow, desktop.Key(FakeDesktop.Esc, down: false));
    }

    [ReadsTextFact]
    public async Task Esc_with_Ctrl_Shift_or_Alt_is_never_the_panels()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;

        // Ctrl+Shift+Esc opens the Task Manager, Alt+Esc goes to the next window, Ctrl+Esc opens Start.
        foreach (var modifier in new[] { FakeDesktop.LeftCtrl, FakeDesktop.LeftShift, FakeDesktop.LeftAlt })
        {
            desktop.Key(modifier, down: true);
            Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Press(FakeDesktop.Esc));
            desktop.Key(modifier, down: false);
        }
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
    }

    /// <summary>Win+L: the lock screen has the keyboard, and the hooks never hear the Windows key go up. Back at the PC, Esc closes the panel.</summary>
    [ReadsTextFact]
    public async Task Esc_closes_the_panel_after_the_Windows_key_was_let_go_on_the_lock_screen()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        desktop.Key(FakeDesktop.LeftWindows, down: true);
        desktop.Key('L', down: true);
        desktop.LetGoUnheard('L');
        desktop.LetGoUnheard(FakeDesktop.LeftWindows);
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), desktop.Press(FakeDesktop.Esc));
        await desktop.SentAsync(IsClose);
    }

    /// <summary>An Esc whose release the hooks never heard (the lock screen had the keyboard when it was let go) holds up no later Esc.</summary>
    [ReadsTextFact]
    public async Task An_Esc_whose_release_was_never_heard_leaves_the_next_panel_to_close_by_Esc()
    {
        var (tray, desktop, _) = await PanelOpenAsync();
        await using var _ = tray;
        desktop.Key(FakeDesktop.Esc, down: true);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);

        Assert.Equal(HookAnswer.Swallow, desktop.Key(FakeDesktop.Esc, down: true));
        await desktop.SentAsync(m => IsClose(m) && m.GetProperty("id").GetInt32() == 2, within: TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// A new Lookup's panel shows once its page has measured it; until then the last one stands
    /// where it was, and a press on it is the panel's, not a click outside.
    /// </summary>
    [ReadsTextFact]
    public async Task A_click_on_the_panel_before_the_next_Lookup_is_measured_leaves_it_open()
    {
        var (tray, desktop, _) = await PanelOnScreenAsync();
        await using var _ = tray;
        var at = desktop.PanelAt!.Value;
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 2);

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Click(at.Left + 100, at.Top + 10));

        Assert.Equal(at, desktop.PanelAt);
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
    }
}
