using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The three switches of how a Lookup starts: double-click on a word and Dictionary Mode,
/// both off until the reader turns them on, and Pause, which stops every Lookup. The app's
/// windows show and change all three; the extension keeps a copy, which it asks for again
/// whenever its tab gains focus, and changes Dictionary Mode when the reader presses Ctrl
/// twice. While paused, nothing is asked of Claude and nothing is saved, whatever a page
/// whose copy is old still sends.
/// </summary>
public class LookupSwitchesTests
{
    // What each place sees

    [Fact]
    public async Task The_three_switches_are_off_until_the_reader_turns_them_on()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var window = await tray.WindowSettingsAsync();
        var page = await PageSettingsAsync(tray);

        Assert.Equal((false, false, false), Switches(window));
        Assert.Equal((false, false, false), Switches(page));
        Assert.Equal("none", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    [Theory]
    [InlineData("paused")]
    [InlineData("doubleClick")]
    [InlineData("dictionaryMode")]
    public async Task A_switch_turned_on_in_a_window_reaches_the_page_and_stays_on_after_a_restart(string name)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var answer = await ChangeInWindowAsync(tray, new Dictionary<string, bool> { [name] = true });

        Assert.True(answer.GetProperty(name).GetBoolean());
        Assert.True((await PageSettingsAsync(tray)).GetProperty(name).GetBoolean());
        // The other two stay off.
        Assert.Equal(1, OnCount(await PageSettingsAsync(tray)));
        await tray.RestartAsync();
        Assert.True((await tray.WindowSettingsAsync()).GetProperty(name).GetBoolean());
        Assert.True((await PageSettingsAsync(tray)).GetProperty(name).GetBoolean());
    }

    [Fact]
    public async Task The_Notebook_keeps_each_switch_as_a_setting_of_this_PC()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await ChangeInWindowAsync(tray, new { paused = true, doubleClick = true, dictionaryMode = false });

        var kept = tray.Notebook.Rows("setting").ToDictionary(row => (string)row["name"]!, row => (string?)row["value"]);
        Assert.Equal("true", kept["paused"]);
        Assert.Equal("true", kept["double-click"]);
        // Never turned on, Dictionary Mode was never written: it is off by being unset.
        Assert.False(kept.ContainsKey("dictionary-mode"));
    }

    [Fact]
    public async Task A_switch_turned_off_again_is_off_everywhere()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeInWindowAsync(tray, new { doubleClick = true, dictionaryMode = true });

        await ChangeInWindowAsync(tray, new { doubleClick = false });

        Assert.Equal((false, false, true), Switches(await PageSettingsAsync(tray)));
        Assert.Equal((false, false, true), Switches(await tray.WindowSettingsAsync()));
    }

    [Fact]
    public async Task Ctrl_twice_on_a_page_changes_Dictionary_Mode_and_the_app_hears_of_it_at_once()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.Switches.Changed += () => Interlocked.Increment(ref heard);

        using var on = await tray.Extension.PostAsJsonAsync("/settings/change", new { dictionaryMode = true });

        Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        Assert.Equal((false, false, true), Switches(await on.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("dictionaryMode").GetBoolean());
        Assert.Equal(1, heard);   // the tray menu and the windows show it again

        using var off = await tray.Extension.PostAsJsonAsync("/settings/change", new { dictionaryMode = false });

        Assert.False((await tray.WindowSettingsAsync()).GetProperty("dictionaryMode").GetBoolean());
        Assert.Equal(2, heard);
    }

    [Fact]
    public async Task Only_a_real_change_is_heard_of()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.Switches.Changed += () => Interlocked.Increment(ref heard);

        await ChangeInWindowAsync(tray, new { paused = false, doubleClick = false });
        using var _ = await tray.Extension.PostAsJsonAsync("/settings/change", new { dictionaryMode = false });

        Assert.Equal(0, heard);
    }

    [Theory]
    [InlineData("""{"paused":false}""")]
    [InlineData("""{"doubleClick":true}""")]
    [InlineData("""{}""")]
    [InlineData("""{"dictionaryMode":"yes"}""")]
    public async Task A_page_can_change_only_Dictionary_Mode(string change)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeInWindowAsync(tray, new { paused = true });

        using var reply = await tray.Extension.PostAsync("/settings/change", new StringContent(change, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Equal((true, false, false), Switches(await tray.WindowSettingsAsync()));
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("chrome-extension://aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData(null)]
    public async Task Nobody_but_the_extension_reads_or_changes_the_pages_copy(string? origin)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var stranger = tray.CallerFrom(origin);

        using var read = await stranger.PostAsync("/settings", null);
        using var change = await stranger.PostAsJsonAsync("/settings/change", new { dictionaryMode = true });
        using var windowChange = await stranger.PostAsJsonAsync("/app/api/settings", new { paused = true });

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, change.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, windowChange.StatusCode);
        Assert.Equal((false, false, false), Switches(await tray.WindowSettingsAsync()));
    }

    [Fact]
    public async Task A_change_that_Windows_refuses_leaves_the_switches_asked_with_it_as_they_were()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using (tray.LockStartWithWindowsList())
        {
            using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", new { startWithWindows = false, paused = true });

            Assert.Equal(HttpStatusCode.ServiceUnavailable, reply.StatusCode);
        }
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("paused").GetBoolean());
    }

    // Pause

    [Fact]
    public async Task While_paused_Explain_answers_with_one_notice_and_asks_and_saves_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeInWindowAsync(tray, new { paused = true });
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal(("notice", "paused"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task While_paused_a_saved_Lookup_is_not_shown_again_and_its_look_is_not_counted()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await ChangeInWindowAsync(tray, new { paused = true });

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("paused", Assert.Single(events).GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("repeat"));
    }

    [Fact]
    public async Task While_paused_More_and_Another_meaning_answer_with_one_notice_and_change_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        await ChangeInWindowAsync(tray, new { paused = true });

        var more = await tray.MoreAsync(lookupId).ToListAsync();
        var anotherMeaning = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.Equal("paused", Assert.Single(more).GetProperty("kind").GetString());
        Assert.Equal("paused", Assert.Single(anotherMeaning).GetProperty("kind").GetString());
        Assert.Single(tray.Claude.Requests);   // the Explain before the Pause
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
        Assert.Empty(tray.Notebook.Rows("more"));
    }

    [Fact]
    public async Task A_request_that_names_no_Lookup_is_still_refused_while_paused()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeInWindowAsync(tray, new { paused = true });

        using var more = await tray.Extension.PostAsJsonAsync("/more", new { });
        using var explain = await tray.Extension.PostAsJsonAsync("/explain", new { word = "down" });

        Assert.Equal(HttpStatusCode.BadRequest, more.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, explain.StatusCode);
    }

    [Fact]
    public async Task Turning_Pause_off_lets_Lookups_start_again()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await ChangeInWindowAsync(tray, new { paused = true });
        await ChangeInWindowAsync(tray, new { paused = false });
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal("none", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    [Fact]
    public async Task The_Overview_says_paused_so_that_both_windows_show_the_grey_box()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await ChangeInWindowAsync(tray, new { paused = true });

        Assert.Equal("paused", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    [Fact]
    public async Task A_missing_key_comes_before_Pause_in_the_Overview()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        await ChangeInWindowAsync(tray, new { paused = true });

        Assert.Equal("key-missing", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    // The windows' pages

    [Fact]
    public async Task The_small_window_has_the_three_switches_and_the_Lookup_settings_say_Ctrl_click_is_always_on()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var small = await tray.Window.GetStringAsync("/app/small");
        var main = await tray.Window.GetStringAsync("/app/");

        foreach (var name in new[] { "paused", "dictionaryMode", "doubleClick" })
        {
            Assert.Contains($"data-switch=\"{name}\"", small);
            Assert.Contains($"data-switch=\"{name}\"", main);
        }
        Assert.Contains("همیشه روشن", main);
        Assert.Contains("خاموش کردن موقت", small);
    }

    /// <summary>The settings the extension's copy is made from, as its background script asks for them.</summary>
    private static async Task<JsonElement> PageSettingsAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Extension.PostAsync("/settings", null);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A change made in one of the app's windows; gives back the settings the window gets after.</summary>
    private static async Task<JsonElement> ChangeInWindowAsync(TrayUnderTest tray, object change)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", change);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static (bool Paused, bool DoubleClick, bool DictionaryMode) Switches(JsonElement settings) => (
        settings.GetProperty("paused").GetBoolean(),
        settings.GetProperty("doubleClick").GetBoolean(),
        settings.GetProperty("dictionaryMode").GetBoolean());

    private static int OnCount(JsonElement settings)
    {
        var (paused, doubleClick, dictionaryMode) = Switches(settings);
        return (paused ? 1 : 0) + (doubleClick ? 1 : 0) + (dictionaryMode ? 1 : 0);
    }
}
