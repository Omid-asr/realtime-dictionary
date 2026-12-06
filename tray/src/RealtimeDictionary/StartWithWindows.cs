using System.Security;
using Microsoft.Win32;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// Whether Windows starts the app when this user signs in: an entry in the user's own list
/// of programs to start, so no administrator is needed. On by default. The choice is kept in
/// the Notebook; the entry is written again at every start, so it always names this copy.
/// </summary>
/// <param name="runKey">The registry key, under the current user, that holds the list.</param>
/// <param name="command">What Windows runs; null when this copy can't start on its own, and then the list is never touched.</param>
public sealed class StartWithWindows(Notebook notebook, string runKey, string? command)
{
    private const string SettingName = "start-with-windows";

    public bool On => notebook.Setting(SettingName) != "false";

    /// <summary>Whether this copy of the app can start with Windows at all.</summary>
    public bool Available => command is not null;

    /// <summary>
    /// Makes Windows' list match the choice. Called at each start; a list that a policy or
    /// another program has locked leaves it as it is, and the app starts all the same.
    /// </summary>
    public void Apply() => TryWriteList(On);

    /// <summary>Changes the choice. False when Windows' list can't be changed: then the choice stays as it was.</summary>
    public bool Set(bool on)
    {
        if (!TryWriteList(on)) return false;
        notebook.SaveSetting(SettingName, on ? "true" : "false");
        return true;
    }

    private bool TryWriteList(bool on)
    {
        if (command is null) return true;
        try
        {
            if (on)
            {
                using var key = Registry.CurrentUser.CreateSubKey(runKey);
                key.SetValue(TrayServer.AppName, command);
            }
            else
            {
                using var key = Registry.CurrentUser.OpenSubKey(runKey, writable: true);
                key?.DeleteValue(TrayServer.AppName, throwOnMissingValue: false);
            }
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }
    }
}
