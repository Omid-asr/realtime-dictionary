using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The main window, and the small window by the clock, are pages the tray app serves, shown
/// in windows of the app's own; they use the same local API as the extension. Only those
/// windows may use it: their requests carry a secret made fresh at each start. Through the
/// main window the reader enters or replaces the API key, which never comes back, sets the
/// app to start with Windows, and exits; the small window opens the main window.
/// </summary>
public class MainWindowTests
{
    private const string AnotherKey = "sk-ant-api03-not-a-real-key-for-the-window-test-ABCD";

    // The page

    [Fact]
    public async Task The_main_window_gets_its_page_with_the_side_list_in_Persian()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var page = await tray.Window.GetAsync("/app/");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        var html = await page.Content.ReadAsStringAsync();
        foreach (var item in new[] { "نمای کلی", "دفترچه‌ی کلمه‌ها", "جست‌وجو", "پنل", "سایت‌های خاموش", "برنامه" })
            Assert.Contains(item, html);
    }

    [Fact]
    public async Task The_page_gets_the_same_Persian_font_as_the_panel()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var font = await tray.Window.GetAsync("/app/fonts/Vazirmatn-Variable.woff2");

        Assert.Equal(HttpStatusCode.OK, font.StatusCode);
        Assert.Equal("font/woff2", font.Content.Headers.ContentType?.MediaType);
        Assert.Equal(
            await File.ReadAllBytesAsync(Path.Combine(RepoFolder.Root, "extension", "src", "fonts", "Vazirmatn-Variable.woff2")),
            await font.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task The_page_runs_only_its_own_script_and_style_and_no_other_page_can_frame_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var page = await tray.Window.GetAsync("/app/");
        using var script = await tray.Window.GetAsync("/app/main-window.js");
        using var style = await tray.Window.GetAsync("/app/windows.css");

        var policy = string.Join(" ", page.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self'", policy);
        Assert.Contains("connect-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.DoesNotContain("unsafe-inline", policy);
        Assert.Equal("text/javascript", script.Content.Headers.ContentType?.MediaType);
        Assert.Equal("text/css", style.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_window_opening_its_page_sends_no_Origin_and_is_let_in()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var window = tray.CallerFrom(origin: null);
        window.DefaultRequestHeaders.Add(TrayServer.WindowSecretHeader, tray.Server.WindowSecret);

        using var page = await window.GetAsync("/app/");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    // The small window by the clock

    [Fact]
    public async Task The_small_window_gets_its_page_with_the_Notebook_button_and_the_way_to_the_main_window()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var page = await tray.Window.GetAsync("/app/small");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("دفترچه‌ی کلمه‌ها", html);
        Assert.Contains("تنظیمات و پنجره‌ی اصلی", html);
    }

    [Theory]
    [InlineData("notebook")]
    [InlineData("key")]
    [InlineData(null)]
    public async Task The_small_window_asks_the_app_to_open_the_main_window_on_a_section(string? section)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var open = await tray.Window.PostAsync("/app/api/open-main-window", JsonContent.Create(new { section }));

        Assert.Equal(HttpStatusCode.NoContent, open.StatusCode);
        Assert.Equal([section], tray.MainWindowAsked);
    }

    [Fact]
    public async Task A_section_the_main_window_does_not_have_is_refused()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var open = await tray.Window.PostAsync("/app/api/open-main-window", JsonContent.Create(new { section = "');alert(1);('" }));

        Assert.Equal(HttpStatusCode.BadRequest, open.StatusCode);
        Assert.Empty(tray.MainWindowAsked);
    }

    [Fact]
    public async Task The_sections_the_small_window_asks_for_are_the_main_windows_and_the_app_opens_each()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var mainScript = await tray.Window.GetStringAsync("/app/main-window.js");
        var smallPage = await tray.Window.GetStringAsync("/app/small");
        var pageSections = Regex.Match(mainScript, @"const SECTIONS = \[([^\]]*)\]").Groups[1].Value
            .Split(',').Select(name => name.Trim().Trim('"')).ToList();
        var askedFor = Regex.Matches(smallPage, "data-open=\"([^\"]*)\"").Select(match => match.Groups[1].Value)
            .Where(name => name.Length > 0).ToList();

        foreach (var section in pageSections)
        {
            using var open = await tray.Window.PostAsync("/app/api/open-main-window", JsonContent.Create(new { section }));
            Assert.Equal(HttpStatusCode.NoContent, open.StatusCode);
        }

        Assert.Contains("overview", pageSections);
        Assert.Contains("notebook", askedFor);
        Assert.All(askedFor, section => Assert.Contains(section, pageSections));
        Assert.Equal(pageSections, tray.MainWindowAsked);
    }

    // Who may use it

    public static TheoryData<string, string?, string?> Strangers => new()
    {
        { "no secret", "http://127.0.0.1:{port}", null },
        { "a wrong secret", "http://127.0.0.1:{port}", "0123456789ABCDEF" },
        { "the extension, without the secret", TrayUnderTest.ExtensionOrigin, null },
        { "a web page that somehow has the secret", "https://example.com", "{secret}" },
        { "a plain link", null, null },
    };

    [Theory]
    [MemberData(nameof(Strangers))]
    public async Task Only_the_apps_own_window_may_open_the_page_or_use_its_operations(string who, string? origin, string? secret)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var stranger = tray.CallerFrom(origin?.Replace("{port}", tray.Server.Port.ToString()));
        if (secret is not null) stranger.DefaultRequestHeaders.Add(TrayServer.WindowSecretHeader, secret.Replace("{secret}", tray.Server.WindowSecret));

        using var page = await stranger.GetAsync("/app/");
        using var smallPage = await stranger.GetAsync("/app/small");
        using var settings = await stranger.GetAsync("/app/api/settings");
        using var overview = await stranger.GetAsync("/app/api/overview");
        using var notebook = await stranger.GetAsync("/app/api/notebook");
        using var lookup = await stranger.GetAsync($"/app/api/notebook/{Guid.CreateVersion7()}");
        using var key = await stranger.PostAsync("/app/api/key", JsonContent.Create(new { key = AnotherKey }));
        using var open = await stranger.PostAsync("/app/api/open-main-window", JsonContent.Create(new { section = "notebook" }));
        using var exit = await stranger.PostAsync("/app/api/exit", null);
        using var check = await stranger.PostAsync("/app/api/connection/check", null);
        // The Notebook's changes: none of them works for a stranger, not even on a Lookup that is there.
        tray.Claude.PlayBack(Sentences.TurnedDownAnswer);
        var saved = (await tray.ExplainAsync(Sentences.TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString();
        using var sources = await stranger.GetAsync("/app/api/notebook/sources");
        using var known = await stranger.PostAsync("/app/api/notebook/known", JsonContent.Create(new { lookupId = saved, known = true }));
        using var flag = await stranger.PostAsync("/app/api/notebook/flag", JsonContent.Create(new { lookupId = saved, flagged = true }));
        using var delete = await stranger.PostAsync("/app/api/notebook/delete", JsonContent.Create(new { lookupIds = new[] { saved } }));
        using var move = await stranger.PostAsync("/app/api/notebook/move", JsonContent.Create(new { lookupIds = new[] { saved }, newSourceName = "x" }));
        using var rename = await stranger.PostAsync("/app/api/notebook/rename-source", JsonContent.Create(new { sourceId = Guid.Empty, name = "x" }));
        using var anki = await stranger.PostAsync("/app/api/notebook/anki", JsonContent.Create(new { }));
        using var backup = await stranger.PostAsync("/app/api/notebook/backup", JsonContent.Create(new { }));

        Assert.All([page, smallPage, settings, overview, notebook, lookup, key, open, exit, check, sources, known, flag, delete, move, rename, anki, backup],
            reply => Assert.Equal(HttpStatusCode.Forbidden, reply.StatusCode));
        Assert.Empty(tray.FilesAsked);
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("lookup"))["sent_to_anki"]);
        Assert.Single(NotebookTests.IdsIn(await tray.NotebookAsync()));
        Assert.Empty(tray.Notebook.Rows("known"));
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("lookup"))["flagged"]);
        Assert.DoesNotContain(tray.Notebook.Rows("reading_source"), source => (string?)source["name"] == "x");
        Assert.Equal(TrayUnderTest.TestApiKey, new ApiKeyStore(tray.DataFolder).Read());
        Assert.False(tray.ExitAsked.Task.IsCompleted, who);
        Assert.Empty(tray.MainWindowAsked);
    }

    [Fact]
    public async Task The_window_with_the_secret_is_refused_under_any_other_host_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/app/api/settings");
        request.Headers.Host = $"localhost:{tray.Server.Port}";

        using var reply = await tray.Window.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, reply.StatusCode);
    }

    [Fact]
    public async Task The_secret_is_made_fresh_at_each_start()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var before = tray.Server.WindowSecret;

        await tray.RestartAsync();

        Assert.NotEqual(before, tray.Server.WindowSecret);
        Assert.True(tray.Server.WindowSecret.Length >= 32);
        using var oldWindow = tray.WindowCaller(before);
        using var reply = await oldWindow.GetAsync("/app/api/settings");
        Assert.Equal(HttpStatusCode.Forbidden, reply.StatusCode);
    }

    [Fact]
    public async Task The_window_may_also_ask_what_the_extension_asks()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var health = await tray.Window.PostAsync("/health", null);

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    // The API key

    [Fact]
    public async Task Without_a_key_the_window_is_told_that_none_is_entered()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        var settings = await tray.WindowSettingsAsync();

        var key = settings.GetProperty("key");
        Assert.False(key.GetProperty("entered").GetBoolean());
        Assert.Equal(JsonValueKind.Null, key.GetProperty("endsWith").ValueKind);
        Assert.False(key.GetProperty("rejected").GetBoolean());
    }

    [Fact]
    public async Task A_key_entered_in_the_window_is_used_for_Lookups_and_only_its_last_four_characters_come_back()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        using var saved = await tray.Window.PostAsync("/app/api/key", JsonContent.Create(new { key = $"  {AnotherKey}\n" }));

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var reply = await saved.Content.ReadAsStringAsync();
        Assert.DoesNotContain(AnotherKey, reply);
        var key = JsonDocument.Parse(reply).RootElement.GetProperty("key");
        Assert.True(key.GetProperty("entered").GetBoolean());
        Assert.Equal("ABCD", key.GetProperty("endsWith").GetString());
        Assert.DoesNotContain(AnotherKey, (await tray.WindowSettingsAsync()).GetRawText());

        tray.Claude.PlayBack(Sentences.TurnedDownAnswer);
        await tray.ExplainAsync(Sentences.TurnedDown()).ToListAsync();
        Assert.Equal($"Bearer {AnotherKey}", tray.Claude.Requests[0].Headers["Authorization"]);
    }

    [Fact]
    public async Task A_new_key_takes_the_place_of_the_old_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var saved = await tray.Window.PostAsync("/app/api/key", JsonContent.Create(new { key = AnotherKey }));

        Assert.Equal(AnotherKey, new ApiKeyStore(tray.DataFolder).Read());
        Assert.Equal("ABCD", (await tray.WindowSettingsAsync()).GetProperty("key").GetProperty("endsWith").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_key_is_refused_and_the_old_one_stays(string empty)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var saved = await tray.Window.PostAsync("/app/api/key", JsonContent.Create(new { key = empty }));

        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(TrayUnderTest.TestApiKey, new ApiKeyStore(tray.DataFolder).Read());
    }

    [Fact]
    public async Task A_key_Anthropic_rejected_is_shown_as_rejected_until_another_one_is_entered()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("key").GetProperty("rejected").GetBoolean());
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", "invalid x-api-key");
        await tray.ExplainAsync(Sentences.TurnedDown()).ToListAsync();

        var afterTheLookup = (await tray.WindowSettingsAsync()).GetProperty("key");

        Assert.True(afterTheLookup.GetProperty("entered").GetBoolean());
        Assert.True(afterTheLookup.GetProperty("rejected").GetBoolean());
        using var saved = await tray.Window.PostAsync("/app/api/key", JsonContent.Create(new { key = AnotherKey }));
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("key").GetProperty("rejected").GetBoolean());
    }

    [Fact]
    public async Task A_key_Anthropic_rejected_is_still_shown_as_rejected_after_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", "invalid x-api-key");
        await tray.ExplainAsync(Sentences.TurnedDown()).ToListAsync();

        await tray.RestartAsync();

        Assert.True((await tray.WindowSettingsAsync()).GetProperty("key").GetProperty("rejected").GetBoolean());
    }

    // Start with Windows

    [Fact]
    public async Task On_its_first_start_the_app_sets_itself_to_start_with_Windows()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.Equal(TrayUnderTest.TestStartCommand, tray.StartWithWindowsEntry);
        var startWithWindows = (await tray.WindowSettingsAsync()).GetProperty("startWithWindows");
        Assert.True(startWithWindows.GetProperty("on").GetBoolean());
        Assert.True(startWithWindows.GetProperty("available").GetBoolean());
    }

    [Fact]
    public async Task Turned_off_it_is_taken_out_of_Windows_list_and_stays_off_after_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var changed = await tray.Window.PostAsync("/app/api/settings", JsonContent.Create(new { startWithWindows = false }));

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.False((await changed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("startWithWindows").GetProperty("on").GetBoolean());
        Assert.Null(tray.StartWithWindowsEntry);
        await tray.RestartAsync();
        Assert.Null(tray.StartWithWindowsEntry);
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("startWithWindows").GetProperty("on").GetBoolean());
    }

    [Fact]
    public async Task Turned_on_again_it_is_put_back_in_Windows_list()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var off = await tray.Window.PostAsync("/app/api/settings", JsonContent.Create(new { startWithWindows = false }));

        using var on = await tray.Window.PostAsync("/app/api/settings", JsonContent.Create(new { startWithWindows = true }));

        Assert.Equal(TrayUnderTest.TestStartCommand, tray.StartWithWindowsEntry);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("startWithWindows").GetProperty("on").GetBoolean());
    }

    [Fact]
    public async Task A_copy_that_cannot_start_on_its_own_adds_nothing_to_Windows_list_and_says_so()
    {
        await using var tray = await TrayUnderTest.StartAsync(startCommand: null);

        Assert.Null(tray.StartWithWindowsEntry);
        var startWithWindows = (await tray.WindowSettingsAsync()).GetProperty("startWithWindows");
        Assert.True(startWithWindows.GetProperty("on").GetBoolean());
        Assert.False(startWithWindows.GetProperty("available").GetBoolean());
    }

    [Fact]
    public async Task When_Windows_list_is_locked_the_switch_stays_as_it_was_and_the_app_still_starts()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var locked = tray.LockStartWithWindowsList();

        using var off = await tray.Window.PostAsync("/app/api/settings", JsonContent.Create(new { startWithWindows = false }));

        Assert.False(off.IsSuccessStatusCode);
        Assert.Equal(TrayUnderTest.TestStartCommand, tray.StartWithWindowsEntry);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("startWithWindows").GetProperty("on").GetBoolean());
        await tray.RestartAsync();
        Assert.Equal(HttpStatusCode.OK, (await tray.Window.GetAsync("/app/api/settings")).StatusCode);
    }

    [Fact]
    public async Task The_choice_is_kept_in_the_Notebook_file()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var off = await tray.Window.PostAsync("/app/api/settings", JsonContent.Create(new { startWithWindows = false }));

        var setting = Assert.Single(tray.Notebook.Rows("setting"), row => (string?)row["name"] == "start-with-windows");
        Assert.Equal("false", setting["value"]);
        Assert.True(tray.Notebook.Version >= 4);   // the settings table came with version 4
        // Ready for syncing and accounts, like every record.
        Assert.Equal(7, Guid.Parse((string)setting["id"]!).Version);
        Assert.Equal(Assert.Single(tray.Notebook.Rows("this_device"))["id"], setting["device_id"]);
        Assert.Equal((0L, null), (setting["deleted"], setting["owner_id"]));
        Assert.NotNull(setting["created_at"]);
        Assert.NotNull(setting["changed_at"]);
    }

    // Exit

    [Fact]
    public async Task Exit_in_the_window_asks_the_app_to_exit()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var exit = await tray.Window.PostAsync("/app/api/exit", null);

        Assert.Equal(HttpStatusCode.NoContent, exit.StatusCode);
        Assert.True(tray.ExitAsked.Task.IsCompleted);
    }
}
