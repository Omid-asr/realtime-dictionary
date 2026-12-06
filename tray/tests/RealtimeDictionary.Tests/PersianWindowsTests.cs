using System.Globalization;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>Tests that change how this whole process writes dates and numbers, so they run alone.</summary>
[CollectionDefinition(nameof(PersianWindows), DisableParallelization = true)]
public sealed class PersianWindows;

/// <summary>
/// The app on a PC whose Windows is set to Persian (Iran), where dates are written in the
/// Persian calendar unless the app says otherwise.
/// </summary>
[Collection(nameof(PersianWindows))]
public sealed class PersianWindowsTests : IDisposable
{
    private readonly CultureInfo _before = CultureInfo.DefaultThreadCurrentCulture ?? CultureInfo.CurrentCulture;

    public PersianWindowsTests()
    {
        var persian = new CultureInfo("fa-IR");
        CultureInfo.DefaultThreadCurrentCulture = persian;
        CultureInfo.CurrentCulture = persian;
    }

    [Fact]
    public async Task Overview_finds_the_months_Lookups_and_cost()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var overview = await tray.OverviewAsync();

        Assert.Equal("2026-12", overview.GetProperty("month").GetString());
        Assert.Equal(1, overview.GetProperty("lookups").GetInt32());
        Assert.Equal(2_721_500L, overview.GetProperty("costNanoUsd").GetInt64());
    }

    public void Dispose()
    {
        CultureInfo.DefaultThreadCurrentCulture = null;
        CultureInfo.CurrentCulture = _before;
    }
}
