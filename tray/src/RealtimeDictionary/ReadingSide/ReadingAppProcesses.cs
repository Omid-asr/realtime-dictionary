using System.Collections.Concurrent;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Which running process is a Windows reading app that is on. The hooks' thread asks only what
/// is already known; finding out about a process it hasn't seen is done on another thread. What
/// is kept of a process is its program file, which never changes: whether that is a reading app
/// that is on is asked of the list each time, so a switch turned in the main window or in the
/// panel counts at once. A program run as administrator is let alone: Windows lets the app
/// neither read its windows nor act in them.
/// </summary>
public sealed class ReadingAppProcesses(IDesktop desktop, ReadingAppList list, TimeProvider clock)
{
    /// <summary>
    /// How long what was found about a process is trusted before it is asked again: Windows
    /// gives a closed process's number to a new one.
    /// </summary>
    private static readonly TimeSpan Trusted = TimeSpan.FromMinutes(1);

    /// <summary>What is known of each process: its program file, or null when it is one the app can't act in (or Windows doesn't name).</summary>
    private readonly ConcurrentDictionary<int, (string? ProgramFile, DateTimeOffset FoundAt)> _byProcess = new();

    /// <summary>
    /// The reading app a process is, as far as it is known now: null when it is no reading app
    /// that is on, or isn't known yet (it is let alone until it is). Never waits.
    /// </summary>
    public ReadingApp? Of(int processId) =>
        _byProcess.TryGetValue(processId, out var known) && known.ProgramFile is { } programFile ? list.ReadingAppOf(programFile) : null;

    /// <summary>Whether a process should be looked at (again): it isn't known, or what is known is old.</summary>
    public bool NeedsLook(int processId) =>
        !_byProcess.TryGetValue(processId, out var known) || clock.GetUtcNow() - known.FoundAt > Trusted;

    /// <summary>Finds out which program a process runs, and whether the app may act in it. It may take a moment: never on the hooks' thread.</summary>
    public void Look(int processId)
    {
        var programFile = desktop.RunsAsAdministrator(processId) ? null : Path.GetFileName(desktop.ProgramFileOf(processId));
        _byProcess[processId] = (programFile, clock.GetUtcNow());
    }
}
