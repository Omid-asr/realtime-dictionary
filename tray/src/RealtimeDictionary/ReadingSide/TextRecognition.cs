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

    /// <summary>The lines read in a part of the picture, with their boxes on the screen.</summary>
    public async Task<IReadOnlyList<ReadLine>> ReadAsync(ScreenPicture picture, ScreenRect area, int scale)
    {
        var part = Rectangle.Intersect(
            new Rectangle(area.Left - picture.Place.Left, area.Top - picture.Place.Top, area.Width, area.Height),
            new Rectangle(0, 0, picture.Pixels.Width, picture.Pixels.Height));
        if (part.Width <= 0 || part.Height <= 0) return [];

        using var enlarged = new Bitmap(part.Width * scale, part.Height * scale, PixelFormat.Format32bppArgb);
        using (var drawing = Graphics.FromImage(enlarged))
        {
            drawing.InterpolationMode = scale == 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            drawing.PixelOffsetMode = PixelOffsetMode.Half;
            drawing.DrawImage(picture.Pixels, new Rectangle(0, 0, enlarged.Width, enlarged.Height), part, GraphicsUnit.Pixel);
        }

        using var bitmap = SoftwareBitmapOf(enlarged);
        var result = await _engine.RecognizeAsync(bitmap);
        var left = picture.Place.Left + part.Left;
        var top = picture.Place.Top + part.Top;
        return [.. result.Lines.Select(line => new ReadLine([.. line.Words.Select(word => new ReadWord(word.Text, new TextBox(
            left + word.BoundingRect.X / scale, top + word.BoundingRect.Y / scale,
            left + (word.BoundingRect.X + word.BoundingRect.Width) / scale, top + (word.BoundingRect.Y + word.BoundingRect.Height) / scale)))]))];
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
