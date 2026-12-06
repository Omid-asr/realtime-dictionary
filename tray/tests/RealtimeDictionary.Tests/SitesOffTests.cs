using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The websites the dictionary is turned off on. The reader turns one off with one click at
/// the end of the panel's bottom line, or adds it in the main window's Sites section, and turns
/// it back on there with ✕. On every page of a site that is off nothing starts and nothing is
/// saved; the app checks again for a page whose copy of the settings is old.
/// </summary>
public class SitesOffTests
{
    // What a site is

    [Theory]
    [InlineData("example.com", "example.com")]
    [InlineData("https://www.Example.com/stories/job-offer?x=1", "example.com")]
    [InlineData("  WWW.EXAMPLE.COM  ", "example.com")]
    [InlineData("news.example.com", "news.example.com")]
    [InlineData("http://localhost:8080/article.html", "localhost")]
    [InlineData("example.com.", "example.com")]
    [InlineData("www.com", "www.com")]
    [InlineData("https://bücher.de/", "xn--bcher-kva.de")]
    [InlineData("http://192.168.1.20/page", "192.168.1.20")]
    [InlineData("http://[::1]:5000/", "[::1]")]
    public void A_site_is_the_host_an_address_names_in_lower_case_and_without_www(string address, string site) =>
        Assert.Equal(site, SitesOff.SiteOf(address));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("my site")]
    [InlineData("http://")]
    [InlineData("file:///C:/Users/me/page.html")]
    public void Text_that_names_no_host_is_no_site(string? address) =>
        Assert.Null(SitesOff.SiteOf(address));

    [Theory]
    [InlineData("https://example.com/a", true)]
    [InlineData("https://www.example.com/a", true)]
    [InlineData("https://news.example.com/a", true)]
    [InlineData("https://EXAMPLE.COM./a", true)]
    [InlineData("https://notexample.com/a", false)]
    [InlineData("https://example.com.evil.net/a", false)]
    [InlineData("https://example.org/a", false)]
    [InlineData("", false)]
    public async Task A_site_covers_its_own_pages_and_those_of_every_host_under_it(string address, bool covered)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await TurnOffInWindowAsync(tray, "www.example.com");

        Assert.Equal(covered, tray.Server.Settings.SitesOff.Covers(address));
    }

    // The main window

    [Fact]
    public async Task No_site_is_off_until_the_reader_turns_one_off()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.Empty(SitesIn(await tray.WindowSettingsAsync()));
        Assert.Empty(SitesIn(await PageSettingsAsync(tray)));
        Assert.Empty(tray.Notebook.Rows("site_off"));
    }

    [Fact]
    public async Task A_site_added_in_the_main_window_is_in_both_lists_A_to_Z_and_stays_off_after_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await TurnOffInWindowAsync(tray, "https://www.wikipedia.org/wiki/Tea");
        var answer = await TurnOffInWindowAsync(tray, "bbc.co.uk");

        Assert.Equal(["bbc.co.uk", "wikipedia.org"], SitesIn(answer));
        Assert.Equal(["bbc.co.uk", "wikipedia.org"], SitesIn(await PageSettingsAsync(tray)));
        await tray.RestartAsync();
        Assert.Equal(["bbc.co.uk", "wikipedia.org"], SitesIn(await tray.WindowSettingsAsync()));
        Assert.Equal(["bbc.co.uk", "wikipedia.org"], SitesIn(await PageSettingsAsync(tray)));
    }

    [Fact]
    public async Task The_Notebook_keeps_one_row_per_site_ready_for_syncing_like_every_record()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        await TurnOffInWindowAsync(tray, "example.com");
        await TurnOffInWindowAsync(tray, "www.example.com");   // the same site again

        Assert.True(tray.Notebook.Version >= 6);   // the site_off table came with version 6
        var row = Assert.Single(tray.Notebook.Rows("site_off"));
        Assert.Equal(["id", "created_at", "changed_at", "device_id", "owner_id", "deleted", "site"], row.Keys);
        Assert.Equal(7, Guid.Parse((string)row["id"]!).Version);
        Assert.Equal(Assert.Single(tray.Notebook.Rows("this_device"))["id"], row["device_id"]);
        Assert.Null(row["owner_id"]);
        Assert.Equal(0L, row["deleted"]);
        Assert.Equal("example.com", row["site"]);
    }

    [Fact]
    public async Task The_cross_turns_a_site_back_on_by_marking_its_row_deleted_and_turning_it_off_again_uses_the_same_row()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await TurnOffInWindowAsync(tray, "example.com");
        await TurnOffInWindowAsync(tray, "example.org");
        var id = Assert.Single(tray.Notebook.Rows("site_off"), row => (string)row["site"]! == "example.com")["id"];

        var answer = await TurnOnInWindowAsync(tray, "example.com");

        Assert.Equal(["example.org"], SitesIn(answer));
        Assert.Equal(["example.org"], SitesIn(await PageSettingsAsync(tray)));
        var turnedOn = Assert.Single(tray.Notebook.Rows("site_off"), row => (string)row["site"]! == "example.com");
        Assert.Equal(1L, turnedOn["deleted"]);
        Assert.True(string.CompareOrdinal((string)turnedOn["changed_at"]!, (string)turnedOn["created_at"]!) >= 0);

        await TurnOffInWindowAsync(tray, "example.com");

        Assert.Equal(2, tray.Notebook.Rows("site_off").Count);
        var again = Assert.Single(tray.Notebook.Rows("site_off"), row => (string)row["site"]! == "example.com");
        Assert.Equal((id, 0L), (again["id"], again["deleted"]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("my site")]
    [InlineData("file:///C:/page.html")]
    public async Task Text_that_is_not_a_sites_address_is_refused_and_changes_nothing(string text)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var off = await tray.Window.PostAsJsonAsync("/app/api/sites/off", new { site = text });
        using var on = await tray.Window.PostAsJsonAsync("/app/api/sites/on", new { site = text });
        using var nothing = await tray.Window.PostAsJsonAsync("/app/api/sites/off", new { });

        Assert.Equal(HttpStatusCode.BadRequest, off.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, on.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, nothing.StatusCode);
        Assert.Empty(tray.Notebook.Rows("site_off"));
    }

    [Fact]
    public async Task Turning_on_a_site_that_is_not_off_changes_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var answer = await TurnOnInWindowAsync(tray, "example.com");

        Assert.Empty(SitesIn(answer));
        Assert.Empty(tray.Notebook.Rows("site_off"));
    }

    [Fact]
    public async Task Only_a_real_change_is_heard_of()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.SitesOff.Changed += () => Interlocked.Increment(ref heard);

        await TurnOffInWindowAsync(tray, "example.com");
        await TurnOffInWindowAsync(tray, "www.example.com");
        await TurnOnInWindowAsync(tray, "example.org");
        await TurnOnInWindowAsync(tray, "example.com");
        await TurnOnInWindowAsync(tray, "example.com");

        Assert.Equal(2, heard);   // off once, on once: the tray menu and the windows show it again
    }

    [Fact]
    public async Task The_main_window_has_the_Sites_section_with_its_list_and_its_box()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var main = await tray.Window.GetStringAsync("/app/");

        Assert.Contains("id=\"sites-list\"", main);
        Assert.Contains("id=\"site-form\"", main);
        Assert.Contains("id=\"site-input\"", main);
        Assert.Contains("در این سایت خاموش شود", main);
        Assert.DoesNotContain("این بخش در مرحله‌های بعد ساخته می‌شود", main);
    }

    // The page

    [Fact]
    public async Task One_click_on_the_panel_turns_the_pages_own_site_off_and_the_app_hears_of_it_at_once()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var heard = 0;
        tray.Server.Settings.SitesOff.Changed += () => Interlocked.Increment(ref heard);

        using var reply = await tray.Extension.PostAsJsonAsync("/settings/change", new { turnOffSites = new[] { "www.example.com" } });

        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        Assert.Equal(["example.com"], SitesIn(await reply.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal(["example.com"], SitesIn(await tray.WindowSettingsAsync()));
        Assert.Equal(1, heard);
    }

    [Fact]
    public async Task Changes_that_waited_while_the_app_was_closed_come_together()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsJsonAsync("/settings/change",
            new { dictionaryMode = true, turnOffSites = new[] { "example.com", "localhost", "example.com" } });

        var settings = await reply.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(settings.GetProperty("dictionaryMode").GetBoolean());
        Assert.Equal(["example.com", "localhost"], SitesIn(settings));
        Assert.Equal(2, tray.Notebook.Rows("site_off").Count);
    }

    [Fact]
    public async Task A_site_the_app_cannot_read_is_left_out_so_that_a_waiting_change_is_never_stuck()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsJsonAsync("/settings/change", new { turnOffSites = new[] { "", "example.com" } });

        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        Assert.Equal(["example.com"], SitesIn(await reply.Content.ReadFromJsonAsync<JsonElement>()));
    }

    [Theory]
    [InlineData("""{"turnOffSites":[]}""")]
    [InlineData("""{"turnOffSites":"example.com"}""")]
    [InlineData("""{"sitesOff":["example.com"]}""")]
    public async Task A_page_can_only_turn_sites_off(string change)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsync("/settings/change", new StringContent(change, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Empty(tray.Notebook.Rows("site_off"));
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData(null)]
    public async Task Nobody_but_the_extension_and_the_apps_windows_turns_a_site_off(string? origin)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var stranger = tray.CallerFrom(origin);

        using var fromPage = await stranger.PostAsJsonAsync("/settings/change", new { turnOffSites = new[] { "example.com" } });
        using var fromWindow = await stranger.PostAsJsonAsync("/app/api/sites/off", new { site = "example.com" });

        Assert.Equal(HttpStatusCode.Forbidden, fromPage.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, fromWindow.StatusCode);
        Assert.Empty(tray.Notebook.Rows("site_off"));
    }

    // Nothing starts on a site that is off

    [Theory]
    [InlineData("https://example.com/stories/job-offer")]
    [InlineData("https://news.example.com/today")]
    [InlineData("https://WWW.Example.com./stories")]
    public async Task On_a_site_that_is_off_Explain_answers_with_one_notice_and_asks_and_saves_nothing(string pageUrl)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await TurnOffInWindowAsync(tray, "example.com");
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown(pageUrl: pageUrl)).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal(("notice", "site-off"), (TypeOf(notice), notice.GetProperty("kind").GetString()));
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("lookup"));
        Assert.Empty(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task On_a_site_that_is_off_a_saved_Lookup_is_not_shown_again_and_its_look_is_not_counted()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await TurnOffInWindowAsync(tray, "example.com");

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("site-off", Assert.Single(events).GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("repeat"));
    }

    [Fact]
    public async Task Another_website_still_explains()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await TurnOffInWindowAsync(tray, "example.com");
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown(pageUrl: "https://notexample.com/stories/job-offer")).ToListAsync();

        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task A_site_turned_back_on_explains_again()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await TurnOffInWindowAsync(tray, "example.com");
        await TurnOnInWindowAsync(tray, "example.com");
        tray.Claude.PlayBack(TurnedDownAnswer);

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(events[^1].GetProperty("saved").GetBoolean());
    }

    [Fact]
    public async Task More_and_Another_meaning_asked_from_a_panel_on_a_site_turned_off_since_answer_with_one_notice_and_change_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        await TurnOffInWindowAsync(tray, "example.com");

        var more = await tray.MoreAsync(lookupId, site: "news.example.com").ToListAsync();
        var anotherMeaning = await tray.AnotherMeaningAsync(lookupId, site: "example.com").ToListAsync();

        Assert.Equal("site-off", Assert.Single(more).GetProperty("kind").GetString());
        Assert.Equal("site-off", Assert.Single(anotherMeaning).GetProperty("kind").GetString());
        Assert.Single(tray.Claude.Requests);   // the Explain before the site was turned off
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("answer"))["rejected"]);
        Assert.Empty(tray.Notebook.Rows("more"));
    }

    [Fact]
    public async Task More_asked_from_a_panel_on_another_site_is_answered()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        await TurnOffInWindowAsync(tray, "example.org");
        tray.Claude.PlayBack("EXAMPLE: She turned down the music.\nTRANSLATION: صدای موسیقی را کم کرد.\n");

        var more = await tray.MoreAsync(lookupId, site: "example.com").ToListAsync();

        Assert.Equal("end", TypeOf(more[^1]));
    }

    [Fact]
    public async Task Pause_comes_before_a_site_that_is_off()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await TurnOffInWindowAsync(tray, "example.com");
        using (var paused = await tray.Window.PostAsJsonAsync("/app/api/settings", new { paused = true })) paused.EnsureSuccessStatusCode();

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("paused", Assert.Single(events).GetProperty("kind").GetString());
    }

    /// <summary>The settings the extension's copy is made from, as its background script asks for them.</summary>
    private static async Task<JsonElement> PageSettingsAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Extension.PostAsync("/settings", null);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A site typed in the main window's Sites section and added; gives back the settings the window gets after.</summary>
    private static async Task<JsonElement> TurnOffInWindowAsync(TrayUnderTest tray, string site)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/sites/off", new { site });
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A site's ✕ clicked in the main window; gives back the settings the window gets after.</summary>
    private static async Task<JsonElement> TurnOnInWindowAsync(TrayUnderTest tray, string site)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/sites/on", new { site });
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static List<string> SitesIn(JsonElement settings) =>
        settings.GetProperty("sitesOff").EnumerateArray().Select(site => site.GetString()!).ToList();
}
