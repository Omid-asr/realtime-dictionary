using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// Fixture pictures with text selected in them, made from a fixture as a PDF reader draws a
/// selection: its colour multiplied into what is under the selected lines, so the page there
/// takes the colour and the ink stays dark. Made once, under the system's temporary folder.
/// </summary>
public static class SelectedPictures
{
    /// <summary>A light blue, as the PDF readers colour a selection.</summary>
    public static readonly Color SelectionBlue = Color.FromArgb(153, 201, 255);

    /// <summary>A yellow, as a reader's own highlight in Acrobat or the Kindle app.</summary>
    public static readonly Color HighlightYellow = Color.FromArgb(255, 235, 110);

    /// <summary>The path of a fixture picture (<see cref="FakeDesktop.Picture"/>) with these parts of it, in its own pixels, in a colour.</summary>
    public static string Of(string picture, Color colour, params Rectangle[] parts)
    {
        var name = $"{picture}|{colour.ToArgb()}|{string.Join(';', parts.Select(p => $"{p.X},{p.Y},{p.Width},{p.Height}"))}";
        var folder = Path.Combine(Path.GetTempPath(), "realtime-dictionary-tests");
        var path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(picture)}-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..16]}.png");
        if (File.Exists(path)) return path;

        Directory.CreateDirectory(folder);
        using var pixels = new Bitmap(FakeDesktop.Picture(picture));
        foreach (var part in parts)
            for (var y = part.Top; y < part.Bottom; y++)
                for (var x = part.Left; x < part.Right; x++)
                {
                    var under = pixels.GetPixel(x, y);
                    pixels.SetPixel(x, y, Color.FromArgb(under.R * colour.R / 255, under.G * colour.G / 255, under.B * colour.B / 255));
                }
        // Written whole under another name first: tests running at once may make the same picture.
        var writing = $"{path}.{Guid.NewGuid():N}";
        pixels.Save(writing, ImageFormat.Png);
        try
        {
            File.Move(writing, path);
        }
        catch (IOException)
        {
            File.Delete(writing);
        }
        return path;
    }
}
