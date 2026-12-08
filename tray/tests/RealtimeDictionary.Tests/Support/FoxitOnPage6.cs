using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// Foxit on the fake desktop, showing page 6 of the Sherlock Holmes PDF as the real Foxit drew
/// it, with the pointer already over it: the start of most tests of the reading side.
/// </summary>
public static class FoxitOnPage6
{
    /// <summary>Where the Foxit window stands on the screen: not at its top left, so the picture's place counts.</summary>
    public static readonly ScreenRect Place = new(100, 50, 100 + 1938, 50 + 1038);

    /// <summary>"astrakhan" on page 6 in Foxit, in the picture's pixels.</summary>
    public const int AstrakhanX = 489, AstrakhanY = 727;

    public const string AstrakhanSentence =
        "Heavy bands of astrakhan were slashed across the sleeves and fronts of his double-breasted coat, while the deep " +
        "blue cloak which was thrown over his shoulders was lined with flame-coloured silk and secured at the neck with " +
        "a brooch which consisted of a single flaming beryl.";

    public const string AstrakhanAnswer = """
        EXPRESSION: astrakhan
        HIGHLIGHT: astrakhan
        PRONUNCIATION: /ˌæstrəˈkæn/
        KIND: noun
        MEANING: پوست بره‌ی قره‌کل با پشم مجعد و سیاه، که برای یقه و سرآستین پالتو به کار می‌رفت.
        EQUIVALENTS: «پوست قره‌کل»، «آستراخان»
        """;

    /// <summary>The tray app with a fake desktop that shows Foxit on page 6, the pointer over it.</summary>
    /// <param name="apiKey">The key the app has; null for none.</param>
    public static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> StartAsync(string? apiKey = TrayUnderTest.TestApiKey)
    {
        var tray = await TrayUnderTest.StartAsync(apiKey: apiKey, desktop: true);
        var desktop = tray.Desktop!;
        var foxit = desktop.AddWindow("FoxitPDFReader.exe", Place, FakeDesktop.Picture("foxit-page-6.png"));
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        return (tray, desktop, foxit);
    }

    /// <summary>Ctrl+clicks "astrakhan" in the Foxit window <see cref="StartAsync"/> opens.</summary>
    public static (HookAnswer Press, HookAnswer Release) CtrlClickAstrakhan(FakeDesktop desktop) =>
        desktop.CtrlClick(Place.Left + AstrakhanX, Place.Top + AstrakhanY);

    /// <summary>No Lookup started: the panel was sent nothing, and Claude was asked nothing.</summary>
    public static void AssertNothingStarted(TrayUnderTest tray)
    {
        Assert.Empty(tray.Desktop!.SentToPanel);
        Assert.Empty(tray.Claude.Requests);
    }

    /// <summary>The pointer comes over a window, and the reading side has had time to find out what program it is.</summary>
    public static async Task PointerOverAsync(TrayUnderTest tray, int x, int y)
    {
        tray.Desktop!.MoveTo(x, y);
        await tray.Server.ReadingApps!.WorkDoneAsync();
    }

    /// <summary>Waits until something is so: what the reading side does after a reply arrives is done on other threads.</summary>
    public static async Task WaitUntilAsync(Func<bool> condition)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("It never happened.");
            await Task.Delay(20);
        }
    }
}
