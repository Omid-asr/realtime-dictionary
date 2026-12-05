using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

public class WhoMayCallTests
{
    private static readonly object AnyLookup = new { word = "cat", wordStart = 4, sentence = "The cat sat." };

    [Fact]
    public async Task The_health_check_answers_the_extension_with_the_apps_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var reply = await tray.HealthAsync();

        Assert.Equal("RealtimeDictionary", reply.GetProperty("app").GetString());
    }

    [Theory]
    [InlineData("https://example.com")]                                      // a web page
    [InlineData("chrome-extension://aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]       // another extension
    [InlineData("http://127.0.0.1")]
    [InlineData("null")]
    [InlineData(null)]                                                       // a plain link, or another program
    public async Task A_caller_that_is_not_the_extension_is_refused(string? origin)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var stranger = tray.CallerFrom(origin);

        using var health = await stranger.PostAsync("/health", null);
        using var explain = await stranger.PostAsync("/explain", JsonContent.Create(AnyLookup));

        Assert.Equal(HttpStatusCode.Forbidden, health.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, explain.StatusCode);
        Assert.Equal("", await health.Content.ReadAsStringAsync());
        Assert.False(explain.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Empty(tray.Claude.Requests);
    }

    [Theory]
    [InlineData("localhost:{port}")]
    [InlineData("evil.example:{port}")]      // a web name that was pointed at 127.0.0.1
    [InlineData("127.0.0.1")]
    [InlineData("127.0.0.1:1")]
    public async Task A_request_addressed_to_any_other_host_name_is_refused(string host)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/health");
        request.Headers.Host = host.Replace("{port}", tray.Server.Port.ToString());

        using var reply = await tray.Extension.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, reply.StatusCode);
    }

    [Fact]
    public async Task The_app_listens_on_the_first_free_port_of_its_list()
    {
        var taken = TrayUnderTest.FreePort();
        using var otherProgram = new TcpListener(IPAddress.Loopback, taken);
        otherProgram.Start();
        var free = TrayUnderTest.FreePort();
        var alsoFree = TrayUnderTest.FreePort();

        await using var tray = await TrayUnderTest.StartAsync(ports: [taken, free, alsoFree]);

        Assert.Equal(free, tray.Server.Port);
        var reply = await tray.HealthAsync();
        Assert.Equal("RealtimeDictionary", reply.GetProperty("app").GetString());
    }

    [Fact]
    public async Task When_every_port_is_taken_the_app_says_so()
    {
        var taken = TrayUnderTest.FreePort();
        using var otherProgram = new TcpListener(IPAddress.Loopback, taken);
        otherProgram.Start();

        var error = await Assert.ThrowsAsync<IOException>(() => TrayUnderTest.StartAsync(ports: [taken]));

        Assert.Contains(taken.ToString(), error.Message);
    }

    [Fact]
    public async Task The_extension_as_it_is_in_this_repo_is_the_caller_the_app_expects()
    {
        var extension = Path.Combine(RepoRoot(), "extension", "src");

        // Chrome and Edge make an unpacked extension's id from the key in its manifest:
        // the first 16 bytes of the key's SHA-256, written with the letters a to p.
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(extension, "manifest.json")));
        var key = Convert.FromBase64String(manifest.RootElement.GetProperty("key").GetString()!);
        var id = string.Concat(System.Security.Cryptography.SHA256.HashData(key).Take(16)
            .SelectMany(b => new[] { (char)('a' + (b >> 4)), (char)('a' + (b & 15)) }));
        await using var tray = await TrayUnderTest.StartAsync();
        using var extensionById = tray.CallerFrom($"chrome-extension://{id}");
        using var health = await extensionById.PostAsync("/health", null);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        // The extension looks for the app on the same ports the app listens on.
        var client = File.ReadAllText(Path.Combine(extension, "tray-client.js"));
        var list = System.Text.RegularExpressions.Regex.Match(client, @"TRAY_PORTS = \[([\d,\s]+)\]").Groups[1].Value;
        Assert.Equal(TrayServer.DefaultPorts, list.Split(',').Select(int.Parse));
    }

    private static string RepoRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "extension", "src", "manifest.json"))) return folder.FullName;
        throw new InvalidOperationException("The extension folder was not found above the tests.");
    }

    [Fact]
    public async Task The_app_cannot_be_reached_from_the_network()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        // The PC's other addresses (its network card, IPv6 loopback) must not answer on the app's port.
        var others = (await Dns.GetHostAddressesAsync(Dns.GetHostName()))
            .Where(a => !IPAddress.IsLoopback(a))
            .Append(IPAddress.IPv6Loopback);
        foreach (var address in others)
        {
            using var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await Assert.ThrowsAnyAsync<Exception>(async () => await socket.ConnectAsync(address, tray.Server.Port, patience.Token));
        }
    }
}
