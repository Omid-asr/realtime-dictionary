namespace RealtimeDictionary.Tests.Support;

/// <summary>The folder of this repository, where the extension's files are.</summary>
public static class RepoFolder
{
    public static string Root
    {
        get
        {
            for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
                if (File.Exists(Path.Combine(folder.FullName, "extension", "src", "manifest.json"))) return folder.FullName;
            throw new InvalidOperationException("The extension folder was not found above the tests.");
        }
    }
}
