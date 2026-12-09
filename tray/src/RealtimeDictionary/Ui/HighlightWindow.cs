using System.Drawing;
using System.Windows.Forms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The highlight over a reading app: a window on top of the others, under the panel, that
/// draws a see-through colour over the Expression's words and nothing elsewhere, and lets every
/// click through (<see cref="OverlayWindow"/>). It stands where the reading side lights words
/// up (<see cref="ReadingHighlight"/>).
/// </summary>
/// <remarks>Every member is used on the window's own thread.</remarks>
internal sealed class HighlightWindow : OverlayWindow
{
    /// <summary>The colour drawn over the words, as a page's highlight: the text shows through it.</summary>
    private static readonly Color Colour = Color.FromArgb(255, 200, 0);

    /// <summary>How much of the colour is seen over the text: a little, so the text stays as dark.</summary>
    private const double ColourSeen = 0.38;

    /// <summary>The places lit, from the window's top left.</summary>
    private Rectangle[] _places = [];

    public HighlightWindow()
    {
        Opacity = ColourSeen;
    }

    /// <summary>
    /// Lights up these places, in place of what was lit, and shows the window just under the
    /// panel (another window that is always on top), never taking the focus.
    /// </summary>
    public void LightUp(IReadOnlyList<ScreenRect> places, nint under)
    {
        if (places.Count == 0)
        {
            HideHighlight();
            return;
        }
        var around = ScreenRect.Around(places);
        _places = [.. places.Select(p => new Rectangle(p.Left - around.Left, p.Top - around.Top, p.Width, p.Height))];
        // Under the panel, which may stand over the text too, and over every other window.
        ShowAt(new Rectangle(around.Left, around.Top, around.Width, around.Height), under);
    }

    public void HideHighlight()
    {
        _places = [];
        HideOverlay();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Nothing);
        using var brush = new SolidBrush(Colour);
        foreach (var place in _places) e.Graphics.FillRectangle(brush, place);
    }
}
