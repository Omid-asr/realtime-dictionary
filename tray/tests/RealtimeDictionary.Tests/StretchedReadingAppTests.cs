using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// A reading app that Windows stretches to the display scaling: one that knows no scaling, or
/// only the one it started with, on a screen of another. It draws itself at its own size, and
/// Windows shows that drawing enlarged; a picture of its window comes back at its own size,
/// smaller than its place on the screen. The test plays such a window on a fake desktop.
/// </summary>
public class StretchedReadingAppTests
{
    /// <summary>
    /// The box lit over "astrakhan" on page 6 in Foxit shown at its own size, in the picture's
    /// pixels: as the reading side lit it there before any window was stretched.
    /// </summary>
    private static readonly ScreenRect AstrakhanLit = new(417, 710, 561, 751);

    /// <summary>Foxit drew page 6 at its own size, as in the picture, and Windows shows it 1.5 times as large, from here on the screen.</summary>
    private static readonly ScreenRect StretchedPlace = new(100, 50, 100 + Place.Width * 3 / 2, 50 + Place.Height * 3 / 2);

    /// <summary>A point of page 6 in Foxit, from the picture's pixels to the screen's, where Windows shows it stretched.</summary>
    private static ScreenPoint Seen(int x, int y) => new(StretchedPlace.Left + x * 3 / 2, StretchedPlace.Top + y * 3 / 2);

    [ReadsTextFact]
    public async Task A_Ctrl_click_in_a_window_Windows_stretches_to_150_percent_looks_up_the_clicked_word_and_lights_its_Expression_over_it()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        // A screen of 3840 by 2160 at 150%, its taskbar 60 pixels high.
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 3840, 2100), 1.5)];
        desktop.AddWindow("FoxitPDFReader.exe", StretchedPlace, FakeDesktop.Picture("foxit-page-6.png"));
        var astrakhan = Seen(AstrakhanX, AstrakhanY);
        await PointerOverAsync(tray, astrakhan.X, astrakhan.Y);
        tray.Claude.PlayBack(AstrakhanAnswer);

        desktop.CtrlClick(astrakhan.X, astrakhan.Y);
        var reply = await desktop.ReplyAsync(id: 1);
        desktop.FromPanel(new { type = "light-up", id = 1, spans = LineEvent(reply, "HIGHLIGHT").GetProperty("spans") });

        Assert.EndsWith(
            "<sentence>Heavy bands of [[astrakhan]] were slashed across the sleeves and fronts of his double-breasted coat, while " +
            "the deep blue cloak which was thrown over his shoulders was lined with flame-coloured silk and secured at the neck " +
            "with a brooch which consisted of a single flaming beryl.</sentence>",
            ReadersTurn(tray, 0));
        var lit = Assert.Single(desktop.Highlight!);
        Assert.True(lit.Contains(astrakhan), $"{lit} is not over the click at {astrakhan}.");
        // The word's own box, stretched as Windows shows it, to a few pixels.
        var (topLeft, bottomRight) = (Seen(AstrakhanLit.Left, AstrakhanLit.Top), Seen(AstrakhanLit.Right, AstrakhanLit.Bottom));
        Assert.InRange(lit.Left - topLeft.X, -8, 8);
        Assert.InRange(lit.Top - topLeft.Y, -8, 8);
        Assert.InRange(lit.Right - bottomRight.X, -8, 8);
        Assert.InRange(lit.Bottom - bottomRight.Y, -8, 8);
    }
}
