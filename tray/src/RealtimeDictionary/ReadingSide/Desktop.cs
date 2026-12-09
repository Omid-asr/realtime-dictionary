using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace RealtimeDictionary.ReadingSide;

/// <summary>A point on the screen, in the screen's own pixels (the app is aware of each monitor's scaling).</summary>
public readonly record struct ScreenPoint(int X, int Y);

/// <summary>A rectangle on the screen, in the screen's own pixels: its right and bottom edges are just outside it.</summary>
public readonly record struct ScreenRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;

    public bool Contains(ScreenPoint point) => point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

    /// <summary>The point in its middle.</summary>
    public ScreenPoint Middle => new(Left + Width / 2, Top + Height / 2);

    /// <summary>The part this and another rectangle share; null when they share none.</summary>
    public ScreenRect? Intersection(ScreenRect other)
    {
        var shared = new ScreenRect(Math.Max(Left, other.Left), Math.Max(Top, other.Top), Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));
        return shared.Width > 0 && shared.Height > 0 ? shared : null;
    }

    /// <summary>How far apart this and another rectangle are, across and down together; 0 when they touch or overlap.</summary>
    public long DistanceTo(ScreenRect other)
    {
        long across = Math.Max(0, Math.Max(Left - other.Right, other.Left - Right));
        long down = Math.Max(0, Math.Max(Top - other.Bottom, other.Top - Bottom));
        return across + down;
    }

    /// <summary>The rectangle around all of these.</summary>
    public static ScreenRect Around(IEnumerable<ScreenRect> rects) => rects.Aggregate((all, r) => new ScreenRect(
        Math.Min(all.Left, r.Left), Math.Min(all.Top, r.Top), Math.Max(all.Right, r.Right), Math.Max(all.Bottom, r.Bottom)));

    /// <summary>This rectangle moved as little as it takes to be whole inside an area; no wider or taller than it.</summary>
    public ScreenRect KeptOn(ScreenRect area)
    {
        var width = Math.Min(Width, area.Width);
        var height = Math.Min(Height, area.Height);
        var left = Math.Clamp(Left, area.Left, area.Right - width);
        var top = Math.Clamp(Top, area.Top, area.Bottom - height);
        return new ScreenRect(left, top, left + width, top + height);
    }
}

/// <summary>A monitor: the part of it windows stand in (without the taskbar), and how much its scaling enlarges what is drawn on it (1.5 at 150%).</summary>
public readonly record struct DesktopMonitor(ScreenRect WorkingArea, double Scale)
{
    /// <summary>A length in a page's CSS pixels, as many of the screen's pixels as it takes on this monitor.</summary>
    public int ScreenPixels(double cssPixels) => (int)Math.Round(cssPixels * Scale);

    /// <summary>A length in the screen's pixels, in a page's CSS pixels on this monitor, to a tenth.</summary>
    public double CssPixels(double screenPixels) => Math.Round(screenPixels / Scale, 1);
}

/// <summary>What the mouse did, as the low-level mouse hook hears it.</summary>
public enum MouseAction { Move, LeftDown, LeftUp, RightDown, RightUp, MiddleDown, MiddleUp, Wheel, HorizontalWheel }

/// <summary>One event of the mouse, where the pointer was then.</summary>
/// <param name="Time">When it happened, counted from a moment of Windows' own: only the time between two events means anything.</param>
public readonly record struct MouseEvent(MouseAction Action, ScreenPoint Point, TimeSpan Time);

/// <summary>One press or release of a key, by its Windows virtual-key code.</summary>
/// <param name="Time">When it happened, counted as <see cref="MouseEvent.Time"/> is.</param>
public readonly record struct KeyEvent(int Key, bool Down, TimeSpan Time);

/// <summary>
/// A short notice by the pointer, such as «حالت دیکشنری روشن شد» (Dictionary Mode is on), that
/// goes away by itself after a moment.
/// </summary>
/// <param name="Text">What it says, in the Explanation Language.</param>
/// <param name="RightToLeft">Whether that language reads right to left.</param>
/// <param name="Pointer">Where the pointer is: the notice stands just by it.</param>
public readonly record struct PointerNotice(string Text, bool RightToLeft, ScreenPoint Pointer);

/// <summary>What happened to a window.</summary>
public enum WindowChange
{
    /// <summary>It became the window in front, the one the keyboard types into.</summary>
    CameToFront,
    Minimized,
    /// <summary>It is gone: its process is no longer known (0).</summary>
    Closed,
    /// <summary>It may have moved or changed size: Windows tells this of every window, maybe when it stays where it was.</summary>
    Moved,
}

/// <summary>Something that happened to a top-level window.</summary>
public readonly record struct WindowEvent(WindowChange Change, DesktopWindow Window);

/// <summary>What the hooks do with an event: pass it on to the program it was meant for, or swallow it.</summary>
public enum HookAnswer { LetThrough, Swallow }

/// <summary>
/// Hears every event of the mouse and the keyboard, on the hooks' own thread, and answers at once.
/// It never waits: Windows gives a hook only a short time, and the whole PC's mouse and keyboard
/// wait for its answer. What happens to the windows it hears on another thread of their own,
/// maybe while it hears a key or a click.
/// </summary>
public interface IHookListener
{
    HookAnswer OnMouse(MouseEvent e);
    HookAnswer OnKey(KeyEvent e);
    void OnWindow(WindowEvent e);
}

/// <summary>A window shown on the screen, and the process it belongs to.</summary>
/// <param name="Window">The window's handle: the top-level window, not a part of it.</param>
public readonly record struct DesktopWindow(nint Window, int ProcessId);

/// <summary>A program with a window open: the name of its program file, and the name it gives itself, such as "Notepad".</summary>
public readonly record struct OpenProgram(string ProgramFile, string Name)
{
    /// <summary>
    /// The name a program gives itself in its file: its description, else its product's name,
    /// else its file's name without ".exe". A description that is only the file's name says no
    /// more than the file does (Windows 11's Notepad describes itself as "Notepad.exe"), so the
    /// product's name is taken then.
    /// </summary>
    public static string NameFrom(string programFile, string? description, string? productName) =>
        new[] { description, productName }
            .Select(name => name?.Trim())
            .FirstOrDefault(name => !string.IsNullOrEmpty(name) && !string.Equals(name, programFile, StringComparison.OrdinalIgnoreCase))
        ?? Path.GetFileNameWithoutExtension(programFile);
}

/// <summary>
/// A picture of a window, and where on the screen it was. Its pixels cover that place: one to one
/// with the screen's, or, for a window Windows stretches to the display scaling, as its program
/// drew it at its own size (see <see cref="AsSeen"/>).
/// </summary>
public sealed class ScreenPicture(Bitmap pixels, ScreenRect place) : IDisposable
{
    public Bitmap Pixels { get; } = pixels;
    public ScreenRect Place { get; } = place;

    /// <summary>How much Windows stretched the window this picture is of: 1 for one shown at its own size, 1.5 for one stretched from 100% to 150%.</summary>
    public double Stretch => (double)Place.Width / Pixels.Width;

    /// <summary>
    /// The window as the reader sees it, its pixels one to one with the screen's. A program that
    /// knows no scaling, or only the one it started with, draws itself at its own size, and Windows
    /// stretches that to its place on a screen of another scaling (or shrinks it, on a screen of
    /// less): its picture is stretched or shrunk the same way. Any other picture is given back as
    /// it is. This picture is given up for the one given back: when that is a new one, or when
    /// making it fails, this one is disposed.
    /// </summary>
    public ScreenPicture AsSeen()
    {
        if (Pixels.Width == Place.Width && Pixels.Height == Place.Height) return this;
        try
        {
            var seen = new Bitmap(Place.Width, Place.Height, PixelFormat.Format32bppArgb);
            try
            {
                using var drawing = Graphics.FromImage(seen);
                using var edges = new ImageAttributes();
                drawing.InterpolationMode = InterpolationMode.HighQualityBicubic;
                drawing.PixelOffsetMode = PixelOffsetMode.Half;
                // The edges' own pixels are drawn past them, not a dark fringe of nothing.
                edges.SetWrapMode(WrapMode.TileFlipXY);
                drawing.DrawImage(Pixels, new Rectangle(0, 0, seen.Width, seen.Height), 0, 0, Pixels.Width, Pixels.Height, GraphicsUnit.Pixel, edges);
                return new ScreenPicture(seen, Place);
            }
            catch
            {
                seen.Dispose();
                throw;
            }
        }
        finally
        {
            Dispose();
        }
    }

    public void Dispose() => Pixels.Dispose();
}

/// <summary>
/// The text under a point of a window, as UI Automation's text pattern of the document there
/// gives it (Word's): the paragraph under the point, and which of its characters is there.
/// </summary>
/// <param name="Paragraph">The paragraph's text, as the program gives it: Word ends it with "\r", and a table cell's with "\a".</param>
/// <param name="At">Where in the paragraph's text the character under the point is.</param>
/// <param name="Places">Finds the paragraph's stretches on the screen.</param>
public sealed record TextAtPoint(string Paragraph, int At, IParagraphPlaces Places);

/// <summary>Where the stretches of a paragraph are drawn, as the program that shows it says.</summary>
public interface IParagraphPlaces
{
    /// <summary>
    /// Where a stretch of the paragraph's text is drawn now: a rectangle for each line it is on;
    /// none when it isn't drawn on the screen (scrolled away) or the paragraph is gone. It asks
    /// the window's program, which may take a moment: never on the hooks' thread, nor on a
    /// thread with windows.
    /// </summary>
    IReadOnlyList<ScreenRect> PlacesOf(int start, int length);
}

/// <summary>What is selected in the document a window shows, and whether the character under a point is selected.</summary>
/// <param name="Text">The selection's text, as the program gives it: Word's paragraphs end with "\r".</param>
/// <param name="Places">Where the selection is drawn now: a rectangle for each line of it on the screen.</param>
public sealed record DocumentSelection(string Text, bool HoldsPoint, IReadOnlyList<ScreenRect> Places);

/// <summary>One of the formats the clipboard holds, by Windows' number for it, and its data.</summary>
public sealed record ClipboardFormat(uint Format, byte[] Data);

/// <summary>What the clipboard holds: each of its formats, as many as it had, in the order Windows gave them.</summary>
public sealed record ClipboardContents(IReadOnlyList<ClipboardFormat> Formats)
{
    /// <summary>Windows' number for text in Unicode (CF_UNICODETEXT): UTF-16, ended by a nul.</summary>
    public const uint UnicodeText = 13;

    /// <summary>A clipboard that holds nothing.</summary>
    public static ClipboardContents Nothing { get; } = new([]);

    /// <summary>The text the clipboard holds; null when it holds none (nothing, or only a picture).</summary>
    public string? Text => Formats.FirstOrDefault(f => f.Format == UnicodeText) is { } text
        ? System.Text.Encoding.Unicode.GetString(text.Data).Split('\0', 2)[0]
        : null;

    /// <summary>A clipboard holding a text, as a program's copy puts it there (and Windows makes its other text formats of it).</summary>
    public static ClipboardContents OfText(string text) =>
        new([new ClipboardFormat(UnicodeText, System.Text.Encoding.Unicode.GetBytes(text + "\0"))]);
}

/// <summary>
/// The one outer edge of the reading side: every call it makes into Windows, those of what it
/// gives back too (a paragraph's places, <see cref="IParagraphPlaces"/>). The app has one that
/// calls Windows itself (<see cref="WindowsDesktop"/>); the tests put a fake desktop in its
/// place, which plays the hooks' events, says which window is where, serves fixture pictures,
/// answers for Word's text, plays the clipboard and what a copy puts there, and records what
/// the panel is sent.
/// </summary>
public interface IDesktop
{
    /// <summary>
    /// Starts the low-level mouse and keyboard hooks; every event goes to the listener first. The
    /// listener also hears when a window comes to the front, is minimized, closes, or moves or
    /// changes size.
    /// </summary>
    void StartHooks(IHookListener listener);

    /// <summary>Takes the hooks away: the mouse and the keyboard go straight to the programs again.</summary>
    void StopHooks();

    /// <summary>
    /// The top-level window under a point, and its process. Answered at once, without asking any
    /// other program: the hooks' thread asks it.
    /// </summary>
    DesktopWindow? WindowAt(ScreenPoint point);

    /// <summary>
    /// The top-level window in front, the one the keyboard types into, and its process; null when
    /// none is. Answered at once, without asking any other program: the hooks' thread asks it.
    /// </summary>
    DesktopWindow? WindowInFront();

    /// <summary>
    /// The name of the program file a process runs, such as "Acrobat.exe"; null when Windows
    /// doesn't say. It may take a moment, so it is never asked on the hooks' thread.
    /// </summary>
    string? ProgramFileOf(int processId);

    /// <summary>
    /// Whether a process runs with more rights than this app, as a program run as administrator
    /// does: Windows then lets this app neither read its windows nor act in them. It may take a
    /// moment, so it is never asked on the hooks' thread.
    /// </summary>
    bool RunsAsAdministrator(int processId);

    /// <summary>
    /// The programs with a window open now, on the screen or minimized on the taskbar, each once:
    /// what the reader may add to the reading apps. It asks Windows of every window, which may
    /// take a moment: never on the hooks' thread.
    /// </summary>
    IReadOnlyList<OpenProgram> ProgramsWithWindows();

    /// <summary>Where a window is on the screen; null when it is gone.</summary>
    ScreenRect? PlaceOf(nint window);

    /// <summary>
    /// A window's title, as its title bar and the taskbar show it; null when it is gone or has
    /// none. Read from what Windows keeps, without asking the window's program.
    /// </summary>
    string? WindowTitleOf(nint window);

    /// <summary>
    /// The name of the first Document element UI Automation finds in a window, such as the book
    /// the Kindle app shows; null when it finds none. It asks the window's program, which may
    /// take a moment, so it is never asked on the hooks' thread.
    /// </summary>
    string? DocumentNameOf(nint window);

    /// <summary>
    /// The text under a point of a window, as UI Automation's text pattern gives it, of the
    /// document shown there (Word's); null when there is none: no such document is shown there,
    /// or what is under the point is no text of it (a picture, the margin, a text box the
    /// document doesn't give). It asks the window's program, which may take a moment, so it is
    /// never asked on the hooks' thread. It never takes the focus, nor changes what is selected.
    /// </summary>
    TextAtPoint? DocumentTextAt(nint window, ScreenPoint point);

    /// <summary>
    /// What is selected in the document shown at a point of a window, as UI Automation's text
    /// pattern gives it (Word's selection, with no copy), and whether the character under the
    /// point is in it; null when nothing is selected, or no such document is shown there. It
    /// asks the window's program, which may take a moment, so it is never asked on the hooks'
    /// thread. It never takes the focus, nor changes what is selected.
    /// </summary>
    DocumentSelection? DocumentSelectionAt(nint window, ScreenPoint point);

    /// <summary>
    /// How many times what the clipboard holds has changed, as Windows counts it: a copy that
    /// came changes it. Answered at once.
    /// </summary>
    uint ClipboardSequence { get; }

    /// <summary>
    /// Everything the clipboard holds now, in every format whose data can be kept; null when the
    /// clipboard can't be opened in time (another program holds it open). It may take a moment:
    /// never on the hooks' thread.
    /// </summary>
    ClipboardContents? ReadClipboard();

    /// <summary>
    /// Puts back on the clipboard what it held, marked so that Windows leaves this out of the
    /// clipboard history (Win+V) and the cloud clipboard; false when the clipboard can't be
    /// opened in time. Never on the hooks' thread.
    /// </summary>
    bool PutBackClipboard(ClipboardContents contents);

    /// <summary>
    /// Brings a window to the front, as a click on it would, so that the keys sent next go to it;
    /// false when Windows wouldn't. Never on the hooks' thread.
    /// </summary>
    bool BringToFront(nint window);

    /// <summary>
    /// Sends Ctrl+C to the window in front, as if typed: its program copies what is selected
    /// there, as it does for the reader. Sent only while the reader holds no key (Ctrl, Shift, Alt
    /// or a Windows key), which would make it another shortcut. Never on the hooks' thread.
    /// </summary>
    void SendCopy();

    /// <summary>
    /// A picture of a window as it is drawn now, with what other windows cover of it left out;
    /// null when it is gone or can't be drawn. A window Windows stretches to the display scaling
    /// (or shrinks) comes as its program drew it, at its own size: not the size of its place.
    /// </summary>
    ScreenPicture? PictureOf(nint window);

    /// <summary>
    /// Whether a key, or a mouse button (1, 2 and 4: left, right and middle), is down now, as
    /// Windows counts it: Shift, Ctrl and Alt (0x10 to 0x12) by either side's key. A key the hooks swallowed never went down for Windows, and one let go
    /// where the hooks hear nothing (the lock screen) is up. Answered at once: the hooks' thread
    /// asks it, about events after the key's own.
    /// </summary>
    bool IsKeyDown(int key);

    /// <summary>
    /// How soon a second click must follow the first to make a double-click, as the reader set it
    /// in Windows. Answered at once: the hooks' thread asks it.
    /// </summary>
    TimeSpan DoubleClickTime { get; }

    /// <summary>
    /// How far apart, across (X) and down (Y), the two clicks of a double-click may be at most,
    /// in the screen's pixels, as Windows counts it. Answered at once: the hooks' thread asks it.
    /// </summary>
    (int X, int Y) DoubleClickDistance { get; }

    /// <summary>Whether Windows' apps are set to their dark look.</summary>
    bool AppsAreDark { get; }

    /// <summary>The monitors as they are now.</summary>
    IReadOnlyList<DesktopMonitor> Monitors { get; }

    /// <summary>
    /// Puts the panel's window at a place on the screen, and shows it there if it was hidden,
    /// never taking the focus. Never waits: the hooks' thread moves the panel the reader drags.
    /// </summary>
    void PutPanel(ScreenRect place);

    /// <summary>Hides the panel. Never waits.</summary>
    void HidePanel();

    /// <summary>Sends a message (JSON) to the panel's page.</summary>
    void SendToPanel(string message);

    /// <summary>
    /// Lights up these places of the screen over whatever is drawn there, in place of what was
    /// lit before: a window on top of the others, under the panel, that never takes the focus and
    /// that clicks and the wheel go through to the window under it. Never waits.
    /// </summary>
    void ShowHighlight(IReadOnlyList<ScreenRect> places);

    /// <summary>Takes the highlight away. Never waits.</summary>
    void HideHighlight();

    /// <summary>
    /// Shows the outline of the box the reader drags, round this place of the screen, in place of
    /// where it stood: a thin line in a window on top of the others that never takes the focus
    /// and that the mouse goes through. Never waits: the hooks' thread moves it with the pointer.
    /// </summary>
    void ShowBox(ScreenRect place);

    /// <summary>Takes the box's outline away. Never waits.</summary>
    void HideBox();

    /// <summary>
    /// Shows a notice by the pointer, in place of one on show, in a window on top of the others
    /// that never takes the focus and that the mouse goes through; it goes away by itself after a
    /// moment. Never waits.
    /// </summary>
    void ShowNotice(PointerNotice notice);

    /// <summary>A message (JSON) from the panel's page: how big the panel is, or what the reader did in it.</summary>
    event Action<string>? PanelMessage;
}

/// <summary>The reader's keys and clicks, counted the same wherever the reading side hears them.</summary>
public static class DesktopInput
{
    /// <summary>Shift, Ctrl and Alt (either side's), and the two Windows keys.</summary>
    private static readonly int[] Modifiers = [0x10, 0x11, 0x12, 0x5B, 0x5C];

    /// <summary>Whether the reader holds Shift, Ctrl, Alt or a Windows key: a click with one is no plain click, and a Ctrl+C sent with one is another shortcut.</summary>
    public static bool AnyModifierDown(this IDesktop desktop) => Modifiers.Any(desktop.IsKeyDown);

    /// <summary>Whether a press follows another soon enough, and near enough, to make a double-click with it, as Windows counts it.</summary>
    public static bool IsDoubleClick(this IDesktop desktop, MouseEvent first, MouseEvent second)
    {
        var (across, down) = desktop.DoubleClickDistance;
        return second.Time - first.Time <= desktop.DoubleClickTime
            && Math.Abs(second.Point.X - first.Point.X) <= across && Math.Abs(second.Point.Y - first.Point.Y) <= down;
    }
}
