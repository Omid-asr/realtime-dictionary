namespace RealtimeDictionary.Tests;

/// <summary>
/// Which copy of the app a start is about: the reader's own, or a trial copy that keeps its data
/// in a folder of its own and stays out of the reader's way.
/// </summary>
public class AppCopyTests
{
    [Fact]
    public void A_start_with_no_trial_folder_is_the_readers_own_copy_with_its_data_in_the_readers_folder()
    {
        var copy = AppCopy.From(["--background"]);

        Assert.NotNull(copy);
        Assert.False(copy.IsTrial);
        Assert.Equal(TrayServer.AppName, copy.Name);
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RealtimeDictionary"), copy.DataFolder);
    }

    [Fact]
    public void A_trial_copy_keeps_its_data_in_its_own_folder_and_goes_by_a_name_of_its_own()
    {
        var folder = Path.Combine(Path.GetTempPath(), "a trial folder");

        var copy = AppCopy.From(["--background", AppCopy.TrialOption, folder]);

        Assert.NotNull(copy);
        Assert.True(copy.IsTrial);
        Assert.Equal(folder, copy.DataFolder);
        Assert.NotEqual(TrayServer.AppName, copy.Name);
        Assert.StartsWith(TrayServer.AppName, copy.Name);
    }

    [Fact]
    public void The_same_folder_written_another_way_is_the_same_trial_copy_and_another_folder_is_another()
    {
        var folder = Path.Combine(Path.GetTempPath(), "a trial folder");

        var copy = AppCopy.From([AppCopy.TrialOption, folder])!;
        var withEndingSeparator = AppCopy.From([AppCopy.TrialOption, folder.ToUpperInvariant() + Path.DirectorySeparatorChar])!;
        var another = AppCopy.From([AppCopy.TrialOption, folder + " 2"])!;

        Assert.Equal(copy.Name, withEndingSeparator.Name);
        Assert.NotEqual(copy.Name, another.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("--exit")]
    public void Asking_for_a_trial_copy_without_a_folder_is_no_copy_at_all_not_the_readers_own(string? next)
    {
        string[] args = next is null ? [AppCopy.TrialOption] : [AppCopy.TrialOption, next];

        Assert.Null(AppCopy.From(args));
    }

    [Fact]
    public void A_trial_copy_listens_on_ports_the_extension_does_not_look_at()
    {
        // The extension carries TrayServer.DefaultPorts (a test checks the two agree).
        Assert.NotEmpty(AppCopy.TrialPorts);
        Assert.Empty(AppCopy.TrialPorts.Intersect(TrayServer.DefaultPorts));
    }
}
