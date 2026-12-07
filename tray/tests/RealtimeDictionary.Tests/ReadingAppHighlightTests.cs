using System.Text.Json;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The Expression's words lit up over the reading app while the panel is open, on a fake
/// desktop: where the highlight stands, and what takes it away. The panel's page is played by
/// the test: it lights up what the reply's HIGHLIGHT line says, as the page does (explanation.js).
/// </summary>
public class ReadingAppHighlightTests
{
    /// <summary>
    /// "Sit down in that armchair, Doctor, and give us your best attention." on page 6 in Foxit:
    /// the middle of the line "and give us your best attention." and of its words, in the picture's pixels.
    /// </summary>
    private const int LineY = 465, GiveX = 274, UsX = 330, YourX = 387, BestX = 457, AttentionX = 560;

    /// <summary>The middle of the line above, "“Never mind him. I may want your help, …", and of the line below, "A slow and heavy step, …".</summary>
    private const int LineAboveY = 420, LineBelowY = 510;

    private const string GiveAttentionAnswer = """
        EXPRESSION: give attention — give someone your attention
        HIGHLIGHT: give | attention
        PRONUNCIATION: /ɡɪv əˈtenʃn/
        KIND: fixed phrase
        MEANING: با دقت به کسی یا چیزی گوش دادن و حواس خود را به آن دادن.
        EQUIVALENTS: «توجه کردن»، «گوش سپردن»
        """;

    /// <summary>A point of page 6 in Foxit, from the picture's pixels to the screen's.</summary>
    private static ScreenPoint At(int x, int y = LineY) => new(Place.Left + x, Place.Top + y);

    /// <summary>
    /// What the panel's page does with a Lookup's reply: once its HIGHLIGHT line has come, it
    /// asks for the places that line names in the sentence to be lit up.
    /// </summary>
    private static async Task LightUpAsync(FakeDesktop desktop, int id)
    {
        var reply = await desktop.ReplyAsync(id);
        var spans = Sentences.LineEvent(reply, "HIGHLIGHT").GetProperty("spans");
        desktop.FromPanel(new { type = "light-up", id, spans });
    }

    /// <summary>Foxit on page 6, the Lookup of "give" in its sentence open in the panel, and its Expression lit up.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> GiveLitAsync()
    {
        var (tray, desktop, foxit) = await StartAsync();
        tray.Claude.PlayBack(GiveAttentionAnswer);
        desktop.CtrlClick(At(GiveX).X, At(GiveX).Y);
        await LightUpAsync(desktop, id: 1);
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 420, left = 1572, top = 16 });
        return (tray, desktop, foxit);
    }

    [ReadsTextFact]
    public async Task A_split_Expression_lights_up_in_parts_over_its_own_words_and_not_the_words_between()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;

        // The page counts the places in the sentence it is told.
        var open = desktop.SentToPanel.First(m => m.GetProperty("type").GetString() == "open");
        Assert.Equal("Sit down in that armchair, Doctor, and give us your best attention.", open.GetProperty("sentence").GetString());

        var lit = desktop.Highlight;
        Assert.NotNull(lit);
        Assert.Equal(2, lit.Count);
        Assert.Contains(lit, box => box.Contains(At(GiveX)));
        Assert.Contains(lit, box => box.Contains(At(AttentionX)));
        foreach (var between in new[] { UsX, YourX, BestX })
            Assert.DoesNotContain(lit, box => box.Contains(At(between)));
        // As tall as the line's letters: none of the lines above or below.
        Assert.DoesNotContain(lit, box => box.Contains(At(GiveX, LineAboveY)) || box.Contains(At(GiveX, LineBelowY)));
        Assert.DoesNotContain(lit, box => box.Contains(At(AttentionX, LineAboveY)) || box.Contains(At(AttentionX, LineBelowY)));
    }

    private static bool IsClose(JsonElement message) => message.GetProperty("type").GetString() == "close";

    [ReadsTextTheory]
    [InlineData(MouseAction.Wheel)]
    [InlineData(MouseAction.HorizontalWheel)]
    public async Task The_wheel_scrolls_the_reading_app_and_takes_the_highlight_away_and_the_panel_stays_open(MouseAction wheel)
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;

        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(wheel, At(BestX).X, At(BestX).Y));

        Assert.Null(desktop.Highlight);
        Assert.True(desktop.PanelShown);
        Assert.DoesNotContain(desktop.SentToPanel, IsClose);
    }

    [ReadsTextFact]
    public async Task The_wheel_over_the_panel_or_over_another_programs_window_leaves_the_highlight_where_it_is()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;
        var lit = desktop.Highlight;
        var panel = desktop.PanelAt!.Value;
        var other = desktop.AddWindow("explorer.exe", new ScreenRect(2100, 1100, 2500, 1300));

        // A long answer scrolls in the panel; another program's window scrolls under the pointer, not in front.
        desktop.Mouse(MouseAction.Wheel, panel.Left + 100, panel.Top + 100);
        desktop.Mouse(MouseAction.Wheel, other.Place.Left + 100, other.Place.Top + 100);

        Assert.Equal(lit, desktop.Highlight);
    }

    [ReadsTextTheory]
    [InlineData(0x25)] // ←
    [InlineData(0x26)] // ↑
    [InlineData(0x27)] // →
    [InlineData(0x28)] // ↓
    [InlineData(0x21)] // Page Up
    [InlineData(0x22)] // Page Down
    [InlineData(0x24)] // Home
    [InlineData(0x23)] // End
    [InlineData(0x20)] // Space
    public async Task A_key_that_scrolls_or_turns_the_page_reaches_the_reading_app_and_takes_the_highlight_away_and_the_panel_stays_open(int key)
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Press(key));

        Assert.Null(desktop.Highlight);
        Assert.True(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task Other_keys_leave_the_highlight_where_it_is()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;
        var lit = desktop.Highlight;

        desktop.Press(FakeDesktop.LeftShift);
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Press('C');   // Ctrl+C
        desktop.Key(FakeDesktop.LeftCtrl, down: false);

        Assert.Equal(lit, desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task The_keys_that_scroll_leave_the_highlight_where_it_is_while_another_window_is_in_front()
    {
        var (tray, desktop, foxit) = await GiveLitAsync();
        await using var _ = tray;
        var lit = desktop.Highlight;
        // Foxit's own dialog, as its Find opens one: the panel stays, and the keys go to the dialog.
        var dialog = desktop.AddWindow("FoxitPDFReader.exe", new ScreenRect(2000, 300, 2400, 600), processId: foxit.ProcessId);
        desktop.ComesToTheFront(dialog);

        desktop.Press(0x28);   // ↓
        desktop.Press(0x20);   // Space

        Assert.Equal(lit, desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task The_reading_apps_window_moved_or_sized_takes_the_highlight_away_and_the_panel_stays_open()
    {
        var (tray, desktop, foxit) = await GiveLitAsync();
        await using var _ = tray;
        var lit = desktop.Highlight;

        // Windows says it may have moved, and it stands where it stood; another window moves.
        foxit = desktop.Moved(foxit, Place);
        var other = desktop.AddWindow("explorer.exe", new ScreenRect(2000, 100, 2500, 600));
        desktop.Moved(other, new ScreenRect(1900, 100, 2400, 600));
        Assert.Equal(lit, desktop.Highlight);

        desktop.Moved(foxit, Place with { Right = Place.Right - 300 });

        Assert.Null(desktop.Highlight);
        Assert.True(desktop.PanelShown);
    }

    [ReadsTextFact]
    public async Task The_reading_apps_window_moved_while_its_text_was_read_and_nothing_is_lit_for_that_Lookup()
    {
        var (tray, desktop, foxit) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(GiveAttentionAnswer);

        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, At(GiveX).X, At(GiveX).Y);
        await WaitUntilAsync(() => desktop.PicturesTaken == 1);
        desktop.Moved(foxit, Place with { Left = Place.Left + 200, Right = Place.Right + 200 });
        desktop.Mouse(MouseAction.LeftUp, At(GiveX).X, At(GiveX).Y);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await LightUpAsync(desktop, id: 1);

        Assert.Null(desktop.Highlight);
    }

    [ReadsTextTheory]
    [InlineData("Esc")]
    [InlineData("✕")]
    [InlineData("a click outside the panel")]
    public async Task The_panel_closing_takes_the_highlight_away(string how)
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;

        switch (how)
        {
            case "Esc": desktop.Press(FakeDesktop.Esc); break;
            case "✕": desktop.FromPanel(new { type = "close", id = 1 }); break;
            default: desktop.Click(At(BestX).X, At(BestX).Y); break;
        }

        Assert.False(desktop.PanelShown);
        Assert.Null(desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task A_new_Lookup_takes_the_highlight_away_at_once_and_its_own_Expression_lights_up_when_its_answer_says()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClickAstrakhan(desktop);
        // At once, before the window's picture is read: the highlight is never in it.
        Assert.Null(desktop.Highlight);
        await desktop.ReplyAsync(id: 2);

        Assert.Null(desktop.Highlight);
        // What the page still says about the Lookup before lights nothing.
        desktop.FromPanel(new { type = "light-up", id = 1, spans = new[] { new[] { 39, 4 } } });
        Assert.Null(desktop.Highlight);

        await LightUpAsync(desktop, id: 2);
        var lit = Assert.Single(desktop.Highlight!);
        Assert.True(lit.Contains(new ScreenPoint(Place.Left + AstrakhanX, Place.Top + AstrakhanY)), $"{lit} isn't on astrakhan.");
    }

    [ReadsTextFact]
    public async Task The_page_lighting_up_nothing_takes_the_highlight_away_and_its_Expression_may_light_up_again()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;
        var lit = desktop.Highlight;

        // As another meaning starts, and when none came, the answer before is lit again.
        desktop.FromPanel(new { type = "light-up", id = 1, spans = Array.Empty<int[]>() });
        Assert.Null(desktop.Highlight);
        await LightUpAsync(desktop, id: 1);

        Assert.Equal(lit, desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task Once_the_text_has_moved_nothing_more_is_lit_for_its_Lookup_as_its_words_are_no_longer_where_they_were_read()
    {
        var (tray, desktop, _) = await GiveLitAsync();
        await using var _ = tray;

        desktop.Mouse(MouseAction.Wheel, At(BestX).X, At(BestX).Y);
        // Another meaning's answer comes, or the answer before is lit again.
        await LightUpAsync(desktop, id: 1);

        Assert.Null(desktop.Highlight);
    }

    [ReadsTextFact]
    public async Task The_reader_scrolls_before_the_answer_comes_and_nothing_is_lit_when_it_does()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(GiveAttentionAnswer);

        // Between the press, when the window's picture is taken, and the release.
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        desktop.Mouse(MouseAction.LeftDown, At(GiveX).X, At(GiveX).Y);
        desktop.Mouse(MouseAction.Wheel, At(GiveX).X, At(GiveX).Y);
        desktop.Mouse(MouseAction.LeftUp, At(GiveX).X, At(GiveX).Y);
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await LightUpAsync(desktop, id: 1);

        Assert.Null(desktop.Highlight);
    }
}
