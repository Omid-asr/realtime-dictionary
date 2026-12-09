using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Makes the ground behind dark text one colour, white, before it is read. A selection's colour
/// behind some of a line and the page's own round it made Windows' text recognition misread the
/// line where the colours meet, or drop its tall letters (Foxit, a box over a selected paragraph
/// whose first line was selected from its middle). The ground under each pixel is the picture
/// with its text taken away: the lightest within a reach, then the darkest within it (a
/// closing), which keeps where one colour of ground meets another. Each pixel then becomes its
/// lightness over its ground's, in grey.
/// </summary>
public static class EvenGround
{
    /// <summary>
    /// How far the ground is looked for round each pixel, for text of an ink height: a quarter of
    /// it. The reach across (twice it) is wider than any letter's stroke, and narrower than a line's
    /// band of selection colour, which is as high as the line.
    /// </summary>
    public static int ReachFor(double inkHeight) => Math.Max(2, (int)Math.Round(inkHeight / 4));

    /// <summary>Makes the ground behind the dark text in a picture white, in place.</summary>
    /// <param name="reach">How far the ground is looked for round each pixel (<see cref="ReachFor"/>), in the picture's pixels.</param>
    public static void Apply(Bitmap picture, int reach)
    {
        var (width, height) = (picture.Width, picture.Height);
        var data = picture.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            var light = new byte[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var at = y * data.Stride + x * 4;
                    light[y * width + x] = (byte)((bytes[at + 2] * 299 + bytes[at + 1] * 587 + bytes[at] * 114) / 1000);
                }

            // The closing: the lightest within the reach, then the darkest within it.
            var ground = Lightest(light, width, height, reach);
            Invert(ground);
            ground = Lightest(ground, width, height, reach);
            Invert(ground);

            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var i = y * width + x;
                    var grey = ground[i] == 0 ? (byte)255 : (byte)Math.Min(255, light[i] * 255 / ground[i]);
                    var at = y * data.Stride + x * 4;
                    bytes[at] = bytes[at + 1] = bytes[at + 2] = grey;
                }
            Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        }
        finally
        {
            picture.UnlockBits(data);
        }
    }

    private static void Invert(byte[] values)
    {
        for (var i = 0; i < values.Length; i++) values[i] = (byte)(255 - values[i]);
    }

    /// <summary>The lightest value within a reach of each pixel, in a square: across, then down.</summary>
    private static byte[] Lightest(byte[] values, int width, int height, int reach)
    {
        var across = new byte[values.Length];
        var line = new byte[Math.Max(width, height)];
        var lightest = new byte[line.Length];
        for (var y = 0; y < height; y++)
        {
            Array.Copy(values, y * width, line, 0, width);
            LightestAlong(line, width, reach, lightest);
            Array.Copy(lightest, 0, across, y * width, width);
        }
        var result = new byte[values.Length];
        for (var x = 0; x < width; x++)
        {
            for (var y = 0; y < height; y++) line[y] = across[y * width + x];
            LightestAlong(line, height, reach, lightest);
            for (var y = 0; y < height; y++) result[y * width + x] = lightest[y];
        }
        return result;
    }

    /// <summary>
    /// The lightest value within a reach of each place along a line, the line's ends taken as
    /// they are (van Herk and Gil-Werman: the lightest so far in blocks as long as the reach
    /// across, from each block's start and from its end, so each place costs the same whatever
    /// the reach).
    /// </summary>
    private static void LightestAlong(byte[] line, int length, int reach, byte[] lightest)
    {
        var span = 2 * reach + 1;
        // The line with a reach of darkest values before and after it, to a whole number of blocks.
        var padded = (length + 2 * reach + span - 1) / span * span;
        var values = new byte[padded];
        Array.Copy(line, 0, values, reach, length);
        var fromStart = new byte[padded];
        var fromEnd = new byte[padded];
        for (var block = 0; block < padded; block += span)
        {
            fromStart[block] = values[block];
            for (var i = block + 1; i < block + span; i++) fromStart[i] = Math.Max(fromStart[i - 1], values[i]);
            fromEnd[block + span - 1] = values[block + span - 1];
            for (var i = block + span - 2; i >= block; i--) fromEnd[i] = Math.Max(fromEnd[i + 1], values[i]);
        }
        // Place i of the line is place i + reach padded, so its reach runs from i to i + 2 * reach padded.
        for (var i = 0; i < length; i++) lightest[i] = Math.Max(fromEnd[i], fromStart[i + span - 1]);
    }
}
