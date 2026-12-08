using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Whether a word read off a window's picture sits on a colour unlike the page's own around it,
/// as a selected word does: the reading apps draw a selection by colouring the page under its
/// lines (the reader's own highlights too, which <see cref="SelectionSigns"/> tells apart).
/// </summary>
/// <remarks>
/// <para>
/// The word's ground is the commonest colour in its box, a little wider than its ink: there is
/// more ground than ink in a word. The page's ground is the commonest colour in the gutters just
/// left and right of the clicked column of text, beside the word's lines, which a selection
/// doesn't reach; where the column has no gutter in the picture, the commonest colour of the
/// column around the word, of which a selection covers less.
/// </para>
/// <para>Colours are compared by each of red, green and blue, so a yellow highlight on a white page and a sepia page under its text both count.</para>
/// </remarks>
public static class SelectionColours
{
    /// <summary>How far two colours may differ, in any of red, green and blue, and still be one: a scan's grain, a faint tint.</summary>
    private const int SameColour = 24;

    /// <summary>How wide a gutter's strip is judged, in the screen's pixels.</summary>
    private const int GutterStrip = 4;

    /// <summary>How many of its own heights above and below the word the gutters are judged.</summary>
    private const int GutterLines = 3;

    /// <summary>How many of its own heights above and below the word the column is judged, where it has no gutter.</summary>
    private const int ColumnLines = 12;

    /// <summary>Whether a word sits on a colour unlike the page's own around it.</summary>
    /// <param name="word">The word's box on the screen, as text recognition gave it.</param>
    /// <param name="column">The column of text it was read in, on the screen.</param>
    public static bool IsUnder(ScreenPicture picture, TextBox word, TextBox column)
    {
        var height = Math.Max(1, (int)Math.Round(word.Bottom - word.Top));
        var top = (int)Math.Floor(word.Top);
        var bottom = (int)Math.Ceiling(word.Bottom);
        var ground = Commonest(picture, [new ScreenRect((int)Math.Floor(word.Left) - height / 2, top, (int)Math.Ceiling(word.Right) + height / 2, bottom)]);
        int left = (int)Math.Floor(column.Left), right = (int)Math.Ceiling(column.Right);
        var page = Commonest(picture,
            [
                new ScreenRect(left - GutterStrip, top - GutterLines * height, left, bottom + GutterLines * height),
                new ScreenRect(right, top - GutterLines * height, right + GutterStrip, bottom + GutterLines * height),
            ])
            ?? Commonest(picture, [new ScreenRect(left, top - ColumnLines * height, right, bottom + ColumnLines * height)]);
        return ground is { } wordGround && page is { } pageGround
            && Math.Max(Math.Abs(wordGround.R - pageGround.R), Math.Max(Math.Abs(wordGround.G - pageGround.G), Math.Abs(wordGround.B - pageGround.B))) > SameColour;
    }

    /// <summary>
    /// The commonest colour in these parts of a picture, as the mean of its pixels whose colours
    /// are near it (16 steps of each of red, green and blue); null when none of them is in the picture.
    /// </summary>
    private static Color? Commonest(ScreenPicture picture, IEnumerable<ScreenRect> parts)
    {
        var counts = new int[16 * 16 * 16];
        var sums = new long[counts.Length, 3];
        var whole = new Rectangle(0, 0, picture.Pixels.Width, picture.Pixels.Height);
        foreach (var part in parts)
        {
            var inPicture = Rectangle.Intersect(whole, new Rectangle(part.Left - picture.Place.Left, part.Top - picture.Place.Top, part.Width, part.Height));
            if (inPicture.Width <= 0 || inPicture.Height <= 0) continue;
            var data = picture.Pixels.LockBits(inPicture, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new byte[inPicture.Width * 4];
                for (var y = 0; y < inPicture.Height; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                    for (var x = 0; x < row.Length; x += 4)
                    {
                        int blue = row[x], green = row[x + 1], red = row[x + 2];
                        var bin = (red >> 4) << 8 | (green >> 4) << 4 | blue >> 4;
                        counts[bin]++;
                        sums[bin, 0] += red;
                        sums[bin, 1] += green;
                        sums[bin, 2] += blue;
                    }
                }
            }
            finally
            {
                picture.Pixels.UnlockBits(data);
            }
        }
        var most = Array.IndexOf(counts, counts.Max());
        if (counts[most] == 0) return null;
        var n = counts[most];
        return Color.FromArgb((int)(sums[most, 0] / n), (int)(sums[most, 1] / n), (int)(sums[most, 2] / n));
    }
}
