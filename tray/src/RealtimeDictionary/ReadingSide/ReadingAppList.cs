using System.Collections.Frozen;
using System.Text.Json;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary.ReadingSide;

/// <summary>A Windows reading app, as the reading side knows it.</summary>
/// <param name="Name">The name the reader sees, such as "Foxit", which a Lookup keeps as its reading app.</param>
/// <param name="ProgramFile">The name of its program file, such as "FoxitPDFReader.exe".</param>
public sealed record ReadingApp(string Name, string ProgramFile)
{
    /// <summary>Whether it is the Kindle app, which names its book only through UI Automation, and adds a citation line to a copy.</summary>
    public bool IsKindle => ProgramFile.Equals("Kindle.exe", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Which part of the list a reading app is in.</summary>
public enum ReadingAppGroup
{
    /// <summary>Tried and approved by hand.</summary>
    Tried,
    /// <summary>On the ready list, never tried: it may work well, partly, or not at all.</summary>
    NotTried,
    /// <summary>Added by the reader.</summary>
    Added,
}

/// <summary>A reading app on the list: its programs, by the name the reader sees, and whether it is on.</summary>
/// <param name="Programs">Its program files: Acrobat has two, the 64-bit one and the older 32-bit Reader.</param>
public sealed record ListedReadingApp(string Name, IReadOnlyList<string> Programs, ReadingAppGroup Group, bool On);

/// <summary>
/// The list of the Windows reading apps: the tried ones, the untried ones of the ready list,
/// and the programs the reader added, each on unless the reader turned it off. A reading app
/// is known by its program file, compared without case. The switches and the added programs
/// are settings of this PC, kept in the Notebook: programs differ from one device to another.
/// </summary>
/// <remarks>Read from the Notebook once and then kept here, as the switches of a Lookup are.</remarks>
public sealed class ReadingAppList
{
    private const string Setting = "reading-apps";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Program files are compared without case: Windows' own file names are.</summary>
    private static readonly StringComparer ProgramFiles = StringComparer.OrdinalIgnoreCase;

    private readonly Notebook _notebook;
    private readonly Lock _oneAtATime = new();
    private volatile Kept _kept;

    public ReadingAppList(Notebook notebook)
    {
        _notebook = notebook;
        _kept = Read(notebook.Setting(Setting));
    }

    /// <summary>Raised after a reading app was turned on or off, added or removed, on the thread that did it.</summary>
    public event Action? Changed;

    /// <summary>The reading apps tried and approved by hand, by the name the reader sees, which a Lookup keeps as its reading app.</summary>
    private static readonly (string Name, string[] Programs)[] TriedApps =
    [
        ("Acrobat", ["Acrobat.exe", "AcroRd32.exe"]),
        ("Foxit", ["FoxitPDFReader.exe"]),
        ("Kindle", ["Kindle.exe"]),
        ("Thorium", ["Thorium.exe"]),
        ("Word", ["WINWORD.EXE"]),
    ];

    /// <summary>
    /// Well-known PDF and ebook readers, never tried: the dictionary works in them as it can.
    /// Their program files are as their makers ship them (ticket 06).
    /// </summary>
    private static readonly (string Name, string[] Programs)[] NotTriedApps =
    [
        ("SumatraPDF", ["SumatraPDF.exe"]),
        ("PDF-XChange Editor", ["PDFXEdit.exe"]),
        ("PDF-XChange Viewer", ["PDFXCview.exe"]),
        ("Nitro PDF Pro", ["NitroPDF.exe"]),
        ("Okular", ["okular.exe"]),
        ("Drawboard PDF", ["Drawboard.Win10.exe"]),
        ("Xodo", ["Xodo.exe"]),
        ("PDFelement", ["PDFelement.exe"]),
        ("calibre E-book viewer", ["ebook-viewer.exe"]),
        ("Adobe Digital Editions", ["DigitalEditions.exe"]),
        ("Kobo Desktop", ["Kobo.exe"]),
        ("Readest", ["readest.exe"]),
    ];

    /// <summary>
    /// Programs that are never reading apps of the list: the app itself; Chrome and Edge, whose
    /// pages the extension serves; and the frame Windows puts around every Store app (Settings,
    /// Calculator, Photos…), which would make each of them a reading app.
    /// </summary>
    private static readonly FrozenSet<string> NeverListed =
        new[] { $"{TrayServer.AppName}.exe", "chrome.exe", "msedge.exe", "ApplicationFrameHost.exe" }.ToFrozenSet(ProgramFiles);

    /// <summary>The longest program file name and display name kept for a program the reader adds: more than any needs.</summary>
    private const int LongestName = 260;

    /// <summary>The list as it is now: the tried reading apps, then the untried ones, then the programs the reader added.</summary>
    public IReadOnlyList<ListedReadingApp> Now => _kept.Apps;

    /// <summary>
    /// The reading app a program file is, while it is on: null when it is off, or on no list.
    /// Answered at once: the hooks' thread asks it.
    /// </summary>
    public ReadingApp? ReadingAppOf(string programFile) => _kept.OnByProgram.GetValueOrDefault(programFile);

    /// <summary>Whether the reader may add a program: it isn't on the list, and it is none of those never listed.</summary>
    public bool MayAdd(string programFile) => MayAdd(_kept, programFile);

    private static bool MayAdd(Kept kept, string programFile) =>
        !NeverListed.Contains(programFile) && !kept.Apps.Any(app => Has(app, programFile));

    /// <summary>Whether a program file is one of a reading app's.</summary>
    private static bool Has(ListedReadingApp app, string programFile) => app.Programs.Contains(programFile, ProgramFiles);

    /// <summary>
    /// Turns a reading app on or off, by any of its program files (Acrobat's two go together).
    /// False when no reading app on the list has it; true when it is as asked now, also when it was already.
    /// </summary>
    public bool Switch(string? programFile, bool on)
    {
        if (programFile is null) return false;
        return Change(kept =>
        {
            if (kept.Apps.FirstOrDefault(app => Has(app, programFile)) is not { } app) return null;
            return new Kept(on ? kept.Off.Except(app.Programs, ProgramFiles) : kept.Off.Union(app.Programs, ProgramFiles), kept.Added);
        });
    }

    /// <summary>
    /// Adds a program the reader reads in, last on the list, on, by the name it gives itself.
    /// False when it may not be added (<see cref="MayAdd"/>).
    /// </summary>
    public bool Add(OpenProgram program)
    {
        var name = program.Name.Trim();
        if (program.ProgramFile.Length is 0 or > LongestName || name.Length is 0 or > LongestName) return false;
        return Change(kept => MayAdd(kept, program.ProgramFile)
            ? new Kept(kept.Off.Except([program.ProgramFile], ProgramFiles), [.. kept.Added, new AddedProgram(program.ProgramFile, name)])
            : null);
    }

    /// <summary>
    /// Removes a program the reader added; its switch goes with it. False when the reader added
    /// no such program (a reading app of the ready list can be turned off, not removed).
    /// </summary>
    public bool Remove(string? programFile)
    {
        if (programFile is null) return false;
        return Change(kept => kept.Added.Any(program => ProgramFiles.Equals(program.ProgramFile, programFile))
            ? new Kept(
                kept.Off.Except([programFile], ProgramFiles),
                [.. kept.Added.Where(program => !ProgramFiles.Equals(program.ProgramFile, programFile))])
            : null);
    }

    /// <summary>
    /// Makes a change, one at a time, saves it and tells of it when it changed something. The
    /// change gives back the list as it is to be, or null when it can't be made.
    /// </summary>
    /// <returns>False when the change couldn't be made.</returns>
    private bool Change(Func<Kept, Kept?> change)
    {
        bool changed;
        lock (_oneAtATime)
        {
            if (change(_kept) is not { } after) return false;
            changed = !after.Off.SetEquals(_kept.Off) || !after.Added.SequenceEqual(_kept.Added);
            if (changed)
            {
                // In lower case and in order, so the same list is always saved the same way.
                string[] off = [.. after.Off.Select(program => program.ToLowerInvariant()).Order(StringComparer.Ordinal)];
                _notebook.SaveSetting(Setting, JsonSerializer.Serialize(new Saved(off, [.. after.Added]), Json));
                _kept = after;
            }
        }
        if (changed) Changed?.Invoke();
        return true;
    }

    /// <summary>What the Notebook keeps; the list as it was when nothing was ever kept, or nothing that reads.</summary>
    private static Kept Read(string? saved)
    {
        var nothing = new Kept([], []);
        if (saved is null) return nothing;
        try
        {
            if (JsonSerializer.Deserialize<Saved>(saved, Json) is not { } read) return nothing;
            var off = (read.Off ?? []).OfType<string>();
            // A program kept twice, or one the list has now (in a later version's ready list), is left out.
            var added = (read.Added ?? [])
                .OfType<AddedProgram>()
                .Where(program => program is { ProgramFile.Length: > 0 and <= LongestName, Name.Length: > 0 and <= LongestName })
                .Where(program => !NeverListed.Contains(program.ProgramFile) && !ReadyList.Any(app => Has(app, program.ProgramFile)))
                .DistinctBy(program => program.ProgramFile, ProgramFiles);
            return new Kept(off, [.. added]);
        }
        catch (JsonException)
        {
            return nothing;
        }
    }

    /// <summary>The ready list: the tried reading apps, then the untried ones.</summary>
    private static IEnumerable<ListedReadingApp> ReadyList =>
    [
        .. TriedApps.Select(app => new ListedReadingApp(app.Name, app.Programs, ReadingAppGroup.Tried, On: true)),
        .. NotTriedApps.Select(app => new ListedReadingApp(app.Name, app.Programs, ReadingAppGroup.NotTried, On: true)),
    ];

    /// <summary>The list as it is, made from what the Notebook keeps of it.</summary>
    private sealed class Kept
    {
        /// <param name="off">The program files turned off.</param>
        /// <param name="added">The programs the reader added, in the order they were added.</param>
        public Kept(IEnumerable<string> off, IReadOnlyList<AddedProgram> added)
        {
            Off = off.ToFrozenSet(ProgramFiles);
            Added = added;
            Apps =
            [
                .. ReadyList.Select(app => app with { On = IsOn(app.Programs) }),
                .. added.Select(program => new ListedReadingApp(program.Name, [program.ProgramFile], ReadingAppGroup.Added, IsOn([program.ProgramFile]))),
            ];
            OnByProgram = Apps
                .Where(app => app.On)
                .SelectMany(app => app.Programs.Select(program => new ReadingApp(app.Name, program)))
                .ToFrozenDictionary(app => app.ProgramFile, ProgramFiles);
        }

        /// <summary>The program files turned off, compared without case.</summary>
        public FrozenSet<string> Off { get; }

        public IReadOnlyList<AddedProgram> Added { get; }

        public IReadOnlyList<ListedReadingApp> Apps { get; }

        /// <summary>The reading apps that are on, by each of their program files, compared without case.</summary>
        public FrozenDictionary<string, ReadingApp> OnByProgram { get; }

        private bool IsOn(IEnumerable<string> programs) => !programs.Any(Off.Contains);
    }

    /// <summary>A program the reader added: its program file, and the name it gave itself then.</summary>
    private sealed record AddedProgram(string ProgramFile, string Name);

    /// <summary>The list as the Notebook keeps it, in JSON: the program files turned off, in lower case, and the programs the reader added.</summary>
    private sealed record Saved(string?[]? Off, AddedProgram?[]? Added);
}
