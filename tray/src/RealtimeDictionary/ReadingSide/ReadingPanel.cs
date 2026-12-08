using System.Diagnostics;
using System.Text.Json;

namespace RealtimeDictionary.ReadingSide;

/// <summary>Where the clicked word, its sentence and its paragraph's column are on the screen: what the panel keeps clear of.</summary>
public sealed record ClickedText(TextBox Column, TextBox Sentence, TextBox Word);

/// <summary>
/// The panel window of the Windows reading apps as the reader meets it: open for one Lookup at
/// a time, standing where it doesn't cover the paragraph clicked, or where the reader dragged
/// the last one; and closed the ways a reader expects: Esc, which the reading app then never
/// sees; a click outside it, which reaches the window clicked; its ✕; its reading app's window
/// minimized or closed; another program coming to the front. What it shows is sent to its page
/// (Pages/windows-panel.js); what the Lookup is, and its reply, are <see cref="ReadingAppLookups"/>'s.
/// </summary>
/// <remarks>
/// <para>
/// Its own place is the browser's rule, which the page runs (panel-position.js): the page is
/// told where the clicked column, sentence and word are in the reading app's window, in its own
/// CSS pixels, and says where in that window the panel goes and how big it is. The panel is
/// then put there, in the screen's pixels, kept whole on its monitor.
/// </para>
/// <para>
/// The reader drags it by any part of its page that is no button. The window never takes the
/// focus, so Windows can't drag it: the page says a press may become a drag, and the hooks,
/// which hear the press and every move, move the window with the pointer. Where it is let go
/// is kept (<see cref="PanelPlace.InReadingApps"/>), apart from the pages' place, and the next
/// panels open there, as long as a monitor shows it.
/// </para>
/// <para>
/// The hooks' thread asks it about every key and click, and it answers at once: what is on
/// show is kept under a lock held only for a moment, and what the desktop is asked to do with
/// the panel's window never waits.
/// </para>
/// </remarks>
internal sealed class ReadingPanel
{
    private const int VkEscape = 0x1B;

    /// <summary>The keys that make Esc another shortcut: Shift, Ctrl and Alt (either side's), and the two Windows keys.</summary>

    /// <summary>More than any panel's side, in CSS pixels: what the page says past it is no size.</summary>
    private const double MostCssPixels = 100_000;

    /// <summary>How far the pointer moves, in CSS pixels, before a press on the panel becomes a drag, as on the pages (panel.js).</summary>
    private const double DragStartsAfterCss = 4;

    /// <summary>What a panel the reader has placed keeps clear of at the monitor's top and bottom, together, in CSS pixels, as on the pages (panel.js).</summary>
    private const double MarginsCss = 32;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IDesktop _desktop;
    private readonly ReaderSettings _settings;
    private readonly Action<int> _closed;
    private readonly Action<Func<Task>> _handOver;

    /// <summary>The Lookup on show; null while the panel is closed.</summary>
    private Showing? _showing;
    private readonly Lock _lock = new();

    /// <summary>Where the left button was pressed on the panel, while it is held; under the lock, as the page's word about it comes on another thread.</summary>
    private ScreenPoint? _pressedOnPanel;

    /// <summary>The drag under way; null when the panel isn't being dragged. Under the lock.</summary>
    private Drag? _drag;

    /// <summary>Whether the panel swallowed the Esc held now: its repeats and its release are the panel's too. The hooks' thread's own.</summary>
    private bool _escapeSwallowed;

    /// <param name="closed">Told the id of the Lookup whose panel closed, whatever closed it.</param>
    /// <param name="handOver">Does work off the hooks' thread, after the work handed over before it.</param>
    public ReadingPanel(IDesktop desktop, ReaderSettings settings, Action<int> closed, Action<Func<Task>> handOver)
    {
        _desktop = desktop;
        _settings = settings;
        _closed = closed;
        _handOver = handOver;
    }

    /// <summary>The panel on show for a Lookup, and how it finds its place.</summary>
    private sealed class Showing(int id, DesktopWindow readingWindow, DesktopMonitor monitor, ScreenRect area, ScreenPoint? placed)
    {
        public int Id { get; } = id;

        /// <summary>The reading app's window the Lookup was read in.</summary>
        public DesktopWindow ReadingWindow { get; } = readingWindow;

        /// <summary>The monitor it stands on; another once the reader drags it there.</summary>
        public DesktopMonitor Monitor { get; set; } = monitor;

        /// <summary>The part of the reading app's window on that monitor, which the page counts from for the panel's own place.</summary>
        public ScreenRect Area { get; } = area;

        /// <summary>Where the reader has placed it: its top left on the screen; null while it keeps to its own place.</summary>
        public ScreenPoint? Placed { get; set; } = placed;

        /// <summary>How big its page says it is, in CSS pixels; null until it has said.</summary>
        public (double Width, double Height)? Size { get; set; }

        /// <summary>Where it stands now; null until its page has said how big it is.</summary>
        public ScreenRect? At { get; set; }
    }

    /// <summary>A press on the panel that the page said may become a drag, from where the pointer and the panel were then.</summary>
    private sealed class Drag(int id, ScreenPoint from, ScreenPoint panelFrom)
    {
        public int Id { get; } = id;
        public ScreenPoint From { get; } = from;
        public ScreenPoint PanelFrom { get; } = panelFrom;

        /// <summary>Whether the pointer has gone far enough to make it a drag.</summary>
        public bool Moved { get; set; }
    }

    /// <summary>
    /// Opens the panel for a Lookup, in place of what it showed (whose reading the caller stops),
    /// with the pointed word until its answer comes. The window shows once its page has said
    /// how big the panel is and where it goes; until then, a panel on show stands where it is,
    /// and a press on it is the panel's.
    /// </summary>
    /// <param name="sentence">The Lookup's sentence, which the page counts the places to light up in.</param>
    /// <param name="clickedAt">When the reader clicked, as <see cref="Stopwatch.GetTimestamp"/> counts.</param>
    /// <param name="readingWindow">The reading app's window the Lookup was read in.</param>
    /// <param name="readingPlace">Where that window is on the screen.</param>
    public void Open(int id, string word, string sentence, long clickedAt, DesktopWindow readingWindow, ScreenRect readingPlace, ClickedText clicked) =>
        OpenFor(id, word, sentence, clickedAt, readingWindow, readingPlace, clicked);

    /// <summary>
    /// Opens the panel for a Translation, in place of what it showed, as for a Lookup: it says it
    /// is translating until the Persian comes.
    /// </summary>
    /// <param name="clicked">What the panel keeps clear of: the selected text, as far as it is known, and the word clicked.</param>
    public void OpenTranslation(int id, long clickedAt, DesktopWindow readingWindow, ScreenRect readingPlace, ClickedText clicked) =>
        OpenFor(id, word: null, sentence: null, clickedAt, readingWindow, readingPlace, clicked);

    /// <summary>Opens the panel for a Lookup or a Translation, as <see cref="Open"/> and <see cref="OpenTranslation"/> say.</summary>
    /// <param name="word">The Lookup's word; null for a Translation, which has none.</param>
    private void OpenFor(int id, string? word, string? sentence, long clickedAt, DesktopWindow readingWindow, ScreenRect readingPlace, ClickedText clicked)
    {
        // Where the reader left the last panel, if a monitor still shows it; otherwise its own place.
        var placed = _settings.PanelPlace.InReadingApps is { } kept && _desktop.Monitors.Any(m => m.WorkingArea.Contains(kept)) ? kept : (ScreenPoint?)null;
        var monitor = placed is { } at ? MonitorAt(at) : MonitorOf(readingPlace);
        var area = readingPlace.Intersection(monitor.WorkingArea) ?? monitor.WorkingArea;
        var choices = _settings.Choices.Now;
        var message = Serialize(new
        {
            type = "open",
            id,
            translation = word is null,
            word,
            sentence,
            language = choices.ExplanationLanguage,
            textSize = choices.TextSize,
            look = _desktop.AppsAreDark ? "dark" : "light",
            sinceClickMs = (int)Stopwatch.GetElapsedTime(clickedAt).TotalMilliseconds,
            around = placed is null ? AroundTheClick(area, monitor, clicked) : null,
            tallest = Tallest(monitor),
        });
        lock (_lock)
        {
            // A panel on show stays until the page has said where the new one goes: no flicker.
            _showing = new Showing(id, readingWindow, monitor, area, placed) { At = _showing?.At, Size = _showing?.Size };
            _drag = null;
            _desktop.SendToPanel(message);
        }
    }

    /// <summary>How tall a panel the reader has placed may grow on a monitor, in its CSS pixels: past that, it scrolls.</summary>
    private static double Tallest(DesktopMonitor monitor) => monitor.CssPixels(monitor.WorkingArea.Height) - MarginsCss;

    /// <summary>
    /// What the page is told of the reading app's window, for the browser's rule: the size of the
    /// part of it on its monitor, and where the clicked column, sentence and word are in that
    /// part, in its CSS pixels, from its top left.
    /// </summary>
    private static object AroundTheClick(ScreenRect area, DesktopMonitor monitor, ClickedText clicked)
    {
        object Box(TextBox box) => new
        {
            left = monitor.CssPixels(box.Left - area.Left), top = monitor.CssPixels(box.Top - area.Top),
            right = monitor.CssPixels(box.Right - area.Left), bottom = monitor.CssPixels(box.Bottom - area.Top),
        };
        return new
        {
            width = monitor.CssPixels(area.Width),
            height = monitor.CssPixels(area.Height),
            column = Box(clicked.Column),
            sentence = Box(clicked.Sentence),
            word = Box(clicked.Word),
        };
    }

    /// <summary>
    /// The page has measured the panel it shows: how big it is, in CSS pixels, and, while it
    /// keeps to its own place, where in the reading app's window it goes. The panel is put
    /// there, or where the reader placed it, kept whole on its monitor.
    /// </summary>
    public void Sized(int id, double? width, double? height, double? left, double? top)
    {
        if (!IsCss(width, positive: true) || !IsCss(height, positive: true)) return;
        lock (_lock)
        {
            if (_showing is not { } shown || shown.Id != id) return;
            shown.Size = (width!.Value, height!.Value);
            if (shown.Placed is { } placed) PutAt(shown, placed);
            else if (IsCss(left) && IsCss(top))
                PutAt(shown, new ScreenPoint(shown.Area.Left + shown.Monitor.ScreenPixels(left!.Value), shown.Area.Top + shown.Monitor.ScreenPixels(top!.Value)));
        }
    }

    /// <summary>Puts the panel with its top left at a place, as big as its page says on its monitor, kept whole there. Under the lock.</summary>
    private void PutAt(Showing shown, ScreenPoint topLeft)
    {
        if (shown.Size is not { } size) return;
        var monitor = shown.Monitor;
        var wanted = new ScreenRect(topLeft.X, topLeft.Y, topLeft.X + monitor.ScreenPixels(size.Width), topLeft.Y + monitor.ScreenPixels(size.Height));
        shown.At = wanted.KeptOn(monitor.WorkingArea);
        _desktop.PutPanel(shown.At.Value);
    }

    private static bool IsCss(double? pixels, bool positive = false) =>
        pixels is { } given && double.IsFinite(given) && Math.Abs(given) <= MostCssPixels && (!positive || given > 0);

    /// <summary>The monitor most of a window is on, or the nearest one.</summary>
    private DesktopMonitor MonitorOf(ScreenRect window)
    {
        var monitors = _desktop.Monitors;
        if (monitors.Count == 0) return new DesktopMonitor(window, 1);
        return monitors.MaxBy(m => m.WorkingArea.Intersection(window) is { } shared ? (long)shared.Width * shared.Height : -m.WorkingArea.DistanceTo(window));
    }

    /// <summary>The monitor a point is on, or the nearest one.</summary>
    private DesktopMonitor MonitorAt(ScreenPoint point) => MonitorOf(new ScreenRect(point.X, point.Y, point.X + 1, point.Y + 1));

    /// <summary>Sends the page a message about a Lookup, if the panel still shows it; false when it doesn't.</summary>
    public bool SendAbout(int id, object message)
    {
        var json = Serialize(message);
        lock (_lock)
        {
            if (_showing?.Id != id) return false;
            _desktop.SendToPanel(json);
            return true;
        }
    }

    /// <summary>Closes the panel if it shows this Lookup.</summary>
    public void Close(int id)
    {
        lock (_lock)
        {
            if (_showing?.Id != id) return;
            Hide(id);
        }
        _closed(id);
    }

    /// <summary>Closes the panel, whatever it shows; false when it was closed already.</summary>
    public bool CloseIfOpen()
    {
        int id;
        lock (_lock)
        {
            if (_showing is not { } shown) return false;
            id = shown.Id;
            Hide(id);
        }
        _closed(id);
        return true;
    }

    /// <summary>Takes the panel off the screen, and tells its page; under the lock, so nothing sent for a later Lookup comes first.</summary>
    private void Hide(int id)
    {
        _showing = null;
        _drag = null;
        _desktop.HidePanel();
        _desktop.SendToPanel(Serialize(new { type = "close", id }));
    }

    /// <summary>
    /// A key, on the hooks' thread. Esc alone closes an open panel, and it is the panel's: the
    /// reading app sees neither it, nor its repeats while it is held, nor its release. With no
    /// panel open, or with Shift, Ctrl, Alt or a Windows key held, it is the reading app's.
    /// </summary>
    public HookAnswer OnKey(KeyEvent e)
    {
        if (e.Key != VkEscape)
        {
            // Windows repeats only the key pressed last: after another, an Esc still held repeats
            // no more, and a release the hooks never heard (the lock screen had the keyboard) holds
            // up no later Esc. A swallowed Esc never went down for Windows, which can't tell this.
            if (e.Down) _escapeSwallowed = false;
            return HookAnswer.LetThrough;
        }
        if (!e.Down)
        {
            var wasThePanels = _escapeSwallowed;
            _escapeSwallowed = false;
            return wasThePanels ? HookAnswer.Swallow : HookAnswer.LetThrough;
        }
        if (_escapeSwallowed) return HookAnswer.Swallow;
        // Asked of Windows, not counted here: a key let go on the lock screen is up, though the hooks never heard it.
        if (_desktop.AnyModifierDown() || !CloseIfOpen()) return HookAnswer.LetThrough;
        _escapeSwallowed = true;
        return HookAnswer.Swallow;
    }

    /// <summary>Whether a point of the screen is on the panel: nothing there is the reading app's.</summary>
    public bool Holds(ScreenPoint point)
    {
        lock (_lock) return _showing?.At is { } at && at.Contains(point);
    }

    /// <summary>
    /// The mouse, on the hooks' thread: all of it but a Ctrl+click in a reading app, which is the
    /// Lookups'. Each event reaches the window under the pointer as it would without the panel.
    /// A press outside the panel closes it; a left press on it may become a drag, which the
    /// pointer's moves carry on and the release ends.
    /// </summary>
    public void OnMouse(MouseEvent e)
    {
        switch (e.Action)
        {
            case MouseAction.Move:
                PointerMoved(e.Point);
                break;
            case MouseAction.LeftDown when Holds(e.Point):
                PressedOn(e.Point);
                break;
            case MouseAction.RightDown or MouseAction.MiddleDown when Holds(e.Point):
                break;
            case MouseAction.LeftDown or MouseAction.RightDown or MouseAction.MiddleDown:
                CloseIfOpen();
                break;
            case MouseAction.LeftUp:
                Released();
                break;
        }
    }

    /// <summary>
    /// The left button pressed on the panel. It reaches the page; if the page says it pressed no
    /// button there (<see cref="DragMayStart"/>), moving the pointer drags the panel, which never
    /// takes the focus to be dragged by Windows.
    /// </summary>
    private void PressedOn(ScreenPoint point)
    {
        lock (_lock)
        {
            _pressedOnPanel = point;
            _drag = null;
        }
    }

    /// <summary>The page says the press on it was on no button: the panel follows the pointer from where it was pressed, until the button is let go.</summary>
    public void DragMayStart(int id)
    {
        lock (_lock)
        {
            if (_showing is not { At: { } at } shown || shown.Id != id || _pressedOnPanel is not { } from) return;
            _drag = new Drag(id, from, new ScreenPoint(at.Left, at.Top));
        }
    }

    /// <summary>The pointer moved: a panel being dragged follows it, kept whole on the monitor it is taken to.</summary>
    private void PointerMoved(ScreenPoint point)
    {
        lock (_lock)
        {
            if (_drag is not { } drag || _showing is not { } shown || shown.Id != drag.Id) return;
            var (across, down) = (point.X - drag.From.X, point.Y - drag.From.Y);
            var startsAfter = shown.Monitor.ScreenPixels(DragStartsAfterCss);
            if (!drag.Moved && across * across + down * down < startsAfter * startsAfter) return;
            drag.Moved = true;
            shown.Monitor = MonitorAt(point);
            shown.Placed = new ScreenPoint(drag.PanelFrom.X + across, drag.PanelFrom.Y + down);
            PutAt(shown, shown.Placed.Value);
        }
    }

    /// <summary>
    /// The left button let go. A panel dragged stays where it was let go, and the next panels in
    /// the reading apps open there, kept off the hooks' thread.
    /// </summary>
    private void Released()
    {
        ScreenPoint placed;
        lock (_lock)
        {
            var drag = _drag;
            _pressedOnPanel = null;
            _drag = null;
            if (drag is not { Moved: true } || _showing is not { At: { } at } shown || shown.Id != drag.Id) return;
            // Where it is drawn now is where it was left: whole on its monitor.
            placed = new ScreenPoint(at.Left, at.Top);
            shown.Placed = placed;
            _desktop.SendToPanel(Serialize(new { type = "placed", id = shown.Id }));
        }
        _handOver(() =>
        {
            _settings.PanelPlace.KeepInReadingApps(placed);
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Something happened to a window, on the thread that hears it. The panel closes when its
    /// reading app's window is minimized or closed, and when another program, the dictionary's
    /// own windows too, comes to the front (a window of the reading app's own, such as its
    /// dialog, leaves it open). A card stays where it opened when the reading app's window
    /// moves: it can't follow the text.
    /// </summary>
    public void OnWindow(WindowEvent e)
    {
        Showing? shown;
        lock (_lock) shown = _showing;
        if (shown is null) return;
        var closes = e.Change switch
        {
            WindowChange.CameToFront => e.Window.ProcessId != shown.ReadingWindow.ProcessId,
            WindowChange.Minimized or WindowChange.Closed => e.Window.Window == shown.ReadingWindow.Window,
            _ => false,
        };
        if (closes) Close(shown.Id);
    }

    private static string Serialize(object message) => JsonSerializer.Serialize(message, Json);
}
