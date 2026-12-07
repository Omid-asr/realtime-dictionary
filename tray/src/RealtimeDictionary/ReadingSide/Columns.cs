using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>The part of a picture holding a point's column of text, and how tall the ink of the lines near the point is (null when there are none).</summary>
public readonly record struct TextColumn(ScreenRect Area, int? InkHeight);

/// <summary>
/// Finds the column of text a point is in, from a picture's pixels alone, before anything is
/// read: the page around the point, cut left and right at the first gutter on each side. A
/// gutter is a run of pixel columns of one shade from the top to the bottom of the page around
/// the point (a page's margin, the gap between two columns or two pages, the grey around a PDF
/// page), wider than any gap between two words. Reading only that column makes small print,
/// read enlarged three times, about as quick as large print (the capture test read the whole
/// window's width, about a second for Acrobat's small print). With it, how tall the ink of the
/// lines near the point is, which tells a window's text size before any of it has been read.
/// </summary>
/// <remarks>
/// Only the pixels' brightness counts, so a dark page with light text has its gutters too. Where
/// no gutter is found (a scanned page's grain and specks, a picture beside the text), the column
/// is the whole width: slower, never wrong.
/// </remarks>
public static class Columns
{
    /// <summary>How far left and right of the point the page's own shade and its lines are judged, in pixels.</summary>
    private const int NearHalfWidth = 150;

    /// <summary>How far two shades of a gutter may differ and still be one shade: a scan's grain, a faint rule.</summary>
    private const int SameShade = 24;

    /// <summary>How far a row's ground may differ from the page's and still be the page: a light banner or bar is not.</summary>
    private const int PageGround = 8;

    /// <summary>How many lines' heights above and below the point the gutters are judged on: a book's title above two pages runs across both.</summary>
    private const int LinesEachWay = 8;

    /// <summary>
    /// How many rows in a row that aren't the page's (a picture, a thick rule) the page may go on
    /// past, at least: the height of the lines' ink when that is more, as the middle rows of small
    /// print set close are more ink than page.
    /// </summary>
    private const int MostOtherRows = 4;

    /// <summary>The height of a line when there are no lines near the point to measure, in pixels.</summary>
    private const int NoLinesHeight = 16;

    /// <summary>
    /// How many rows of ink in a row a line's ink is at least: fewer are a frame's line, a tab
    /// strip's edges or an underline, which would make small print of lines a few pixels high.
    /// </summary>
    private const int LeastInkRows = 5;

    /// <summary>What is kept past a column's text on each side, in pixels, so no letter's edge is cut.</summary>
    private const int Margin = 6;

    /// <summary>How far above and below the point the page's own shade is judged, in pixels: a few lines.</summary>
    private const int ShadeHalfHeight = 40;

    /// <summary>How far above and below the point the height of its lines is judged, in pixels: about ten lines.</summary>
    private const int LinesHalfHeight = 160;

    /// <summary>How many lines' heights a stretch of one other shade in a row runs to be the edge of something else, not ink (a dash, a bold stroke).</summary>
    private const int EdgeLines = 2;

    /// <summary>How many lines' heights of blank rows end the text around the point: more than a gap between paragraphs.</summary>
    private const int BlankLines = 3;

    /// <summary>
    /// The part of a band of the picture that holds the point's column of text: cut left and right
    /// at the gutters around the point, and above and below where the text around the point ends at
    /// a wide blank stretch; the whole band when there are no gutters. With it, how tall the ink of
    /// the lines near the point is.
    /// </summary>
    /// <param name="band">A part of the picture's place on the screen, holding the point.</param>
    public static TextColumn Around(ScreenPicture picture, ScreenPoint point, ScreenRect band)
    {
        var inPicture = Rectangle.Intersect(
            new Rectangle(band.Left - picture.Place.Left, band.Top - picture.Place.Top, band.Width, band.Height),
            new Rectangle(0, 0, picture.Pixels.Width, picture.Pixels.Height));
        if (inPicture.Width <= 0 || inPicture.Height <= 0) return new TextColumn(band, null);
        var shades = Shades(picture.Pixels, inPicture);
        int width = inPicture.Width, height = inPicture.Height;
        int x = point.X - picture.Place.Left - inPicture.Left, y = point.Y - picture.Place.Top - inPicture.Top;
        if (x < 0 || x >= width || y < 0 || y >= height) return new TextColumn(band, null);

        int nearLeft = Math.Max(0, x - NearHalfWidth), nearRight = Math.Min(width, x + NearHalfWidth);
        var page = PageShade(shades, width, nearLeft, nearRight, Math.Max(0, y - ShadeHalfHeight), Math.Min(height, y + ShadeHalfHeight));
        var inkHeight = LineHeight(shades, width, Math.Max(0, y - LinesHalfHeight), Math.Min(height - 1, y + LinesHalfHeight), nearLeft, nearRight, page);
        var lineHeight = inkHeight ?? NoLinesHeight;
        var surround = Surround(shades, width, nearLeft, nearRight, Math.Max(0, y - lineHeight), Math.Min(height - 1, y + lineHeight), page);
        var near = new Near(nearLeft, nearRight, surround, page, EdgeLines * lineHeight, BlankLines * lineHeight, Math.Max(MostOtherRows, inkHeight ?? 0));
        var (top, textTop, bottom, textBottom) = PageRows(shades, width, Math.Max(0, y - LinesEachWay * lineHeight), Math.Min(height - 1, y + LinesEachWay * lineHeight), y, near);
        // Too few rows to tell a gutter from a gap between words.
        if (bottom - top < 3 * lineHeight) return new TextColumn(band, inkHeight);
        var gutter = Math.Max(16, lineHeight * 3 / 2);

        var even = new bool[width];
        for (var column = 0; column < width; column++)
        {
            int lightest = 0, darkest = 255;
            for (var row = top; row <= bottom; row++)
            {
                var shade = shades[row * width + column];
                if (shade > lightest) lightest = shade;
                if (shade < darkest) darkest = shade;
            }
            even[column] = lightest - darkest <= SameShade;
        }

        // A point in a gutter is no column's: the word nearest it may be on either side.
        if (RunAround(even, x) >= gutter) return new TextColumn(band, inkHeight);
        var left = 0;
        for (int column = x, run = 0; column >= 0; column--)
        {
            run = even[column] ? run + 1 : 0;
            if (run < gutter) continue;
            left = column + run;
            break;
        }
        var right = width;
        for (int column = x, run = 0; column < width; column++)
        {
            run = even[column] ? run + 1 : 0;
            if (run < gutter) continue;
            right = column - run + 1;
            break;
        }
        int screenLeft = picture.Place.Left + inPicture.Left, screenTop = picture.Place.Top + inPicture.Top;
        // Past the rows the gutters were found on, text may be wider (another paragraph, a running
        // title): it is left out past a wide blank stretch, and clipped where there is none. Not
        // at an edge: the band of a reader's own highlight over a line of the sentence is one too.
        return new TextColumn(
            new ScreenRect(
                Math.Max(band.Left, screenLeft + left - Margin), textTop is { } first ? screenTop + first : band.Top,
                Math.Min(band.Right, screenLeft + right + Margin), textBottom is { } last ? screenTop + last + 1 : band.Bottom),
            inkHeight);
    }

    /// <summary>The brightness of each pixel of a part of a picture, row after row, 0 to 255.</summary>
    private static byte[] Shades(Bitmap pixels, Rectangle part)
    {
        var data = pixels.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[part.Width * 4];
            var shades = new byte[part.Width * part.Height];
            for (var y = 0; y < part.Height; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                for (var x = 0; x < part.Width; x++)
                    shades[y * part.Width + x] = (byte)((row[x * 4] * 114 + row[x * 4 + 1] * 587 + row[x * 4 + 2] * 299) / 1000);
            }
            return shades;
        }
        finally
        {
            pixels.UnlockBits(data);
        }
    }

    /// <summary>The page's own shade near the point: the commonest one, as text covers less of a page than its ground.</summary>
    private static int PageShade(byte[] shades, int width, int left, int right, int top, int bottom)
    {
        var counts = new int[256];
        for (var row = top; row < bottom; row++)
            for (var column = left; column < right; column++)
                counts[shades[row * width + column]]++;
        return Array.IndexOf(counts, counts.Max());
    }

    /// <summary>
    /// The pixel columns left and right of the point that rows are judged on: the page's, not
    /// the ones of another shade from top to bottom around the point (the grey around a PDF
    /// page, a side panel). <paramref name="LongRun"/> is how long a stretch of one other shade
    /// in a row is the edge of something else rather than ink; <paramref name="LongBlank"/>, how
    /// many blank rows end the text around the point; <paramref name="MostOther"/>, how many rows
    /// in a row that aren't the page's it may go on past.
    /// </summary>
    private sealed record Near(int Left, int Right, bool[] Surround, int Page, int LongRun, int LongBlank, int MostOther);

    /// <summary>Which pixel columns from left to right are of one shade, not the page's, from top to bottom.</summary>
    private static bool[] Surround(byte[] shades, int width, int left, int right, int top, int bottom, int page)
    {
        var surround = new bool[right - left];
        for (var column = left; column < right; column++)
        {
            int lightest = 0, darkest = 255;
            for (var row = top; row <= bottom; row++)
            {
                var shade = shades[row * width + column];
                if (shade > lightest) lightest = shade;
                if (shade < darkest) darkest = shade;
            }
            surround[column - left] = lightest - darkest <= 2 && Math.Abs(lightest - page) > PageGround;
        }
        return surround;
    }

    private enum RowKind { Blank, Page, Other, Edge }

    /// <summary>
    /// What a row near the point is: blank page, the page's (mostly its very shade, as a line of
    /// text is and a toolbar or a banner isn't), the edge of something else (a long stretch of one
    /// other shade: a frame's line, a tab strip, a bar), or other (a picture, a thick rule).
    /// </summary>
    private static RowKind KindOf(byte[] shades, int width, int row, Near near)
    {
        int same = 0, counted = 0, run = 0, runShade = 0;
        var inked = false;
        for (var column = near.Left; column < near.Right; column++)
        {
            if (near.Surround[column - near.Left])
            {
                run = 0;
                continue;
            }
            var shade = shades[row * width + column];
            counted++;
            if (Math.Abs(shade - near.Page) <= PageGround)
            {
                same++;
                run = 0;
                continue;
            }
            inked |= Math.Abs(shade - near.Page) > 2 * SameShade;
            if (run > 0 && Math.Abs(shade - runShade) <= 2) run++;
            else (run, runShade) = (1, shade);
            if (run >= near.LongRun) return RowKind.Edge;
        }
        if (counted == 0 || same * 2 < counted) return RowKind.Other;
        return inked ? RowKind.Page : RowKind.Blank;
    }

    /// <summary>
    /// The rows of the page around the point, within limits: up and down to an edge, a few rows
    /// that aren't the page's, a blank stretch wider than a gap between paragraphs (what is past
    /// it, a page's number or its running title, may cross the gutters), or the limit; and the
    /// first and last rows of the text around the point where a blank stretch ends it.
    /// </summary>
    private static (int Top, int? TextTop, int Bottom, int? TextBottom) PageRows(byte[] shades, int width, int highest, int lowest, int y, Near near)
    {
        var (top, textTop) = Furthest(-1, highest);
        var (bottom, textBottom) = Furthest(+1, lowest);
        return (top, textTop, bottom, textBottom);

        (int Row, int? TextEnd) Furthest(int step, int limit)
        {
            var furthest = y;
            for (int row = y + step, other = 0, blank = 0; row * step <= limit * step && other <= near.MostOther; row += step)
            {
                var kind = KindOf(shades, width, row, near);
                if (kind == RowKind.Edge) return (furthest, null);
                if (kind == RowKind.Other) other++;
                else (furthest, other, blank) = (row, 0, kind == RowKind.Blank ? blank + 1 : 0);
                if (blank > near.LongBlank) return (furthest, furthest);
            }
            return (furthest, null);
        }
    }

    /// <summary>
    /// The usual height of the lines of text near the point, from their ink, in pixels; null when
    /// there are none. A gap between words is about half of it, a gutter is wider.
    /// </summary>
    private static int? LineHeight(byte[] shades, int width, int top, int bottom, int left, int right, int page)
    {
        var heights = new List<int>();
        var run = 0;
        for (var row = top; row <= bottom; row++)
        {
            var inked = false;
            for (var column = left; column < right && !inked; column++)
                inked = Math.Abs(shades[row * width + column] - page) > 2 * SameShade;
            if (inked) run++;
            else if (run > 0)
            {
                if (run >= LeastInkRows) heights.Add(run);
                run = 0;
            }
        }
        if (heights.Count == 0) return null;
        heights.Sort();
        return heights[heights.Count / 2];
    }

    /// <summary>How many even columns run through a column, both ways.</summary>
    private static int RunAround(bool[] even, int x)
    {
        if (!even[x]) return 0;
        int from = x, to = x;
        while (from > 0 && even[from - 1]) from--;
        while (to < even.Length - 1 && even[to + 1]) to++;
        return to - from + 1;
    }
}
