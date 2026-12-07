using System.Net;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// What the panel in the Windows reading apps is sent to show, on a fake desktop: the replies to
/// its links, streamed into the same panel; the one-line notices of a Lookup that gets no
/// answer; and the panel's words, size and look as the reader chose them and Windows shows.
/// How the page shows them is tested with the page itself (extension/tests/windows-panel.spec.js).
/// </summary>
public class ReadingAppPanelRepliesTests
{
    /// <summary>An Example for "astrakhan", as More asks for one.</summary>
    private const string MoreAnswer =
        "EXAMPLE: She wore a coat with an [[astrakhan]] collar.\nTRANSLATION: «او پالتویی با یقه‌ی پوست قره‌کل پوشیده بود.»\n";

    /// <summary>Another reading of "astrakhan" in its sentence: the cloth woven to look like the fur.</summary>
    private const string OtherReading = """
        EXPRESSION: astrakhan
        HIGHLIGHT: astrakhan
        PRONUNCIATION: /ˌæstrəˈkæn/
        KIND: noun
        MEANING: پارچه‌ای با پرز حلقه‌حلقه که شبیه پوست قره‌کل بافته می‌شود.
        EQUIVALENTS: «پارچه‌ی آستراخان»
        """;

    /// <summary>What the API says when a spend limit set in the Console is reached, as in <see cref="CostLimitsTests"/>.</summary>
    private const string WorkspaceLimitReached =
        "You have reached your specified workspace API usage limits. You will regain access on 2027-01-01 at 00:00 UTC.";

    /// <summary>The events of a link's reply sent to the panel, up to and with its end or notice.</summary>
    private static async Task<List<JsonElement>> LinkReplyAsync(FakeDesktop desktop, int id, string what)
    {
        await desktop.SentAsync(m => IsLinkReply(m, id, what) && TypeOf(m.GetProperty("event")) is "end" or "notice");
        return [.. desktop.SentToPanel.Where(m => IsLinkReply(m, id, what)).Select(m => m.GetProperty("event"))];

        static bool IsLinkReply(JsonElement m, int id, string what) =>
            TypeOf(m) == "link-reply" && m.GetProperty("id").GetInt32() == id && m.GetProperty("what").GetString() == what;
    }

    private static int OpensSent(FakeDesktop desktop) => desktop.SentToPanel.Count(m => TypeOf(m) == "open");

    [ReadsTextFact]
    public async Task More_is_streamed_into_the_same_panel()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        var lookupId = (await desktop.ReplyAsync(id: 1))[^1].GetProperty("lookupId").GetString();
        tray.Claude.PlayBack(MoreAnswer);

        desktop.FromPanel(new { type = "more", id = 1, lookupId });
        var more = await LinkReplyAsync(desktop, id: 1, "more");

        Assert.Equal("EXAMPLE", LinesIn(more)[0].Label);
        Assert.Equal("end", TypeOf(more[^1]));
        Assert.Equal(1, OpensSent(desktop));
    }

    [ReadsTextFact]
    public async Task Another_meaning_is_streamed_into_the_same_panel_and_saved_with_the_Lookup()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        var lookupId = (await desktop.ReplyAsync(id: 1))[^1].GetProperty("lookupId").GetString();
        tray.Claude.PlayBack(OtherReading);

        desktop.FromPanel(new { type = "another-meaning", id = 1, lookupId });
        var another = await LinkReplyAsync(desktop, id: 1, "another-meaning");

        Assert.Contains(("MEANING", "پارچه‌ای با پرز حلقه‌حلقه که شبیه پوست قره‌کل بافته می‌شود."), LinesIn(another));
        Assert.True(another[^1].GetProperty("saved").GetBoolean());
        Assert.Equal(1, OpensSent(desktop));
        Assert.Equal(2, tray.Notebook.Rows("answer").Count);
    }

    [ReadsTextFact]
    public async Task Try_again_after_a_failed_Lookup_asks_again_for_the_same_word_and_sentence()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", "messages: text content blocks must be non-empty");
        CtrlClickAstrakhan(desktop);
        Assert.Equal("failed", (await desktop.ReplyAsync(id: 1))[^1].GetProperty("kind").GetString());
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.FromPanel(new { type = "retry", id = 1 });
        var again = await desktop.ReplyAsync(id: 2);

        Assert.True(again[^1].GetProperty("saved").GetBoolean());
        Assert.Equal("astrakhan", desktop.SentToPanel.Last(m => TypeOf(m) == "open").GetProperty("word").GetString());
        Assert.Equal(AstrakhanSentence, Assert.Single(tray.Notebook.Rows("lookup"))["sentence"]);
    }

    /// <summary>The one notice a Lookup gets in place of its answer, in the panel.</summary>
    private static async Task<string?> NoticeAsync(FakeDesktop desktop, int id = 1)
    {
        var reply = await desktop.ReplyAsync(id);
        var notice = Assert.Single(reply);
        Assert.Equal("notice", TypeOf(notice));
        return notice.GetProperty("kind").GetString();
    }

    [ReadsTextFact]
    public async Task At_20_dollars_the_panel_says_so_and_a_saved_Lookup_still_shows()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.PlayBack(AstrakhanAnswer, new FakeClaude.RecordedCall { OutputTokens = 2_000_000 });
        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        desktop.CtrlClick(Place.Left + 216, Place.Top + 727);   // "Heavy"
        var stopped = await NoticeAsync(desktop, id: 2);
        CtrlClickAstrakhan(desktop);
        var repeat = await desktop.ReplyAsync(id: 3);

        Assert.Equal("month-limit", stopped);
        Assert.True(repeat[0].GetProperty("repeat").GetBoolean());
        Assert.Contains(("EXPRESSION", "astrakhan"), LinesIn(repeat));
        Assert.Single(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task At_Anthropics_spend_limit_the_panel_says_so()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", WorkspaceLimitReached);

        CtrlClickAstrakhan(desktop);

        Assert.Equal("spend-limit", await NoticeAsync(desktop));
    }

    [ReadsTextFact]
    public async Task With_no_internet_the_panel_says_so()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.NoInternet = true;

        CtrlClickAstrakhan(desktop);

        Assert.Equal("offline", await NoticeAsync(desktop));
    }

    [ReadsTextFact]
    public async Task With_no_key_the_panel_says_so()
    {
        var (tray, desktop, _) = await StartAsync(apiKey: null);
        await using var _ = tray;

        CtrlClickAstrakhan(desktop);

        Assert.Equal("key-missing", await NoticeAsync(desktop));
        Assert.Empty(tray.Claude.Requests);
    }

    [ReadsTextFact]
    public async Task With_a_key_Anthropic_rejects_the_panel_says_so()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", "invalid x-api-key");

        CtrlClickAstrakhan(desktop);

        Assert.Equal("key-rejected", await NoticeAsync(desktop));
    }

    [ReadsTextFact]
    public async Task The_panel_speaks_the_language_and_takes_the_text_size_the_reader_chose_and_Windows_dark_look()
    {
        var (tray, desktop, _) = await StartAsync();
        await using var _ = tray;
        tray.Server.Settings.Choices.Set(explanationLanguage: "English", textSize: "large");
        desktop.AppsAreDark = true;
        tray.Claude.PlayBack(AstrakhanAnswer);

        CtrlClickAstrakhan(desktop);
        await desktop.ReplyAsync(id: 1);

        var open = desktop.SentToPanel.First(m => TypeOf(m) == "open");
        Assert.Equal(("English", "large", "dark"),
            (open.GetProperty("language").GetString(), open.GetProperty("textSize").GetString(), open.GetProperty("look").GetString()));
    }
}
