namespace RealtimeDictionary.ReadingSide;

/// <summary>A point on the screen, in the screen's own pixels (the app is aware of each monitor's scaling).</summary>
public readonly record struct ScreenPoint(int X, int Y);

/// <summary>A rectangle on the screen, in the screen's own pixels: its right and bottom edges are just outside it.</summary>
public readonly record struct ScreenRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;

    public bool Contains(ScreenPoint point) => point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
}

/// <summary>What the mouse did, as the low-level mouse hook hears it.</summary>
public enum MouseAction { Move, LeftDown, LeftUp, RightDown, RightUp, MiddleDown, MiddleUp, Wheel, HorizontalWheel }

/// <summary>One event of the mouse, where the pointer was then.</summary>
public readonly record struct MouseEvent(MouseAction Action, ScreenPoint Point);

/// <summary>One press or release of a key, by its Windows virtual-key code.</summary>
public readonly record struct KeyEvent(int Key, bool Down);

/// <summary>What the hooks do with an event: pass it on to the program it was meant for, or swallow it.</summary>
public enum HookAnswer { LetThrough, Swallow }

/// <summary>
/// Hears every event of the mouse and the keyboard, on the hooks' own thread, and answers at once.
/// It never waits: Windows gives a hook only a short time, and the whole PC's mouse and keyboard
/// wait for its answer.
/// </summary>
public interface IHookListener
{
    HookAnswer OnMouse(MouseEvent e);
    HookAnswer OnKey(KeyEvent e);
}

/// <summary>A window shown on the screen, and the process it belongs to.</summary>
/// <param name="Window">The window's handle: the top-level window, not a part of it.</param>
public readonly record struct DesktopWindow(nint Window, int ProcessId);

/// <summary>A picture of a window, and where on the screen it was. Its pixels map one to one onto the screen's.</summary>
public sealed class ScreenPicture(System.Drawing.Bitmap pixels, ScreenRect place) : IDisposable
{
    public System.Drawing.Bitmap Pixels { get; } = pixels;
    public ScreenRect Place { get; } = place;

    public void Dispose() => Pixels.Dispose();
}

/// <summary>
/// The one outer edge of the reading side: every call it makes into Windows. The app has one
/// that calls Windows itself (<see cref="WindowsDesktop"/>); the tests put a fake desktop in
/// its place, which plays the hooks' events, says which window is where, serves fixture
/// pictures, and records what the panel is sent.
/// </summary>
public interface IDesktop
{
    /// <summary>Starts the low-level mouse and keyboard hooks; every event goes to the listener first.</summary>
    void StartHooks(IHookListener listener);

    /// <summary>Takes the hooks away: the mouse and the keyboard go straight to the programs again.</summary>
    void StopHooks();

    /// <summary>
    /// The top-level window under a point, and its process. Answered at once, without asking any
    /// other program: the hooks' thread asks it.
    /// </summary>
    DesktopWindow? WindowAt(ScreenPoint point);

    /// <summary>
    /// The name of the program file a process runs, such as "Acrobat.exe"; null when Windows
    /// doesn't say. It may take a moment, so it is never asked on the hooks' thread.
    /// </summary>
    string? ProgramFileOf(int processId);

    /// <summary>Where a window is on the screen; null when it is gone.</summary>
    ScreenRect? PlaceOf(nint window);

    /// <summary>
    /// A picture of a window as it is drawn now, with what other windows cover of it left out;
    /// null when it is gone or can't be drawn.
    /// </summary>
    ScreenPicture? PictureOf(nint window);

    /// <summary>Whether Windows' apps are set to their dark look.</summary>
    bool AppsAreDark { get; }

    /// <summary>
    /// Shows the panel beside the reading app's window, never taking the focus from it, as soon
    /// as the panel's page has drawn what it was last sent.
    /// </summary>
    void ShowPanel(ScreenRect readingWindow);

    /// <summary>Hides the panel.</summary>
    void HidePanel();

    /// <summary>Sends a message (JSON) to the panel's page.</summary>
    void SendToPanel(string message);

    /// <summary>A message (JSON) from the panel's page: the reader clicked its ✕ or one of its links.</summary>
    event Action<string>? PanelMessage;
}
