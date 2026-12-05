using System.Net;
using System.Text;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

public class ApiKeyTests
{
    private static readonly object AnyLookup = Sentences.TurnedDown();

    [Fact]
    public async Task Without_a_key_Explain_says_so_and_never_calls_Claude()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);

        var events = await tray.ExplainAsync(AnyLookup).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("notice", notice.GetProperty("type").GetString());
        Assert.Equal("key-missing", notice.GetProperty("kind").GetString());
        Assert.Empty(tray.Claude.Requests);
    }

    [Fact]
    public async Task A_key_Anthropic_rejects_is_reported_as_rejected()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", "invalid x-api-key");

        var events = await tray.ExplainAsync(AnyLookup).ToListAsync();

        var notice = Assert.Single(events);
        Assert.Equal("key-rejected", notice.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task The_key_is_stored_encrypted_and_only_the_app_reads_it_back()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(Sentences.TurnedDownAnswer);

        await tray.ExplainAsync(AnyLookup).ToListAsync();

        // The app could use the key it stored...
        Assert.Equal($"Bearer {TrayUnderTest.TestApiKey}", tray.Claude.Requests[0].Headers["Authorization"]);
        // ...but no file in its data folder holds the key in a readable form.
        var files = Directory.GetFiles(tray.DataFolder, "*", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            // Read while the app has its files open.
            using var open = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bytes = new byte[open.Length];
            open.ReadExactly(bytes);
            Assert.DoesNotContain(TrayUnderTest.TestApiKey, Encoding.UTF8.GetString(bytes));
            Assert.DoesNotContain(TrayUnderTest.TestApiKey, Encoding.Unicode.GetString(bytes));
        }
    }

    [Fact]
    public async Task The_key_never_appears_in_anything_sent_to_the_extension()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TrayUnderTest.Recording("explain-turned-down-persian.txt"));
        tray.Claude.FailWith(HttpStatusCode.Unauthorized, "authentication_error", $"invalid x-api-key: {TrayUnderTest.TestApiKey}");

        var replies = new List<HttpResponseMessage>
        {
            await tray.Extension.PostAsync("/health", null),
            await tray.Extension.PostAsync("/explain", System.Net.Http.Json.JsonContent.Create(AnyLookup)),
            await tray.Extension.PostAsync("/explain", System.Net.Http.Json.JsonContent.Create(AnyLookup)),
        };

        foreach (var reply in replies)
        {
            Assert.DoesNotContain(TrayUnderTest.TestApiKey, reply.Headers.ToString());
            Assert.DoesNotContain(TrayUnderTest.TestApiKey, await reply.Content.ReadAsStringAsync());
        }
    }
}
