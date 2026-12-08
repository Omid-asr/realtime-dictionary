using System.Collections.Concurrent;

namespace RealtimeDictionary.ReadingSide;

/// <summary>A Windows reading app, as the reading side knows it.</summary>
/// <param name="Name">The name the reader sees, such as "Foxit", which a Lookup keeps as its reading app.</param>
/// <param name="ProgramFile">The name of its program file, such as "FoxitPDFReader.exe".</param>
public sealed record ReadingApp(string Name, string ProgramFile);

/// <summary>
/// The Windows reading apps the dictionary works in, known by their program files, and which
/// running process is one. The hooks' thread asks only what is already known; finding out
/// about a process it hasn't seen is done on another thread.
/// </summary>
public sealed class ReadingApps(IDesktop desktop, TimeProvider clock)
{
    /// <summary>
    /// The tried reading apps, by the name of their program file (any case), with the name
    /// the reader sees, which a Lookup keeps as its reading app.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Tried = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Acrobat.exe"] = "Acrobat",
        ["AcroRd32.exe"] = "Acrobat",       // the older 32-bit Acrobat Reader
        ["FoxitPDFReader.exe"] = "Foxit",
        ["Kindle.exe"] = "Kindle",
        ["Thorium.exe"] = "Thorium",
        ["WINWORD.EXE"] = "Word",
    };

    /// <summary>
    /// How long what was found about a process is trusted before it is asked again: Windows
    /// gives a closed process's number to a new one.
    /// </summary>
    private static readonly TimeSpan Trusted = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<int, (ReadingApp? App, DateTimeOffset FoundAt)> _byProcess = new();

    /// <summary>
    /// The reading app a process is, as far as it is known now: null when it is no reading
    /// app, or isn't known yet (it is let alone until it is). Never waits.
    /// </summary>
    public ReadingApp? Of(int processId) => _byProcess.TryGetValue(processId, out var known) ? known.App : null;

    /// <summary>Whether a process should be looked at (again): it isn't known, or what is known is old.</summary>
    public bool NeedsLook(int processId) =>
        !_byProcess.TryGetValue(processId, out var known) || clock.GetUtcNow() - known.FoundAt > Trusted;

    /// <summary>Finds out which reading app a process is, if any. It may take a moment: never on the hooks' thread.</summary>
    public void Look(int processId)
    {
        var programFile = Path.GetFileName(desktop.ProgramFileOf(processId));
        var app = programFile is not null && Tried.TryGetValue(programFile, out var name) ? new ReadingApp(name, programFile) : null;
        _byProcess[processId] = (app, clock.GetUtcNow());
    }
}
