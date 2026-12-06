using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Where the panel opens on the pages. Until the reader drags it, it finds its own place (the
/// extension works that out by the paragraph clicked). Once dragged, the app keeps where it was
/// left and hands it to every page, also after a restart; "Put the panel back" in the main
/// window's Panel section forgets it.
/// </summary>
public class PanelPlaceTests
{
    [Fact]
    public async Task Until_the_panel_is_dragged_it_finds_its_own_place_and_there_is_nothing_to_put_back()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.Equal(JsonValueKind.Null, (await PageSettingsAsync(tray)).GetProperty("panelPosition").ValueKind);
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
        Assert.DoesNotContain(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position");
    }

    [Fact]
    public async Task A_drag_on_a_page_is_kept_and_every_page_gets_it_also_after_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var answer = await LeaveAsync(tray, new { side = "right", inset = 316.5, top = 136 });

        AssertPlace(answer, "right", 316.5, 136);
        AssertPlace(await PageSettingsAsync(tray), "right", 316.5, 136);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
        await tray.RestartAsync();
        AssertPlace(await PageSettingsAsync(tray), "right", 316.5, 136);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
    }

    [Fact]
    public async Task The_Notebook_keeps_the_place_as_a_setting_of_this_PC_whose_screen_it_belongs_to()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });
        await LeaveAsync(tray, new { side = "left", inset = 40, top = 280 });

        var row = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position");
        var kept = JsonDocument.Parse((string)row["value"]!).RootElement;
        AssertPlace(kept, "left", 40, 280);
        Assert.Equal(Assert.Single(tray.Notebook.Rows("this_device"))["id"], row["device_id"]);
        Assert.Equal(0L, row["deleted"]);
        Assert.True(tray.Notebook.Version >= 6);   // no new table: a setting like the others
    }

    [Fact]
    public async Task Put_the_panel_back_forgets_the_place_on_every_page_and_marks_its_row_deleted()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });

        using var reply = await tray.Window.PostAsync("/app/api/panel/back", null);

        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        Assert.False((await reply.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("panelMoved").GetBoolean());
        Assert.Equal(JsonValueKind.Null, (await PageSettingsAsync(tray)).GetProperty("panelPosition").ValueKind);
        var row = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position");
        Assert.Equal(1L, row["deleted"]);
        await tray.RestartAsync();
        Assert.Equal(JsonValueKind.Null, (await PageSettingsAsync(tray)).GetProperty("panelPosition").ValueKind);
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("panelMoved").GetBoolean());
    }

    [Fact]
    public async Task A_drag_after_the_panel_was_put_back_uses_the_same_row_again()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });
        var id = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position")["id"];
        using (var back = await tray.Window.PostAsync("/app/api/panel/back", null)) back.EnsureSuccessStatusCode();

        await LeaveAsync(tray, new { side = "right", inset = 50, top = 60 });

        var row = Assert.Single(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position");
        Assert.Equal((id, 0L), (row["id"], row["deleted"]));
        AssertPlace(await PageSettingsAsync(tray), "right", 50, 60);
    }

    [Fact]
    public async Task Only_a_real_change_is_heard_of()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.PanelPlace.Changed += () => Interlocked.Increment(ref heard);

        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });
        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });
        using (var back = await tray.Window.PostAsync("/app/api/panel/back", null)) back.EnsureSuccessStatusCode();
        using (var again = await tray.Window.PostAsync("/app/api/panel/back", null)) again.EnsureSuccessStatusCode();

        Assert.Equal(2, heard);   // left once, put back once: the open windows show it again
    }

    [Theory]
    [InlineData("""{"side":"top","inset":20,"top":30}""")]
    [InlineData("""{"side":"left","inset":-5,"top":30}""")]
    [InlineData("""{"side":"left","inset":20,"top":1e9}""")]
    [InlineData("""{"side":"left","inset":20}""")]
    [InlineData("""{"inset":20,"top":30}""")]
    public async Task A_place_that_is_no_place_in_a_window_is_let_go_so_that_a_waiting_change_is_never_stuck(string place)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsync("/settings/change",
            new StringContent($$"""{"panelPosition":{{place}}}""", System.Text.Encoding.UTF8, "application/json"));

        // Answered, not refused: a refused change would wait in the extension and be sent again forever.
        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await PageSettingsAsync(tray)).GetProperty("panelPosition").ValueKind);
        Assert.DoesNotContain(tray.Notebook.Rows("setting"), row => (string)row["name"]! == "panel-position");
    }

    [Fact]
    public async Task A_place_comes_together_with_the_other_changes_that_waited_while_the_app_was_closed()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsJsonAsync("/settings/change",
            new { dictionaryMode = true, turnOffSites = new[] { "example.com" }, panelPosition = new { side = "left", inset = 20, top = 300 } });

        var settings = await reply.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(settings.GetProperty("dictionaryMode").GetBoolean());
        Assert.Equal("example.com", Assert.Single(settings.GetProperty("sitesOff").EnumerateArray()).GetString());
        AssertPlace(settings, "left", 20, 300);
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData(null)]
    public async Task Nobody_but_the_extension_and_the_apps_windows_moves_the_panel_or_puts_it_back(string? origin)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var stranger = tray.CallerFrom(origin);
        await LeaveAsync(tray, new { side = "left", inset = 20, top = 300 });

        using var fromPage = await stranger.PostAsJsonAsync("/settings/change", new { panelPosition = new { side = "right", inset = 0, top = 0 } });
        using var fromWindow = await stranger.PostAsync("/app/api/panel/back", null);

        Assert.Equal(HttpStatusCode.Forbidden, fromPage.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, fromWindow.StatusCode);
        AssertPlace(await PageSettingsAsync(tray), "left", 20, 300);
    }

    [Fact]
    public async Task The_main_window_has_Put_the_panel_back_in_its_Panel_section()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var main = await tray.Window.GetStringAsync("/app/");

        Assert.Contains("id=\"panel-back\"", main);
        Assert.Contains("برگرداندن به جای اول", main);
    }

    /// <summary>The reader lets go of the panel on a page; gives back the settings the page gets after.</summary>
    private static async Task<JsonElement> LeaveAsync(TrayUnderTest tray, object panelPosition)
    {
        using var reply = await tray.Extension.PostAsJsonAsync("/settings/change", new { panelPosition });
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>The settings the extension's copy is made from, as its background script asks for them.</summary>
    private static async Task<JsonElement> PageSettingsAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Extension.PostAsync("/settings", null);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static void AssertPlace(JsonElement settings, string side, double inset, double top)
    {
        var place = settings.TryGetProperty("panelPosition", out var inSettings) ? inSettings : settings;
        Assert.Equal(side, place.GetProperty("side").GetString());
        Assert.Equal(inset, place.GetProperty("inset").GetDouble());
        Assert.Equal(top, place.GetProperty("top").GetDouble());
    }
}
