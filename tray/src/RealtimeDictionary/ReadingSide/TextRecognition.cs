using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Reads the text in a part of a window's picture with Windows' own text recognition, in
/// English, and gives its lines with their boxes on the screen. Small text is enlarged first,
/// as the capture test found it must be: ×3 below 15 pixels of text height, ×2 below 20.
/// </summary>
public sealed class TextRecognition
{
    /// <summary>How far above and below the pointer the window is read, in screen pixels.</summary>
    public const int BandHalfHeight = 320;

    /// <summary>
    /// How much taller a line's ink is than the boxes text recognition gives its words: about 1.25
    /// in the tried apps (the ink runs from the line's tallest letter to its lowest, across many
    /// words). Taken a little high, so that an estimate errs towards enlarging more.
    /// </summary>
    private const double InkPerTextHeight = 1.3;

    private readonly OcrEngine _engine;

    private TextRecognition(OcrEngine engine) => _engine = engine;

    /// <summary>
    /// Text recognition in English: British first, then American, then any English Windows
    /// has. Null when Windows has no English text recognition installed.
    /// </summary>
    public static TextRecognition? InEnglish()
    {
        foreach (var tag in new[] { "en-GB", "en-US" })
        {
            if (OcrEngine.IsLanguageSupported(new Language(tag)) && OcrEngine.TryCreateFromLanguage(new Language(tag)) is { } engine)
                return new TextRecognition(engine);
        }
        var anyEnglish = OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l => l.LanguageTag.StartsWith("en", StringComparison.OrdinalIgnoreCase));
        return anyEnglish is not null && OcrEngine.TryCreateFromLanguage(anyEnglish) is { } english ? new TextRecognition(english) : null;
    }

    /// <summary>How much text of a height (in screen pixels) is enlarged before it is read; ×3 when the height isn't known.</summary>
    private static int ScaleFor(double? textHeight) => textHeight switch
    {
        null or < 15 => 3,
        < 20 => 2,
        _ => 1,
    };

    /// <summary>
    /// The part of a window's picture that is read for a point, and how much it is enlarged: the
    /// band <see cref="BandHalfHeight"/> above and below the point, cut to the point's column of
    /// text (<see cref="Columns"/>), within the picture. With it, that column whole: the part read
    /// is narrower when the column is wider than Windows' text recognition takes.
    /// </summary>
    /// <param name="textHeight">
    /// The height text recognition read last in this window's text; null before any, when the
    /// height is judged from the ink of the lines around the point.
    /// </param>
    public static (ScreenRect Area, int Scale, ScreenRect Column) AreaAround(ScreenPicture picture, ScreenPoint point, double? textHeight)
    {
        var place = picture.Place;
        var band = new ScreenRect(
            place.Left, Math.Max(place.Top, point.Y - BandHalfHeight),
            place.Right, Math.Min(place.Bottom, point.Y + BandHalfHeight));
        var (column, inkHeight) = Columns.Around(picture, point, band);
        var scale = ScaleFor(textHeight ?? inkHeight / InkPerTextHeight);
        // Windows' text recognition takes no picture larger than this across (10,000 pixels, a
        // third of that for small print read ×3): a column wider still is read around the point.
        var widest = (int)OcrEngine.MaxImageDimension / scale;
        if (column.Width <= widest) return (column, scale, column);
        var left = Math.Clamp(point.X - widest / 2, column.Left, column.Right - widest);
        return (column with { Left = left, Right = left + widest }, scale, column);
    }

    /// <summary>
    /// How much the text in a box the reader dragged is enlarged before it is read: as the ink of
    /// its lines says, else as the text height last read in its window, else ×3; never past what
    /// Windows' text recognition takes.
    /// </summary>
    /// <param name="box">A part of the picture's place on the screen.</param>
    /// <param name="textHeight">The height text recognition read last in this window's text; null before any.</param>
    /// <returns>With the scale, the ink height of the box's lines, in screen pixels: as their ink says, else as the text height says, else as text read ×3 would be.</returns>
    public static (int Scale, double InkHeight) ScaleIn(ScreenPicture picture, ScreenRect box, double? textHeight)
    {
        var inkHeight = Columns.Around(picture, box.Middle, box).InkHeight;
        var scale = ScaleFor(inkHeight is { } ink ? ink / InkPerTextHeight : textHeight);
        while (scale > 1 && Math.Max(box.Width, box.Height) * scale > OcrEngine.MaxImageDimension) scale--;
        return (scale, inkHeight ?? (textHeight ?? 12) * InkPerTextHeight);
    }

    /// <summary>
    /// How much page is put round a box the reader dragged before it is read, in the enlarged
    /// picture's pixels: text recognition reads nothing in a box drawn tight round a word.
    /// </summary>
    private const int BoxMargin = 40;

    /// <summary>The lines read in a part of the picture, with their boxes on the screen.</summary>
    public Task<IReadOnlyList<ReadLine>> ReadAsync(ScreenPicture picture, ScreenRect area, int scale) => ReadAsync(picture, area, scale, margin: 0, groundReach: 0);

    /// <summary>
    /// The lines read in a box the reader dragged, with their boxes on the screen: the box's part
    /// of the picture alone, with some of the page's own colour round it, so the text at its edges
    /// is read as well as text in the open.
    /// </summary>
    /// <param name="evenGroundFor">
    /// The ink height of the box's lines, in screen pixels, to make the ground behind its text one
    /// colour first (<see cref="EvenGround"/>); null to read the picture as it is.
    /// </param>
    public Task<IReadOnlyList<ReadLine>> ReadBoxAsync(ScreenPicture picture, ScreenRect box, int scale, double? evenGroundFor = null) =>
        ReadAsync(picture, box, scale, BoxMargin, evenGroundFor is { } ink ? EvenGround.ReachFor(ink * scale) : 0);

    /// <summary>The lines read in a part of the picture, enlarged, with their boxes on the screen.</summary>
    /// <param name="margin">How much of the part's commonest edge colour is put round it, in the enlarged picture's pixels.</param>
    /// <param name="groundReach">The reach of <see cref="EvenGround"/> in the enlarged picture's pixels; 0 to leave the ground as it is.</param>
    private async Task<IReadOnlyList<ReadLine>> ReadAsync(ScreenPicture picture, ScreenRect area, int scale, int margin, int groundReach)
    {
        var part = Rectangle.Intersect(
            new Rectangle(area.Left - picture.Place.Left, area.Top - picture.Place.Top, area.Width, area.Height),
            new Rectangle(0, 0, picture.Pixels.Width, picture.Pixels.Height));
        if (part.Width <= 0 || part.Height <= 0) return [];

        using var enlarged = new Bitmap(part.Width * scale + 2 * margin, part.Height * scale + 2 * margin, PixelFormat.Format32bppArgb);
        using (var drawing = Graphics.FromImage(enlarged))
        {
            if (margin > 0) drawing.Clear(EdgeColour(picture.Pixels, part));
            drawing.InterpolationMode = scale == 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            drawing.PixelOffsetMode = PixelOffsetMode.Half;
            drawing.DrawImage(picture.Pixels, new Rectangle(margin, margin, part.Width * scale, part.Height * scale), part, GraphicsUnit.Pixel);
        }
        if (groundReach > 0) EvenGround.Apply(enlarged, groundReach);

        using var bitmap = SoftwareBitmapOf(enlarged);
        var result = await _engine.RecognizeAsync(bitmap);
        var left = picture.Place.Left + part.Left;
        var top = picture.Place.Top + part.Top;
        return [.. result.Lines.Select(line => new ReadLine([.. line.Words.Select(word => new ReadWord(word.Text, new TextBox(
            left + (word.BoundingRect.X - margin) / scale, top + (word.BoundingRect.Y - margin) / scale,
            left + (word.BoundingRect.X + word.BoundingRect.Width - margin) / scale, top + (word.BoundingRect.Y + word.BoundingRect.Height - margin) / scale)))]))];
    }

    /// <summary>The commonest colour along the edges of a part of a picture: the page's own, round the text in it.</summary>
    private static Color EdgeColour(Bitmap pixels, Rectangle part)
    {
        var counts = new Dictionary<int, int>();
        void Count(int x, int y)
        {
            var colour = pixels.GetPixel(x, y).ToArgb();
            counts[colour] = counts.GetValueOrDefault(colour) + 1;
        }
        for (var x = part.Left; x < part.Right; x++)
        {
            Count(x, part.Top);
            Count(x, part.Bottom - 1);
        }
        for (var y = part.Top; y < part.Bottom; y++)
        {
            Count(part.Left, y);
            Count(part.Right - 1, y);
        }
        return Color.FromArgb(counts.MaxBy(c => c.Value).Key);
    }

    private static SoftwareBitmap SoftwareBitmapOf(Bitmap picture)
    {
        var data = picture.LockBits(new Rectangle(0, 0, picture.Width, picture.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * data.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            return SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(), BitmapPixelFormat.Bgra8, picture.Width, picture.Height, BitmapAlphaMode.Ignore);
        }
        finally
        {
            picture.UnlockBits(data);
        }
    }
}
