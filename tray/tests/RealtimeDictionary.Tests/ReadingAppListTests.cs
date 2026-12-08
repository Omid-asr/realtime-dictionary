using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The list of the Windows reading apps, in the main window's "Reading apps" section: the five
/// tried ones, then the untried ones of the ready list, then the programs the reader added, each
/// with a switch. The switches and the added programs are settings of this PC.
/// </summary>
public class ReadingAppListTests
{
    [Fact]
    public async Task The_ready_list_comes_with_the_app_the_tried_ones_first_every_one_on()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var apps = AppsIn(await tray.WindowSettingsAsync());

        Assert.Equal(
            [
                ("Acrobat", "tried"), ("Foxit", "tried"), ("Kindle", "tried"), ("Thorium", "tried"), ("Word", "tried"),
                ("SumatraPDF", "not-tried"), ("PDF-XChange Editor", "not-tried"), ("PDF-XChange Viewer", "not-tried"),
                ("Nitro PDF Pro", "not-tried"), ("Okular", "not-tried"), ("Drawboard PDF", "not-tried"), ("Xodo", "not-tried"),
                ("PDFelement", "not-tried"), ("calibre E-book viewer", "not-tried"), ("Adobe Digital Editions", "not-tried"),
                ("Kobo Desktop", "not-tried"), ("Readest", "not-tried"),
            ],
            apps.Select(app => (app.Name, app.Group)));
        Assert.All(apps, app => Assert.True(app.On));
        // Acrobat is one reading app of two programs, the 64-bit one and the older 32-bit Reader.
        Assert.Equal("Acrobat.exe AcroRd32.exe", apps[0].Programs);
        // Office's other programs are left alone unless the reader adds them.
        Assert.DoesNotContain(apps.SelectMany(app => app.Programs.Split(' ')),
            program => program.ToLowerInvariant() is "powerpnt.exe" or "excel.exe" or "outlook.exe");
    }

    [Fact]
    public async Task A_reading_app_turned_off_with_its_switch_stays_off_after_a_restart_as_a_setting_of_this_PC()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var tablesBefore = tray.Notebook.Tables();

        var off = await SwitchAsync(tray, "FoxitPDFReader.exe", on: false);

        Assert.False(off.Single(app => app.Name == "Foxit").On);
        Assert.All(off.Where(app => app.Name != "Foxit"), app => Assert.True(app.On));
        await tray.RestartAsync();
        Assert.False(AppsIn(await tray.WindowSettingsAsync()).Single(app => app.Name == "Foxit").On);
        // A setting of this device, in the Notebook's own record of settings: no new table.
        Assert.Equal(tablesBefore, tray.Notebook.Tables());
        var setting = Assert.Single(tray.Notebook.Rows("setting"), row => row["name"] is "reading-apps");
        Assert.Equal(Assert.Single(tray.Notebook.Rows("this_device"))["id"], setting["device_id"]);
    }

    [Fact]
    public async Task Either_of_Acrobats_programs_turns_Acrobat_off_and_back_on()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.False((await SwitchAsync(tray, "acrord32.exe", on: false)).Single(app => app.Name == "Acrobat").On);
        Assert.True((await SwitchAsync(tray, "Acrobat.exe", on: true)).Single(app => app.Name == "Acrobat").On);
    }

    [Theory]
    [InlineData("notepad.exe")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_switch_for_a_program_not_on_the_list_is_refused(string? programFile)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/switch", new { programFile, on = false });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.DoesNotContain(tray.Notebook.Rows("setting"), row => row["name"] is "reading-apps");
    }

    // Programs the reader adds

    [Fact]
    public async Task Add_a_program_lists_the_programs_with_a_window_open_now_but_the_app_itself_the_browsers_and_those_on_the_list()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        foreach (var program in new[] { "notepad.exe", "RealtimeDictionary.exe", "chrome.exe", "msedge.exe", "FoxitPDFReader.exe", "EXCEL.EXE" })
            desktop.AddWindow(program, new ScreenRect(0, 0, 800, 600));
        // A program with two windows open is listed once.
        desktop.AddWindow("notepad.exe", new ScreenRect(900, 0, 1700, 600));
        desktop.ProgramNames["EXCEL.EXE"] = "Microsoft Excel";
        // The frame Windows puts around every Store app (Settings, Calculator, Photos…): added, it would make each a reading app.
        desktop.AddWindow("ApplicationFrameHost.exe", new ScreenRect(0, 0, 800, 600));
        // One run as administrator: Windows lets the app neither read its windows nor act in them.
        desktop.AddWindow("regedit.exe", new ScreenRect(0, 0, 800, 600), asAdministrator: true);

        var open = await OpenProgramsAsync(tray);

        Assert.Equal([("EXCEL.EXE", "Microsoft Excel"), ("notepad.exe", "notepad")], open);
    }

    [Theory]
    [InlineData("EXCEL.EXE", "Microsoft Excel", "Microsoft Office", "Microsoft Excel")]
    [InlineData("Notepad.exe", "Notepad.exe", "Notepad", "Notepad")]   // Windows 11's Notepad, as seen in ticket 06's hand check
    [InlineData("tool.exe", "TOOL.EXE", null, "tool")]
    [InlineData("tool.exe", " ", "", "tool")]
    [InlineData("tool.exe", null, " Tool Maker ", "Tool Maker")]
    public void An_open_program_is_named_by_its_description_unless_that_is_only_its_file_name_else_its_product_else_its_file(
        string programFile, string? description, string? productName, string name) =>
        Assert.Equal(name, OpenProgram.NameFrom(programFile, description, productName));

    [ReadsTextFact]
    public async Task A_program_added_from_those_open_is_last_on_the_list_and_its_Ctrl_click_is_a_Lookup_saved_with_its_name()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("notepad.exe", FoxitOnPage6.Place, FakeDesktop.Picture("foxit-page-6.png"));
        desktop.ProgramNames["notepad.exe"] = "Notepad";
        await FoxitOnPage6.PointerOverAsync(tray, FoxitOnPage6.Place.Left + 400, FoxitOnPage6.Place.Top + 400);
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        tray.Claude.PlayBack(FoxitOnPage6.AstrakhanAnswer);

        var apps = await AddAsync(tray, "notepad.exe");

        Assert.Equal(new ListedApp("Notepad", "added", true, "notepad.exe"), apps[^1]);
        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await desktop.ReplyAsync(id: 1);
        Assert.Equal("Notepad", Assert.Single(tray.Notebook.Rows("lookup"))["reading_app"]);
        Assert.DoesNotContain(await OpenProgramsAsync(tray), program => program.ProgramFile == "notepad.exe");
        await tray.RestartAsync();
        Assert.Equal(apps, AppsIn(await tray.WindowSettingsAsync()));
    }

    [Theory]
    [InlineData("winword.exe")]          // on the list already
    [InlineData("chrome.exe")]           // the extension serves the browsers
    [InlineData("RealtimeDictionary.exe")]
    [InlineData("calc.exe")]             // no window open
    [InlineData(null)]
    public async Task A_program_that_is_not_open_now_or_may_not_be_added_is_refused(string? programFile)
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        foreach (var program in new[] { "WINWORD.EXE", "chrome.exe", "RealtimeDictionary.exe" })
            tray.Desktop!.AddWindow(program, new ScreenRect(0, 0, 800, 600));

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/add", new { programFile });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.DoesNotContain(AppsIn(await tray.WindowSettingsAsync()), app => app.Group == "added");
    }

    [ReadsTextFact]
    public async Task A_program_the_reader_added_and_removed_is_left_alone_and_can_be_added_again()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("notepad.exe", FoxitOnPage6.Place, FakeDesktop.Picture("foxit-page-6.png"));
        await FoxitOnPage6.PointerOverAsync(tray, FoxitOnPage6.Place.Left + 400, FoxitOnPage6.Place.Top + 400);
        await AddAsync(tray, "notepad.exe");
        await SwitchAsync(tray, "notepad.exe", on: false);

        var apps = await RemoveAsync(tray, "NOTEPAD.EXE");

        Assert.DoesNotContain(apps, app => app.Group == "added");
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        Assert.Contains(await OpenProgramsAsync(tray), program => program.ProgramFile == "notepad.exe");
        // Added again, it is on, as a program newly added is.
        Assert.True((await AddAsync(tray, "notepad.exe"))[^1].On);
    }

    [Theory]
    [InlineData("WINWORD.EXE")]   // on the ready list: it can be turned off, not removed
    [InlineData("notepad.exe")]   // never added
    [InlineData(null)]
    public async Task Only_a_program_the_reader_added_can_be_removed(string? programFile)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/remove", new { programFile });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Contains(AppsIn(await tray.WindowSettingsAsync()), app => app.Name == "Word");
    }

    // Where the dictionary works

    [ReadsTextFact]
    public async Task In_a_reading_app_turned_off_a_Ctrl_click_reaches_it_and_nothing_starts()
    {
        var (tray, desktop, _) = await FoxitOnPage6.StartAsync();
        await using var _ = tray;
        await SwitchAsync(tray, "FoxitPDFReader.exe", on: false);

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        Assert.Empty(desktop.SentToPanel);
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_whose_reading_app_is_turned_off_before_its_release_starts_nothing()
    {
        var (tray, desktop, _) = await FoxitOnPage6.StartAsync();
        await using var _ = tray;
        var (x, y) = (FoxitOnPage6.Place.Left + FoxitOnPage6.AstrakhanX, FoxitOnPage6.Place.Top + FoxitOnPage6.AstrakhanY);
        desktop.Key(FakeDesktop.LeftCtrl, down: true);
        Assert.Equal(HookAnswer.Swallow, desktop.Mouse(MouseAction.LeftDown, x, y));

        await SwitchAsync(tray, "FoxitPDFReader.exe", on: false);
        // The release of a swallowed press is swallowed too, but no model is asked.
        Assert.Equal(HookAnswer.Swallow, desktop.Mouse(MouseAction.LeftUp, x, y));
        desktop.Key(FakeDesktop.LeftCtrl, down: false);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Empty(desktop.SentToPanel);
        Assert.Empty(tray.Claude.Requests);
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task A_reading_app_turned_on_again_in_the_main_window_works_at_once()
    {
        var (tray, desktop, _) = await FoxitOnPage6.StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(FoxitOnPage6.AstrakhanAnswer);
        await SwitchAsync(tray, "FoxitPDFReader.exe", on: false);
        FoxitOnPage6.CtrlClickAstrakhan(desktop);

        await SwitchAsync(tray, "FoxitPDFReader.exe", on: true);

        // No move of the pointer in between: what the hooks know of Foxit's process is asked again of the list.
        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await desktop.ReplyAsync(id: 1);
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task While_paused_a_Ctrl_click_in_a_program_the_reader_added_reaches_it_too()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("notepad.exe", FoxitOnPage6.Place, FakeDesktop.Picture("foxit-page-6.png"));
        await FoxitOnPage6.PointerOverAsync(tray, FoxitOnPage6.Place.Left + 400, FoxitOnPage6.Place.Top + 400);
        await AddAsync(tray, "notepad.exe");

        using (var pause = await tray.Window.PostAsJsonAsync("/app/api/settings", new { paused = true })) pause.EnsureSuccessStatusCode();

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.Equal(0, desktop.PicturesTaken);
    }

    [ReadsTextFact]
    public async Task Turn_off_in_this_program_in_the_panel_turns_its_reading_app_off_for_this_PC_and_closes_the_panel()
    {
        var (tray, desktop, _) = await FoxitOnPage6.StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(FoxitOnPage6.AstrakhanAnswer);
        FoxitOnPage6.CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        // The panel shows once its page has measured what it shows.
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 200, left = 1572, top = 16 });
        Assert.True(desktop.PanelShown);

        desktop.FromPanel(new { type = "turn-off", id = 1 });

        Assert.False(desktop.PanelShown);
        Assert.False(AppsIn(await tray.WindowSettingsAsync()).Single(app => app.Name == "Foxit").On);
        Assert.Contains(tray.Notebook.Rows("setting"), row => row["name"] is "reading-apps");
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await tray.Server.ReadingApps!.WorkDoneAsync();
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task The_panel_of_a_Lookup_closes_when_its_reading_app_is_turned_off_in_the_main_window()
    {
        var (tray, desktop, _) = await FoxitOnPage6.StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(FoxitOnPage6.AstrakhanAnswer);
        FoxitOnPage6.CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);
        // The panel shows once its page has measured what it shows.
        desktop.FromPanel(new { type = "size", id = 1, width = 350, height = 200, left = 1572, top = 16 });
        Assert.True(desktop.PanelShown);

        await SwitchAsync(tray, "FoxitPDFReader.exe", on: false);

        Assert.False(desktop.PanelShown);
    }

    /// <summary>Windows lets the app neither read nor act in the windows of a program run as administrator.</summary>
    [ReadsTextFact]
    public async Task A_reading_app_running_as_administrator_is_let_through()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("FoxitPDFReader.exe", FoxitOnPage6.Place, FakeDesktop.Picture("foxit-page-6.png"), asAdministrator: true);
        await FoxitOnPage6.PointerOverAsync(tray, FoxitOnPage6.Place.Left + 400, FoxitOnPage6.Place.Top + 400);

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), FoxitOnPage6.CtrlClickAstrakhan(desktop));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        Assert.Empty(desktop.SentToPanel);
    }

    // The main window's section

    [Fact]
    public async Task The_main_window_has_the_Reading_apps_section_after_Sites_turned_off()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var main = await tray.Window.GetStringAsync("/app/");

        var sites = main.IndexOf("data-go=\"sites\">", StringComparison.Ordinal);
        var apps = main.IndexOf("data-go=\"apps\">برنامه‌های خواندن<", StringComparison.Ordinal);
        Assert.InRange(apps, sites + 1, main.IndexOf("data-go=\"app\">", StringComparison.Ordinal));
        Assert.Contains("id=\"apps-list\"", main);
        Assert.Contains("افزودن برنامه", main);
        Assert.Contains("در این برنامه خاموش شود", main);
        // What to do when Windows can't read English text.
        Assert.Contains("id=\"no-english\"", main);
        // Ctrl+click, in the Lookup section, works in the reading apps too.
        Assert.Contains("برنامه‌های خواندن", Regex.Match(main, "<section id=\"lookup\".*?</section>", RegexOptions.Singleline).Value);
    }

    // English text recognition, which Windows may not have

    [Fact]
    public async Task Without_English_text_recognition_the_reading_side_does_nothing_and_the_main_window_knows()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true, englishText: false);

        // The mouse and the keyboard are left alone altogether.
        Assert.False(tray.Desktop!.Hooked);
        Assert.False((await tray.WindowSettingsAsync()).GetProperty("readsEnglish").GetBoolean());
    }

    [ReadsTextFact]
    public async Task With_English_text_recognition_the_main_window_knows_it_too()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);

        Assert.True(tray.Desktop!.Hooked);
        Assert.True((await tray.WindowSettingsAsync()).GetProperty("readsEnglish").GetBoolean());
    }

    /// <summary>Turns a reading app on or off with its switch in the main window; gives back the list then.</summary>
    internal static async Task<List<ListedApp>> SwitchAsync(TrayUnderTest tray, string programFile, bool on)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/switch", new { programFile, on });
        reply.EnsureSuccessStatusCode();
        return AppsIn(await reply.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// <summary>The programs "Add a program" offers, as the main window gets them: each program file with its name.</summary>
    internal static async Task<List<(string ProgramFile, string Name)>> OpenProgramsAsync(TrayUnderTest tray)
    {
        using var reply = await tray.Window.GetAsync("/app/api/reading-apps/open");
        reply.EnsureSuccessStatusCode();
        return
        [
            .. (await reply.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("programs").EnumerateArray()
                .Select(program => (program.GetProperty("programFile").GetString()!, program.GetProperty("name").GetString()!)),
        ];
    }

    /// <summary>Adds a program open now, as "Add a program" does; gives back the list then.</summary>
    internal static async Task<List<ListedApp>> AddAsync(TrayUnderTest tray, string programFile)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/add", new { programFile });
        reply.EnsureSuccessStatusCode();
        return AppsIn(await reply.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// <summary>Removes a program the reader added, with its ✕ in the main window; gives back the list then.</summary>
    internal static async Task<List<ListedApp>> RemoveAsync(TrayUnderTest tray, string programFile)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/reading-apps/remove", new { programFile });
        reply.EnsureSuccessStatusCode();
        return AppsIn(await reply.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// <summary>A reading app as the main window gets it; its program files one after another, with a space between.</summary>
    internal sealed record ListedApp(string Name, string Group, bool On, string Programs);

    internal static List<ListedApp> AppsIn(JsonElement settings) =>
    [
        .. settings.GetProperty("readingApps").EnumerateArray().Select(app => new ListedApp(
            app.GetProperty("name").GetString()!, app.GetProperty("group").GetString()!, app.GetProperty("on").GetBoolean(),
            string.Join(' ', app.GetProperty("programs").EnumerateArray().Select(program => program.GetString()!)))),
    ];
}
