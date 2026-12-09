using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The outline of the box the reader drags round text in a reading app, holding Ctrl: a thin
/// line in a window on top of every other, see-through inside, that lets every click through
/// (<see cref="OverlayWindow"/>). It stands where the reading side says.
/// </summary>
/// <remarks>Every member is used on the window's own thread.</remarks>
internal sealed class BoxWindow : OverlayWindow
{
    /// <summary>The line's colour: a strong blue, seen on a white page and on a dark one.</summary>
    private static readonly Color Line = Color.FromArgb(0, 120, 215);

    /// <summary>How thick the line is, in the screen's pixels.</summary>
    private const int LineWidth = 2;

    /// <summary>Shows the outline round this place, in place of where it stood, over every other window, never taking the focus.</summary>
    public void Outline(ScreenRect place) =>
        // A box as thin as its line still shows as a line.
        ShowAt(new Rectangle(place.Left, place.Top, Math.Max(place.Width, LineWidth), Math.Max(place.Height, LineWidth)));

    public void HideBox() => HideOverlay();

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Nothing);
        using var pen = new Pen(Line, LineWidth) { Alignment = PenAlignment.Inset };
        e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }
}
