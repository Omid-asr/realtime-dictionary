using System.Reflection;

namespace RealtimeDictionary;

/// <summary>A file built into the app, such as the main window's page or the app's icon.</summary>
internal static class BuiltInFile
{
    /// <param name="name">The file's name inside the app, such as <c>RealtimeDictionary.app.ico</c>.</param>
    public static Stream Open(string name) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"The file {name} is not built into the app.");

    public static byte[] Bytes(string name)
    {
        using var file = Open(name);
        using var bytes = new MemoryStream();
        file.CopyTo(bytes);
        return bytes.ToArray();
    }
}
