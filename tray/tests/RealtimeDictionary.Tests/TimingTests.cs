using System.Net;
using System.Net.Http.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Only the extension knows how long the reader really waited, so it reports the two
/// times once the first view is on screen, and they are stored with the Lookup.
/// </summary>
public class TimingTests
{
    [Fact]
    public async Task The_times_the_extension_reports_are_stored_with_the_Lookup()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var lookupId = events[^1].GetProperty("lookupId").GetString();
        Assert.Null(Assert.Single(tray.Notebook.Rows("lookup"))["first_words_ms"]);

        using var reply = await tray.Extension.PostAsJsonAsync("/timing", new { lookupId, firstWordsMs = 640, firstViewMs = 1480 });

        Assert.Equal(HttpStatusCode.NoContent, reply.StatusCode);
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(640L, lookup["first_words_ms"]);
        Assert.Equal(1480L, lookup["first_view_ms"]);
    }

    [Fact]
    public async Task The_times_of_the_first_showing_are_kept_when_another_report_comes()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var lookupId = events[^1].GetProperty("lookupId").GetString();
        using var first = await tray.Extension.PostAsJsonAsync("/timing", new { lookupId, firstWordsMs = 640, firstViewMs = 1480 });

        using var second = await tray.Extension.PostAsJsonAsync("/timing", new { lookupId, firstWordsMs = 3, firstViewMs = 9 });

        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal(640L, lookup["first_words_ms"]);
        Assert.Equal(1480L, lookup["first_view_ms"]);
    }

    [Fact]
    public async Task A_report_for_a_Lookup_the_Notebook_does_not_have_is_turned_away()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Extension.PostAsJsonAsync(
            "/timing", new { lookupId = "01a2474f-9f8a-7000-8000-000000000000", firstWordsMs = 640, firstViewMs = 1480 });

        Assert.Equal(HttpStatusCode.NotFound, reply.StatusCode);
    }

    [Theory]
    [InlineData("""{"firstWordsMs":640,"firstViewMs":1480}""")]                            // no Lookup
    [InlineData("""{"lookupId":"not-an-id","firstWordsMs":640,"firstViewMs":1480}""")]
    [InlineData("""{"lookupId":"{id}","firstViewMs":1480}""")]                            // a time missing
    [InlineData("""{"lookupId":"{id}","firstWordsMs":-1,"firstViewMs":1480}""")]          // before the trigger
    [InlineData("""{"lookupId":"{id}","firstWordsMs":1480,"firstViewMs":640}""")]         // the whole view before its first words
    [InlineData("""{"lookupId":"{id}","firstWordsMs":640,"firstViewMs":86400000}""")]     // a day: not a wait
    [InlineData("""{"lookupId":"{id}","firstWordsMs":"soon","firstViewMs":1480}""")]
    [InlineData("not json")]
    public async Task A_report_that_makes_no_sense_is_refused_and_changes_nothing(string body)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var lookupId = events[^1].GetProperty("lookupId").GetString()!;

        using var content = new StringContent(body.Replace("{id}", lookupId), System.Text.Encoding.UTF8, "application/json");
        using var reply = await tray.Extension.PostAsync("/timing", content);

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Null(Assert.Single(tray.Notebook.Rows("lookup"))["first_words_ms"]);
    }

    [Fact]
    public async Task Only_the_extension_may_report_times()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        var lookupId = events[^1].GetProperty("lookupId").GetString();
        using var webPage = tray.CallerFrom("https://example.com");

        using var reply = await webPage.PostAsJsonAsync("/timing", new { lookupId, firstWordsMs = 640, firstViewMs = 1480 });

        Assert.Equal(HttpStatusCode.Forbidden, reply.StatusCode);
        Assert.Null(Assert.Single(tray.Notebook.Rows("lookup"))["first_words_ms"]);
    }
}
