using System.Text.Json;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The licence list (THIRD-PARTY-NOTICES.md) goes with the installed app. A library added to
/// the tray app must be added to it too, with its licence: this says when one is missing.
/// </summary>
public class ThirdPartyNoticesTests
{
    [Fact]
    public void Every_package_the_tray_app_is_built_with_is_in_the_licence_list_at_its_version()
    {
        // What the build resolved, the packages the app names and the ones they bring with them.
        var assets = Path.Combine(RepoFolder.Root, "tray", "src", "RealtimeDictionary", "obj", "project.assets.json");
        Assert.True(File.Exists(assets), "The tray app's packages are listed once they are restored: run dotnet test without --no-restore.");
        using var resolved = JsonDocument.Parse(File.ReadAllText(assets));
        var packages = resolved.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(library => library.Value.GetProperty("type").GetString() == "package")
            .Select(library => library.Name.Split('/'))
            .ToList();
        var notices = File.ReadAllLines(Path.Combine(RepoFolder.Root, "THIRD-PARTY-NOTICES.md"));

        Assert.NotEmpty(packages);
        Assert.All(packages, package =>
        {
            var (name, version) = (package[0], package[1]);
            var row = notices.FirstOrDefault(line => line.StartsWith('|') && line.Contains($"`{name}`", StringComparison.OrdinalIgnoreCase));
            Assert.True(row is not null, $"{name} is not in the licence list.");
            Assert.True(row.Contains($"| {version} |", StringComparison.Ordinal), $"{name} is in the licence list, but not at {version}.");
        });
    }

    [Fact]
    public void Every_licence_text_the_list_names_is_there()
    {
        var notices = File.ReadAllText(Path.Combine(RepoFolder.Root, "THIRD-PARTY-NOTICES.md"));
        var named = System.Text.RegularExpressions.Regex.Matches(notices, @"`([\w.-]+\.txt)`").Select(match => match.Groups[1].Value).Distinct().ToList();

        Assert.NotEmpty(named);
        Assert.All(named, file => Assert.True(
            File.Exists(Path.Combine(RepoFolder.Root, "tray", "licenses", file))
            || File.Exists(Path.Combine(RepoFolder.Root, "extension", "src", "fonts", file)),
            $"{file} is named in the licence list but is in neither tray/licenses nor the extension's fonts."));
    }
}
