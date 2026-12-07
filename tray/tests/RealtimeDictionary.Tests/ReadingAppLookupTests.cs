using System.Net.Http.Json;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Storage;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// A Lookup in a Windows reading app, through the tray app's reading side, on a fake desktop:
/// the test plays the hooks' events over windows that show pictures taken from the real
/// Foxit and Acrobat, Windows' own text recognition reads them, and the fake desktop records
/// what the panel's page is sent.
/// </summary>
public class ReadingAppLookupTests
{
    /// <summary>Where the Foxit window stands on the screen: not at its top left, so the picture's place counts.</summary>
    private static readonly ScreenRect FoxitPlace = new(100, 50, 100 + 1938, 50 + 1038);

    /// <summary>"astrakhan" on page 6 of the Sherlock Holmes PDF in Foxit, in the picture's pixels.</summary>
    private const int FoxitAstrakhanX = 489, FoxitAstrakhanY = 727;

    /// <summary>"astrakhan" on the same page in Acrobat, much smaller (about 10 pixels high), in the picture's pixels.</summary>
    private const int AcrobatAstrakhanX = 962, AcrobatAstrakhanY = 646;

    private const string AstrakhanSentence =
        "Heavy bands of astrakhan were slashed across the sleeves and fronts of his double-breasted coat, while the deep " +
        "blue cloak which was thrown over his shoulders was lined with flame-coloured silk and secured at the neck with " +
        "a brooch which consisted of a single flaming beryl.";

    private const string AstrakhanAnswer = """
        EXPRESSION: astrakhan
        HIGHLIGHT: astrakhan
        PRONUNCIATION: /ˌæstrəˈkæn/
        KIND: noun
        MEANING: پوست بره‌ی قره‌کل با پشم مجعد و سیاه، که برای یقه و سرآستین پالتو به کار می‌رفت.
        EQUIVALENTS: «پوست قره‌کل»، «آستراخان»
        """;

    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> FoxitOnPage6Async()
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var foxit = desktop.AddWindow("FoxitPDFReader.exe", FoxitPlace, FakeDesktop.Picture("foxit-page-6.png"));
        await PointerOverAsync(tray, FoxitPlace.Left + 400, FoxitPlace.Top + 400);
        return (tray, desktop, foxit);
    }

    /// <summary>Ctrl+clicks "astrakhan" in the Foxit window <see cref="FoxitOnPage6Async"/> opens.</summary>
    private static (HookAnswer Press, HookAnswer Release) CtrlClickAstrakhanInFoxit(FakeDesktop desktop) =>
        desktop.CtrlClick(FoxitPlace.Left + FoxitAstrakhanX, FoxitPlace.Top + FoxitAstrakhanY);

    /// <summary>The pointer comes over a window, and the reading side has had time to find out what program it is.</summary>
    private static async Task PointerOverAsync(TrayUnderTest tray, int x, int y)
    {
        tray.Desktop!.MoveTo(x, y);
        await tray.Server.ReadingApps!.WorkDoneAsync();
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_word_in_Foxit_is_swallowed_and_its_word_and_sentence_are_looked_up()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        var (press, release) = CtrlClickAstrakhanInFoxit(desktop);

        Assert.Equal(HookAnswer.Swallow, press);
        Assert.Equal(HookAnswer.Swallow, release);
        var reply = await desktop.ReplyAsync(id: 1);
        Assert.Equal("end", reply[^1].GetProperty("type").GetString());
        Assert.Equal($"Operation: Explain\nExplanation Language: Persian\n<sentence>{Marked(AstrakhanSentence, "astrakhan")}</sentence>",
            ReadersTurn(tray, 0));
    }

    [ReadsTextFact]
    public async Task The_small_text_of_Acrobat_is_read_too()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var place = new ScreenRect(0, 0, 1938, 1038);
        desktop.AddWindow("Acrobat.exe", place, FakeDesktop.Picture("acrobat-page-6.png"));
        await PointerOverAsync(tray, 400, 400);
        tray.Claude.PlayBack(AstrakhanAnswer);

        var (press, release) = desktop.CtrlClick(AcrobatAstrakhanX, AcrobatAstrakhanY);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        await desktop.ReplyAsync(id: 1);
        // At this size Windows misreads a letter of the first word ("Heaty"): such misreads go to the model as they are.
        var sent = Marked(AstrakhanSentence, "astrakhan")["Heavy".Length..];
        Assert.Matches($@"<sentence>He\w\w\w{System.Text.RegularExpressions.Regex.Escape(sent)}</sentence>$", ReadersTurn(tray, 0));
    }

    [ReadsTextFact(Skip = "Ticket 04: Windows reads Acrobat's Times at this size as \"Gennan\" and \"uncoulteous\" (see the ticket).")]
    public async Task Acrobats_larger_text_is_read_without_misreads()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        // Acrobat maximized, as Windows places it: its frame 9 pixels past the screen's edges.
        var place = new ScreenRect(-9, -9, 1929, 1029);
        desktop.AddWindow("Acrobat.exe", place, FakeDesktop.Picture("acrobat-page-6-larger.png"));
        await PointerOverAsync(tray, 900, 500);
        tray.Claude.PlayBack(AstrakhanAnswer);

        // "uncourteous" in "It is the German who is so uncourteous to his verbs."
        desktop.CtrlClick(place.Left + 1003, place.Top + 289);
        await desktop.ReplyAsync(id: 1);

        Assert.EndsWith("<sentence>It is the German who is so [[uncourteous]] to his verbs.</sentence>", ReadersTurn(tray, 0));
    }

    [ReadsTextFact]
    public async Task The_panel_opens_beside_the_reading_apps_window_with_the_word_and_is_sent_the_reply_as_it_comes()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClickAstrakhanInFoxit(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        var open = desktop.SentToPanel.First();
        Assert.Equal("open", open.GetProperty("type").GetString());
        Assert.Equal(1, open.GetProperty("id").GetInt32());
        Assert.Equal("astrakhan", open.GetProperty("word").GetString());
        Assert.Equal("Persian", open.GetProperty("language").GetString());
        Assert.Equal("medium", open.GetProperty("textSize").GetString());
        Assert.Equal("light", open.GetProperty("look").GetString());
        Assert.True(desktop.PanelShown);
        Assert.Equal(FoxitPlace, Assert.Single(desktop.PanelShownBeside));

        // The same events the local API streams to the extension: start, the labelled lines, the end.
        Assert.Equal("start", reply[0].GetProperty("type").GetString());
        Assert.Equal(
            [("EXPRESSION", "astrakhan"), ("HIGHLIGHT", "astrakhan"), ("PRONUNCIATION", "/ˌæstrəˈkæn/"), ("KIND", "noun"),
             ("MEANING", "پوست بره‌ی قره‌کل با پشم مجعد و سیاه، که برای یقه و سرآستین پالتو به کار می‌رفت."),
             ("EQUIVALENTS", "«پوست قره‌کل»، «آستراخان»")],
            LinesIn(reply));
        Assert.True(reply[^1].GetProperty("saved").GetBoolean());
    }

    [ReadsTextFact]
    public async Task The_Lookup_is_saved_in_General_with_the_reading_apps_name_and_its_trigger()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClickAstrakhanInFoxit(desktop);
        await desktop.ReplyAsync(id: 1);

        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(Notebook.GeneralId.ToString(), lookup["reading_source_id"]);
        Assert.Equal("Foxit", lookup["reading_app"]);
        Assert.Equal("ctrl-click", lookup["started_by"]);
        Assert.Equal("astrakhan", lookup["pointed_word"]);
        Assert.Equal(AstrakhanSentence, lookup["sentence"]);
        // No Reading Source is made for it: General is the only one.
        Assert.Equal([Notebook.GeneralId.ToString()], tray.Notebook.Rows("reading_source").Select(s => s["id"]));
    }

    [ReadsTextFact]
    public async Task A_second_Ctrl_click_on_the_same_word_is_a_repeat_with_no_new_call()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhanInFoxit(desktop);
        await desktop.ReplyAsync(id: 1);

        CtrlClickAstrakhanInFoxit(desktop);
        var repeat = await desktop.ReplyAsync(id: 2);

        Assert.True(repeat[0].GetProperty("repeat").GetBoolean());
        Assert.Single(tray.Claude.Requests);
        Assert.Single(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task A_name_is_shown_and_not_saved()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack("""
            EXPRESSION: astrakhan
            HIGHLIGHT: astrakhan
            PRONUNCIATION: /ˌæstrəˈkæn/
            KIND: name
            MEANING: نامی خاص.
            EQUIVALENTS: «آستراخان»
            """);

        CtrlClickAstrakhanInFoxit(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.False(reply[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task NO_EXPLANATION_is_shown_and_not_saved()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack("NO EXPLANATION: This is not English text.\n");

        CtrlClickAstrakhanInFoxit(desktop);
        var reply = await desktop.ReplyAsync(id: 1);

        Assert.Contains(LinesIn(reply), line => line.Label == "NO EXPLANATION");
        Assert.False(reply[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_empty_space_is_swallowed_and_does_nothing()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;

        var (press, release) = desktop.CtrlClick(FoxitPlace.Left + 1780, FoxitPlace.Top + 600);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), (press, release));
        Assert.Empty(desktop.SentToPanel);
        Assert.False(desktop.PanelShown);
        Assert.Empty(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task A_Ctrl_click_on_a_picture_does_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("FoxitPDFReader.exe", new ScreenRect(0, 0, 1938, 1038), FakeDesktop.Picture("foxit-cover.png"));
        await PointerOverAsync(tray, 700, 650);

        desktop.CtrlClick(700, 650);
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Empty(desktop.SentToPanel);
        Assert.Empty(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task Everything_but_a_Ctrl_click_reaches_the_reading_app()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        int x = FoxitPlace.Left + FoxitAstrakhanX, y = FoxitPlace.Top + FoxitAstrakhanY;

        // A plain click, a double-click, the wheel, the right button, and Ctrl with a key or the wheel.
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Click(x, y));
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.Click(x, y));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.Wheel, x, y));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.RightDown, x, y));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.RightUp, x, y));
        Assert.Equal(HookAnswer.LetThrough, desktop.Key(FakeDesktop.LeftCtrl, down: true));
        Assert.Equal(HookAnswer.LetThrough, desktop.Key('C', down: true));
        Assert.Equal(HookAnswer.LetThrough, desktop.Key('C', down: false));
        Assert.Equal(HookAnswer.LetThrough, desktop.Mouse(MouseAction.Wheel, x, y));
        Assert.Equal(HookAnswer.LetThrough, desktop.Key(FakeDesktop.LeftCtrl, down: false));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        Assert.Empty(desktop.SentToPanel);
    }

    [ReadsTextTheory]
    [InlineData("explorer.exe")]   // Ctrl+click chooses several files there
    [InlineData("chrome.exe")]     // the extension serves the browsers
    [InlineData("msedge.exe")]
    public async Task A_Ctrl_click_in_any_other_program_reaches_it(string programFile)
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow(programFile, new ScreenRect(0, 0, 1938, 1038), FakeDesktop.Picture("foxit-page-6.png"));
        await PointerOverAsync(tray, 400, 400);

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.CtrlClick(FoxitAstrakhanX, FoxitAstrakhanY));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Equal(0, desktop.PicturesTaken);
        Assert.Empty(desktop.SentToPanel);
    }

    [ReadsTextFact]
    public async Task A_reading_app_the_reading_side_has_not_seen_yet_is_let_alone_until_it_has()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("FoxitPDFReader.exe", new ScreenRect(0, 0, 1938, 1038), FakeDesktop.Picture("foxit-page-6.png"));

        // The hooks never wait for what a process is: the first click there goes through.
        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough), desktop.CtrlClick(FoxitAstrakhanX, FoxitAstrakhanY));
        await tray.Server.ReadingApps!.WorkDoneAsync();
        tray.Claude.PlayBack(AstrakhanAnswer);

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), desktop.CtrlClick(FoxitAstrakhanX, FoxitAstrakhanY));
    }

    [ReadsTextFact]
    public async Task Nothing_is_swallowed_while_the_app_is_paused()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Server.Settings.Switches.Set(paused: true);

        Assert.Equal((HookAnswer.LetThrough, HookAnswer.LetThrough),
            CtrlClickAstrakhanInFoxit(desktop));
        await tray.Server.ReadingApps!.WorkDoneAsync();

        Assert.Empty(desktop.SentToPanel);
    }

    [ReadsTextFact]
    public async Task A_link_clicked_after_the_app_was_paused_gets_the_paused_notice_and_no_call()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhanInFoxit(desktop);
        var end = (await desktop.ReplyAsync(id: 1))[^1];
        tray.Server.Settings.Switches.Set(paused: true);

        desktop.FromPanel(new { type = "more", id = 1, lookupId = end.GetProperty("lookupId").GetString() });

        var reply = await desktop.SentAsync(m => m.GetProperty("type").GetString() == "link-reply");
        Assert.Equal("notice", reply.GetProperty("event").GetProperty("type").GetString());
        Assert.Equal("paused", reply.GetProperty("event").GetProperty("kind").GetString());
        Assert.Single(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task The_panels_close_hides_it_and_the_Lookup_is_still_saved()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer, out var restOfAnswer, pauseBeforeLabel: "MEANING");

        CtrlClickAstrakhanInFoxit(desktop);
        await desktop.SentAsync(m => m.GetProperty("type").GetString() == "reply");
        desktop.FromPanel(new { type = "close", id = 1 });
        restOfAnswer.SetResult();

        Assert.False(desktop.PanelShown);
        await WaitUntilAsync(() => tray.Notebook.Rows("lookup").Count == 1);
    }

    [ReadsTextFact]
    public async Task The_panels_timing_is_kept_with_the_Lookup()
    {
        var (tray, desktop, _) = await FoxitOnPage6Async();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhanInFoxit(desktop);
        var end = (await desktop.ReplyAsync(id: 1))[^1];

        desktop.FromPanel(new { type = "timing", id = 1, lookupId = end.GetProperty("lookupId").GetString(), firstWordsMs = 1400, firstViewMs = 3100 });

        await WaitUntilAsync(() => tray.Notebook.Rows("lookup")[0]["first_words_ms"] is 1400L);
        Assert.Equal(3100L, tray.Notebook.Rows("lookup")[0]["first_view_ms"]);
    }

    [Fact]
    public async Task The_extensions_door_still_takes_only_a_web_page()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        // A request with a reading app's name and no page, as if the extension sent one.
        using var reply = await tray.Extension.PostAsJsonAsync("/explain", new
        {
            word = "astrakhan", wordStart = 15, sentence = AstrakhanSentence, trigger = "ctrl-click",
            readingApp = new { name = "Foxit" },
        });

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Empty(tray.Claude.Requests);
    }

    private static string Marked(string sentence, string word)
    {
        var at = sentence.IndexOf(word, StringComparison.Ordinal);
        return $"{sentence[..at]}[[{word}]]{sentence[(at + word.Length)..]}";
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("It never happened.");
            await Task.Delay(20);
        }
    }

    /// <summary>Why a test of the reading side can't run here: no English among Windows' text recognition languages.</summary>
    private static string? NoEnglishTextRecognition =>
        TextRecognition.InEnglish() is null ? "Windows here has no English text recognition, which the reading side needs." : null;

    private sealed class ReadsTextFactAttribute : FactAttribute
    {
        public ReadsTextFactAttribute() => Skip = NoEnglishTextRecognition;
    }

    private sealed class ReadsTextTheoryAttribute : TheoryAttribute
    {
        public ReadsTextTheoryAttribute() => Skip = NoEnglishTextRecognition;
    }
}
