using System.Diagnostics;
using System.Text.Json;
using System.Threading.Channels;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Lookups in the Windows reading apps: hears the mouse and the keyboard through the
/// desktop's hooks, swallows a Ctrl+click over a reading app (its press and its release, so
/// the app never sees it: no link opens, and Word selects no sentence), takes the word and its
/// sentence from Word's own text, or, elsewhere and where Word gives none, reads them off a
/// picture of the app's window, and shows the Lookup in the panel window while the Meaning
/// Engine writes it, its Expression lit up over the words it was read from. A Ctrl+click on text
/// the reader selected, more than one word, is its Translation: Word's own selection, or
/// elsewhere what a copy of it brings (<see cref="ReadingAppCopies"/>); a copy that brings no
/// text (a locked PDF, a scanned page) gets one line in the panel, which says to drag a box
/// instead. Ctrl held and the mouse dragged is that box: its outline follows the pointer, Esc
/// cancels it, and on release the text in it is read off the window's picture and translated
/// (a drag too small to be a box is a Ctrl+click). When the reader has
/// turned them on, a double-click on a word starts its Lookup too, and reaches the reading app
/// all the same; and in Dictionary Mode the pointer resting on a word does. Ctrl pressed twice while a reading app is in front turns
/// Dictionary Mode on or off, with a notice by the pointer. Everything else reaches the programs
/// as it would without the dictionary.
/// </summary>
/// <remarks>
/// The hooks' thread only decides and hands work over: the text recognition and finding out
/// what a process is are done on a worker of their own, one at a time; a press's picture is
/// taken beside it at once; and a Lookup's reply comes on yet another thread, so a new click is
/// never kept waiting by an answer.
/// </remarks>
public sealed class ReadingAppLookups : IHookListener, IAsyncDisposable
{
    /// <summary>Ctrl, by either side's key.</summary>
    private const int VkControl = 0x11;

    /// <summary>The mouse's three buttons, as Windows counts them down or up.</summary>
    private static readonly int[] Buttons = [0x01, 0x02, 0x04];

    /// <summary>Space and the down arrow, and between them Page Up, Page Down, End, Home and the other arrows: the keys that scroll the text or turn its page.</summary>
    private const int VkSpace = 0x20, VkDown = 0x28;

    /// <summary>How often a moving pointer may hand over a look at the process under it.</summary>
    private const long LookEveryMs = 100;

    /// <summary>What starts a Lookup in a reading app.</summary>
    private enum Trigger { CtrlClick, DoubleClick, DictionaryMode }

    /// <summary>The trigger a Lookup is saved with, as on web pages.</summary>
    private static string SavedAs(Trigger trigger) => trigger switch
    {
        Trigger.CtrlClick => "ctrl-click",
        Trigger.DoubleClick => "double-click",
        _ => "dictionary-mode",
    };

    /// <summary>How long the pointer rests on a word, in Dictionary Mode, before its Lookup starts, as on the pages.</summary>
    private static readonly TimeSpan RestTime = TimeSpan.FromMilliseconds(700);

    /// <summary>How much sooner than <see cref="RestTime"/> a timer may say the pointer rested, as the clock counts: only a rest that began later is no rest yet.</summary>
    private static readonly TimeSpan RestLeeway = TimeSpan.FromMilliseconds(50);

    /// <summary>How far the pointer may drift, in the screen's pixels, and still be resting, as on the pages.</summary>
    private const int RestDrift = 4;

    /// <summary>
    /// How long a Lookup waits for its reading app to name its book once its word is read. The
    /// title is asked at the press, so it is nearly always there by then; a reading app that
    /// doesn't answer in time gives no title, and the Lookup goes to General.
    /// </summary>
    private static readonly TimeSpan TitleWait = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long a Lookup in Word waits for Word to give its text at the point, asked at the
    /// press: Word gives it in a few milliseconds; one busy for longer has its window's picture read.
    /// </summary>
    private static readonly TimeSpan TextWait = TimeSpan.FromSeconds(1);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IDesktop _desktop;
    private readonly ReadingPanel _panel;
    private readonly ReadingHighlight _highlight;
    private readonly ReadingAppProcesses _processes;
    private readonly TextRecognition _text;
    private readonly Spelling? _spelling;
    private readonly LookupRunner _lookups;
    private readonly ReaderSettings _settings;
    private readonly Notebook _notebook;
    private readonly string? _logFile;
    private readonly TimeProvider _clock;
    private readonly ITimer _restTimer;
    private readonly Channel<Func<Task>> _work = Channel.CreateUnbounded<Func<Task>>(new() { SingleReader = true });
    private readonly Task _worker;

    // The hooks' thread's own: read and written there only.
    private Press? _press;
    private long? _lookedAt;

    /// <summary>The mouse's buttons held down now, as the hooks heard them, one bit each.</summary>
    private int _buttonsHeld;

    /// <summary>Where the pointer was at the mouse's last event; null until the hooks heard one.</summary>
    private ScreenPoint? _pointer;

    private readonly CtrlTaps _ctrlTaps;

    /// <summary>Where the reader made a selection, as the hooks heard it.</summary>
    private readonly SelectionSigns _selectionSigns;

    /// <summary>The box the reader drags round text, holding Ctrl.</summary>
    private readonly BoxDrags _boxes;

    private readonly ReadingAppCopies _copies;

    /// <summary>Dictionary Mode turned over by Ctrl twice, one after another, in the order pressed.</summary>
    private Task _flips = Task.CompletedTask;
    private readonly Lock _flipsLock = new();

    /// <summary>A plain click in a reading app that a second may make a double-click, with the window's picture taken at it; null when none.</summary>
    private FirstClick? _firstClick;

    /// <summary>Where the pointer rests, in Dictionary Mode; null while it rests nowhere (a button held, a key, the wheel).</summary>
    private Rest? _rest;

    /// <summary>Where the word of the last Lookup was: a rest on it starts nothing, until the pointer has rested elsewhere. The worker's own.</summary>
    private WordOnScreen? _lookedUpLast;

    /// <summary>The text height last read in each window, which says how much its text is enlarged next time (the first time, its ink says).</summary>
    private readonly Dictionary<nint, double> _textHeights = [];

    /// <summary>The Lookup in the panel, and the reading of its reply; null while the panel is closed.</summary>
    private Shown? _shown;
    private readonly Lock _shownLock = new();
    private int _lastId;

    /// <param name="spelling">Windows' spell checker, which mends misread words; null when Windows has none.</param>
    /// <param name="clock">What time it is: how long the pointer has rested.</param>
    /// <param name="logFile">Where the times of each Lookup are written, for the hands-on test; null for nowhere.</param>
    public ReadingAppLookups(
        IDesktop desktop, ReadingAppProcesses processes, TextRecognition text, Spelling? spelling, LookupRunner lookups, ReaderSettings settings,
        Notebook notebook, TimeProvider clock, string? logFile)
    {
        _desktop = desktop;
        _processes = processes;
        _text = text;
        _spelling = spelling;
        _lookups = lookups;
        _settings = settings;
        _notebook = notebook;
        _logFile = logFile;
        _clock = clock;
        _restTimer = clock.CreateTimer(_ => Rested(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _ctrlTaps = new CtrlTaps(desktop);
        _selectionSigns = new SelectionSigns(desktop);
        _boxes = new BoxDrags(desktop);
        _copies = new ReadingAppCopies(desktop, Log);
        _panel = new ReadingPanel(desktop, settings, OnPanelClosed, HandOver);
        _highlight = new ReadingHighlight(desktop);
        _worker = Task.Run(WorkAsync);
        _desktop.PanelMessage += OnPanelMessage;
        _settings.ReadingApps.Changed += OnReadingAppsChanged;
        _settings.Switches.Changed += OnSwitchesChanged;
        try
        {
            _desktop.StartHooks(this);
            // The window in front is known before Ctrl twice is pressed in it, where the pointer may never go.
            if (_desktop.WindowInFront() is { } front) LookAtProcess(front.ProcessId);
        }
        catch
        {
            _desktop.PanelMessage -= OnPanelMessage;
            _settings.ReadingApps.Changed -= OnReadingAppsChanged;
            _settings.Switches.Changed -= OnSwitchesChanged;
            _restTimer.Dispose();
            _work.Writer.TryComplete();
            throw;
        }
    }

    /// <summary>A point in a reading app's window to look a word up at, with the window's picture on its way.</summary>
    /// <param name="Picture">The window's picture, taken as the reader pointed there.</param>
    /// <param name="Text">In Word, its text at the point, asked as the reader pointed there; null elsewhere.</param>
    /// <param name="TextMoves">How many times the text had moved by then (<see cref="ReadingHighlight.TextMoves"/>).</param>
    private sealed record Spot(DesktopWindow Window, ReadingApp App, ScreenPoint Point, Task<Taken?> Picture, Task<TextAtPoint?>? Text, long TextMoves);

    /// <summary>A swallowed press of Ctrl with the left button, waiting for its release.</summary>
    /// <param name="BookTitle">The title of the book or document in the window, asked at the press; null when it gives none.</param>
    /// <param name="Selected">What the reader selected there, as it is known at the press.</param>
    private sealed record Press(Spot Spot, Task<string?> BookTitle, SelectedAtPress Selected);

    /// <summary>What the reader selected in a reading app's window, as it is known at a Ctrl+click's press.</summary>
    /// <param name="InDocument">In Word, its selection, asked at the press; null elsewhere.</param>
    /// <param name="SeenInWindow">Whether the hooks heard the reader make a selection in the window since their last plain click there.</param>
    private sealed record SelectedAtPress(Task<DocumentSelection?>? InDocument, bool SeenInWindow);

    /// <summary>The first click of what may be a double-click, and when it was.</summary>
    private sealed record FirstClick(Spot Spot, MouseEvent Click);

    /// <summary>Where the pointer came to rest, and since when; once it has rested long enough, it must move on before it rests again.</summary>
    private sealed record Rest(ScreenPoint Point, DateTimeOffset Since, bool Rested = false);

    /// <summary>Where a word was read in a window: its box on the screen, and how many times the text had moved by then.</summary>
    private sealed record WordOnScreen(nint Window, TextBox Box, long TextMoves)
    {
        /// <summary>
        /// Whether this is the same word in the same place: in the same window, the text not moved
        /// since, and their boxes overlapping. Read again from another point, a word's box may
        /// differ by a pixel, and a letter of it may be misread.
        /// </summary>
        public bool IsSameAs(WordOnScreen other) =>
            other.Window == Window && other.TextMoves == TextMoves
            && other.Box.Left < Box.Right && Box.Left < other.Box.Right && other.Box.Top < Box.Bottom && Box.Top < other.Box.Bottom;
    }

    /// <summary>A window's picture, and where the window stood as it was taken.</summary>
    private sealed record Taken(ScreenPicture Picture, ScreenRect WindowPlace) : IDisposable
    {
        public void Dispose() => Picture.Dispose();
    }

    /// <summary>What the panel shows: a Lookup, or a Translation.</summary>
    private abstract record Asked;

    /// <summary>A Lookup, and its sentence as it was read, to light up its Expression.</summary>
    private sealed record LookupAsked(ExplainRequest Request, SentenceAsRead Read) : Asked;

    private sealed record TranslationAsked(TranslateRequest Request) : Asked;

    /// <summary>One line in place of a Translation, with no model call: the text can't be copied, or a box holds none (a notice's kind, <see cref="ExplainEvent"/>).</summary>
    private sealed record LineAsked(string Kind) : Asked;

    /// <summary>A Lookup or a Translation on show in the panel.</summary>
    /// <param name="Window">The reading app's window it was read in.</param>
    /// <param name="App">The reading app it was read in.</param>
    /// <param name="Clicked">Where the text clicked is on the screen: what the panel keeps clear of.</param>
    /// <param name="Reading">Stops reading its replies (the Lookup itself goes on, and is saved; a Translation runs to its end).</param>
    private sealed record Shown(int Id, Asked Asked, DesktopWindow Window, ReadingApp App, ClickedText Clicked, CancellationTokenSource Reading);

    /// <summary>
    /// A key, on the hooks' thread. The keys that scroll the text or turn its page (the arrows,
    /// Page Up, Page Down, Home, End and Space) move the text of the window in front.
    /// </summary>
    public HookAnswer OnKey(KeyEvent e)
    {
        if (e.Down)
        {
            // The reader is doing something else than pointing at a word.
            StopResting();
            if (e.Key is >= VkSpace and <= VkDown) _highlight.TextMayMoveIn(_desktop.WindowInFront());
        }
        // Ctrl, maybe the first of Ctrl twice: the window in front is known by the second.
        if (e.Down && CtrlTaps.IsCtrl(e.Key) && _desktop.WindowInFront() is { } front) LookAtProcess(front.ProcessId);
        if (_ctrlTaps.OnKey(e)) CtrlTwice();
        if (_boxes.OnKey(e)) return HookAnswer.Swallow;
        var answer = _panel.OnKey(e);
        if (answer == HookAnswer.LetThrough) _selectionSigns.OnKey(e);
        return answer;
    }

    /// <summary>
    /// Ctrl twice, on the hooks' thread: while a reading app that is on is in front, Dictionary
    /// Mode is turned over, off this thread, as it writes to the Notebook; one Ctrl twice after
    /// another, in the order pressed.
    /// </summary>
    private void CtrlTwice()
    {
        if (_desktop.WindowInFront() is not { } front || _processes.Of(front.ProcessId) is null) return;
        var pointer = _pointer;
        lock (_flipsLock) _flips = _flips.ContinueWith(_ =>
        {
            try
            {
                FlipDictionaryMode(front, pointer);
            }
            catch (Exception e)
            {
                // The Notebook's file is busy, or the app is closing: Dictionary Mode stays as it was.
                Log($"Ctrl twice failed: {e.GetType().Name}: {e.Message}");
            }
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// Turns Dictionary Mode over, and says so by the pointer (by the middle of the window in
    /// front when the hooks haven't heard the mouse yet). While paused it is turned over all the
    /// same, for when the reader turns Pause off, and the notice says that nothing starts until
    /// then. Turned off, it also closes the panel, as on the pages.
    /// </summary>
    private void FlipDictionaryMode(DesktopWindow front, ScreenPoint? pointer)
    {
        var on = _settings.Switches.FlipDictionaryMode();
        var words = AppText.In(_settings.Choices.Now);
        var said = !on ? words.DictionaryModeOff : _settings.Switches.Paused ? words.DictionaryModeOnButPaused : words.DictionaryModeOn;
        var at = pointer ?? (_desktop.PlaceOf(front.Window) is { } place
            ? place.Middle
            : (ScreenPoint?)null);
        if (at is { } shownAt) _desktop.ShowNotice(new PointerNotice(said, words.RightToLeft, shownAt));
        if (!on) _panel.CloseIfOpen();
    }

    public void OnWindow(WindowEvent e)
    {
        if (e.Change == WindowChange.Moved) _highlight.WindowMayHaveMoved(e.Window.Window);
        // The window in front is known before Ctrl twice may be pressed in it, where the pointer may never have been.
        if (e.Change == WindowChange.CameToFront) LookAtProcess(e.Window.ProcessId);
        _panel.OnWindow(e);
    }

    public HookAnswer OnMouse(MouseEvent e)
    {
        _pointer = e.Point;
        // A swallowed press dragged on is a box: its outline follows the pointer.
        if (e.Action == MouseAction.Move && _press is { } held) _boxes.Moved(held.Spot.Point, e.Point);
        // A click or the wheel between taps of Ctrl, or with Ctrl held, makes no Ctrl twice.
        if (e.Action is not (MouseAction.Move or MouseAction.LeftUp or MouseAction.RightUp or MouseAction.MiddleUp)) _ctrlTaps.Forget();
        NoteForRest(e);
        switch (e.Action)
        {
            case MouseAction.Move when _lookedAt is not { } lookedAt || Environment.TickCount64 - lookedAt >= LookEveryMs:
                _lookedAt = Environment.TickCount64;
                LookAtProcessAt(e.Point);
                break;

            // A Ctrl+click in a reading app: its Lookup takes the panel's place, or, on no word, closes it.
            // A press on the panel is the panel's, with Ctrl held or not: its page has it, and may drag the panel by it.
            case MouseAction.LeftDown when !_panel.Holds(e.Point) && CtrlClickAt(e.Point) is { } press:
                LetGo(Interlocked.Exchange(ref _firstClick, null));
                // A press whose release never came: its picture is let go, and its box with it.
                if (_press is { } unreleased) LetGo(unreleased.Spot);
                _boxes.End();
                _press = press;
                return HookAnswer.Swallow;

            // Any other press may begin a double-click, or end one; it reaches the program all the same.
            case MouseAction.LeftDown or MouseAction.RightDown or MouseAction.MiddleDown:
                PressedAt(e);
                break;

            // The wheel scrolls the window under the pointer, in front or not; over the panel, the panel's own text.
            case MouseAction.Wheel or MouseAction.HorizontalWheel when !_panel.Holds(e.Point):
                _highlight.TextMayMoveIn(_desktop.WindowAt(e.Point));
                break;

            case MouseAction.LeftUp when _press is { } press:
                // The release of a swallowed press is swallowed too, with Ctrl still down or not.
                _press = null;
                var cancelled = _boxes.End();
                var clickedAt = Stopwatch.GetTimestamp();
                // A press dragged far enough is a box; one cancelled with Esc starts nothing.
                if (cancelled) LetGo(press.Spot);
                else if (BoxDrags.Between(press.Spot.Point, e.Point) is { } box) HandOver(() => StartBoxAsync(press.Spot, box, () => press.BookTitle, clickedAt));
                else HandOver(() => StartAtAsync(press.Spot, () => press.BookTitle, Trigger.CtrlClick, clickedAt, press.Selected));
                return HookAnswer.Swallow;
        }
        // All else is the panel's to hear, and reaches the programs as it would without the dictionary.
        _panel.OnMouse(e);
        // A press on the panel selects nothing in the window under it.
        if (e.Action != MouseAction.LeftDown || !_panel.Holds(e.Point)) _selectionSigns.OnMouse(e);
        return HookAnswer.LetThrough;
    }

    /// <summary>
    /// The press of a Ctrl+click in a reading app, with the window's picture on its way; null
    /// for any other press of the left button, or while the app is paused.
    /// </summary>
    private Press? CtrlClickAt(ScreenPoint point)
    {
        var window = LookAtProcessAt(point);
        // Asked of Windows, not counted here: a Ctrl let go on the lock screen is up, though the hooks never heard it.
        if (!_desktop.IsKeyDown(VkControl) || _settings.Switches.Paused || window is not { } clicked || _processes.Of(clicked.ProcessId) is not { } app)
            return null;
        // What is lit goes before the picture is taken: a reading still under way for an earlier Lookup doesn't hold it up.
        _highlight.NewLookupComes();
        var selected = new SelectedAtPress(
            GivesItsText(app) ? Task.Run(() => AskSelection(clicked.Window, point, app.Name)) : null, _selectionSigns.SeenIn(clicked.Window));
        return new Press(SpotAt(clicked, app, point), Task.Run(() => AskTitle(clicked.Window, app)), selected);
    }

    /// <summary>
    /// What the mouse did, for Dictionary Mode, on the hooks' thread: the pointer moving on comes
    /// to rest where it is (a drift of a few pixels is still resting); a button held is a
    /// selection or a drag, and the wheel moves the text under a still pointer: neither is a rest.
    /// </summary>
    private void NoteForRest(MouseEvent e)
    {
        var button = e.Action switch
        {
            MouseAction.LeftDown or MouseAction.LeftUp => 1,
            MouseAction.RightDown or MouseAction.RightUp => 2,
            MouseAction.MiddleDown or MouseAction.MiddleUp => 4,
            _ => 0,
        };
        // A release the hooks never heard (the lock screen had the mouse): Windows knows the buttons are up.
        if (e.Action == MouseAction.Move && _buttonsHeld != 0 && _press is null && !Buttons.Any(_desktop.IsKeyDown)) _buttonsHeld = 0;
        switch (e.Action)
        {
            case MouseAction.Move when _buttonsHeld == 0 && _settings.Switches.Now is { DictionaryMode: true, Paused: false }:
                if (Volatile.Read(ref _rest) is { } rest
                    && Math.Abs(e.Point.X - rest.Point.X) <= RestDrift && Math.Abs(e.Point.Y - rest.Point.Y) <= RestDrift) return;
                Volatile.Write(ref _rest, new Rest(e.Point, _clock.GetUtcNow()));
                _restTimer.Change(RestTime, Timeout.InfiniteTimeSpan);
                break;
            case MouseAction.LeftDown or MouseAction.RightDown or MouseAction.MiddleDown:
                _buttonsHeld |= button;
                StopResting();
                break;
            case MouseAction.LeftUp or MouseAction.RightUp or MouseAction.MiddleUp:
                _buttonsHeld &= ~button;
                break;
            case MouseAction.Wheel or MouseAction.HorizontalWheel:
                StopResting();
                break;
        }
    }

    /// <summary>The pointer rests nowhere now: it has to move before it rests again.</summary>
    private void StopResting()
    {
        if (Interlocked.Exchange(ref _rest, null) is not null) _restTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// The pointer has rested long enough, on the clock's timer: in Dictionary Mode, over a
    /// reading app that is on, in front or not, the window's picture is read there, and a word
    /// there is looked up. Over the panel, nothing is.
    /// </summary>
    private void Rested()
    {
        try
        {
            if (Volatile.Read(ref _rest) is not { Rested: false } rest) return;
            var rested = _clock.GetUtcNow() - rest.Since;
            if (rested < RestTime - RestLeeway)
            {
                // The pointer came to rest again since this timer was set (or the clock was put back): it waits on.
                _restTimer.Change(rested < TimeSpan.Zero ? RestTime : RestTime - rested, Timeout.InfiniteTimeSpan);
                return;
            }
            if (Interlocked.CompareExchange(ref _rest, rest with { Rested = true }, rest) != rest) return;
            if (_settings.Switches.Now is not { DictionaryMode: true, Paused: false } || _panel.Holds(rest.Point)) return;
            if (_desktop.WindowAt(rest.Point) is not { } window || _processes.Of(window.ProcessId) is not { } app) return;
            var spot = SpotAt(window, app, rest.Point);
            var restedAt = Stopwatch.GetTimestamp();
            HandOver(() => StartAtAsync(spot, () => Task.Run(() => AskTitle(window.Window, app)), Trigger.DictionaryMode, restedAt));
        }
        catch (Exception e)
        {
            // A window that went away as it was asked about: that rest starts nothing.
            Log($"rest failed: {e.GetType().Name}: {e.Message}");
        }
    }

    /// <summary>The switches changed: the ways in turned off (or paused) let go of what they were waiting for.</summary>
    private void OnSwitchesChanged()
    {
        var now = _settings.Switches.Now;
        if (!now.DictionaryMode || now.Paused) StopResting();
        if (!now.DoubleClick || now.Paused) LetGo(Interlocked.Exchange(ref _firstClick, null));
    }

    /// <summary>A point in a reading app's window, its picture taken at once, beside the worker, and in Word its text asked there.</summary>
    private Spot SpotAt(DesktopWindow window, ReadingApp app, ScreenPoint point) =>
        new(window, app, point, Task.Run(() => TakePicture(window.Window, app.Name)),
            GivesItsText(app) ? Task.Run(() => AskText(window.Window, point, app.Name)) : null,
            _highlight.TextMoves);

    /// <summary>Whether a reading app gives its text through UI Automation: Word.</summary>
    private static bool GivesItsText(ReadingApp app) => app.ProgramFile.Equals("WINWORD.EXE", StringComparison.OrdinalIgnoreCase);

    /// <summary>The text of a reading app's document at a point, as its program gives it; null when it gives none there.</summary>
    private TextAtPoint? AskText(nint window, ScreenPoint point, string app)
    {
        var asking = Stopwatch.StartNew();
        try
        {
            var text = _desktop.DocumentTextAt(window, point);
            Log($"{app}: text asked at the press in {asking.ElapsedMilliseconds} ms{(text is null ? ": none there" : "")}");
            return text;
        }
        catch (Exception e)
        {
            Log($"{app}: no text: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>What is selected in a reading app's document at a point, as its program gives it; null when nothing is, or it gives none.</summary>
    private DocumentSelection? AskSelection(nint window, ScreenPoint point, string app)
    {
        var asking = Stopwatch.StartNew();
        try
        {
            var selection = _desktop.DocumentSelectionAt(window, point);
            Log($"{app}: selection asked at the press in {asking.ElapsedMilliseconds} ms: {(selection is null ? "none" : selection.HoldsPoint ? "clicked inside it" : "clicked outside it")}");
            return selection;
        }
        catch (Exception e)
        {
            Log($"{app}: no selection: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>A spot's picture is let go, once it is taken: no Lookup reads it.</summary>
    private void LetGo(Spot? spot)
    {
        if (spot is not null) HandOver(async () => (await spot.Picture)?.Dispose());
    }

    private void LetGo(FirstClick? first) => LetGo(first?.Spot);

    /// <summary>
    /// A press of a mouse button that is no Ctrl+click, on the hooks' thread. When the reader has
    /// turned double-click on, a plain click in a reading app that is on may be the first of a
    /// double-click: the window's picture is taken at once, before the reading app shows the
    /// word selected (its colour spoils the reading). A second plain click soon after, near
    /// enough, as Windows counts a double-click, starts the Lookup from that picture. The
    /// reading app gets both clicks all the same, and selects the word as usual.
    /// </summary>
    private void PressedAt(MouseEvent e)
    {
        var first = Interlocked.Exchange(ref _firstClick, null);
        var plain = _settings.Switches.Now is { DoubleClick: true, Paused: false }
            && e.Action == MouseAction.LeftDown && !_panel.Holds(e.Point) && !_desktop.AnyModifierDown();
        if (plain && first is not null && _desktop.IsDoubleClick(first.Click, e))
        {
            var spot = first.Spot;
            var clickedAt = Stopwatch.GetTimestamp();
            var title = Task.Run(() => AskTitle(spot.Window.Window, spot.App));
            HandOver(() => StartAtAsync(spot, () => title, Trigger.DoubleClick, clickedAt));
            return;
        }
        LetGo(first);
        if (plain && LookAtProcessAt(e.Point) is { } clicked && _processes.Of(clicked.ProcessId) is { } app)
        {
            // A click outside the panel closes it, and what it lit: nothing lit goes in the picture.
            _highlight.NewLookupComes();
            _firstClick = new FirstClick(SpotAt(clicked, app, e.Point), e);
        }
    }

    /// <summary>The title of the book or document in a reading app's window at a press; null when it gives none.</summary>
    private string? AskTitle(nint window, ReadingApp app)
    {
        var asking = Stopwatch.StartNew();
        var title = BookTitles.Of(_desktop, window, app);
        Log($"{app.Name}: title asked at the press in {asking.ElapsedMilliseconds} ms");
        return title;
    }

    /// <summary>The window under a point; a process not known yet, or not lately, is looked at off this thread.</summary>
    private DesktopWindow? LookAtProcessAt(ScreenPoint point)
    {
        if (_desktop.WindowAt(point) is not { } window) return null;
        LookAtProcess(window.ProcessId);
        return window;
    }

    /// <summary>Looks at a process off this thread, if it isn't known yet, or not lately.</summary>
    private void LookAtProcess(int processId)
    {
        if (_processes.NeedsLook(processId)) HandOver(() =>
        {
            _processes.Look(processId);
            return Task.CompletedTask;
        });
    }

    private void HandOver(Func<Task> work) => _work.Writer.TryWrite(work);

    /// <summary>The picture of a reading app's window at a press; null when Windows couldn't take one, and that click does nothing.</summary>
    private Taken? TakePicture(nint window, string app)
    {
        var taking = Stopwatch.StartNew();
        try
        {
            if (_desktop.PlaceOf(window) is not { } place || _desktop.PictureOf(window) is not { } drawn) return null;
            var stretch = drawn.Stretch;
            // The click, the words' boxes and the highlight all count in the screen's pixels.
            var picture = drawn.AsSeen();
            Log($"{app}: picture taken at the press in {taking.ElapsedMilliseconds} ms{(stretch == 1 ? "" : $", stretched ×{stretch:0.##}")}");
            return new Taken(picture, place);
        }
        catch (Exception e)
        {
            Log($"{app}: no picture: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>Waits until all the work handed over so far is done, and Dictionary Mode turned over by Ctrl twice (not the replies being read).</summary>
    public async Task WorkDoneAsync()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_work.Writer.TryWrite(() =>
        {
            done.SetResult();
            return Task.CompletedTask;
        })) done.SetResult();
        Task flips;
        lock (_flipsLock) flips = _flips;
        await Task.WhenAll(done.Task, flips);
    }

    private async Task WorkAsync()
    {
        await foreach (var work in _work.Reader.ReadAllAsync())
        {
            try
            {
                await work();
            }
            catch (Exception e)
            {
                // A window that went away mid-way, a picture Windows couldn't take: that click does nothing.
                Log($"failed: {e.GetType().Name}: {e.Message}");
            }
        }
    }

    /// <summary>
    /// Starts what a click or a rest at a spot asks for in the panel: the Lookup of the word
    /// there, or the Translation of the selection clicked (<see cref="TryStartAtAsync"/>). A
    /// Ctrl+click that starts nothing (on empty space, a picture) closes the panel, as any click
    /// outside it does.
    /// </summary>
    /// <param name="bookTitle">Asks the title of the book or document in the window, if it isn't asked yet; it gives null when the window gives none.</param>
    /// <param name="trigger">What started it, as the Lookup is saved with.</param>
    /// <param name="clickedAt">When the reader clicked (or the pointer rested), as <see cref="Stopwatch.GetTimestamp"/> counts.</param>
    /// <param name="selected">For a Ctrl+click, what the reader selected, as known at its press: a click on a selection of more than one word is its Translation.</param>
    private async Task StartAtAsync(Spot spot, Func<Task<string?>> bookTitle, Trigger trigger, long clickedAt, SelectedAtPress? selected = null)
    {
        var started = false;
        try
        {
            started = await TryStartAtAsync(spot, bookTitle, trigger, clickedAt, selected);
        }
        finally
        {
            if (!started && trigger == Trigger.CtrlClick) _panel.CloseIfOpen();
        }
    }

    /// <summary>
    /// Starts the Translation of the text in a box the reader dragged round it, holding Ctrl;
    /// a box with no text read in it gets one line in the panel. A box never starts a Lookup.
    /// Starting nothing, it closes the panel, as a Ctrl+click does.
    /// </summary>
    /// <param name="box">The box, on the screen.</param>
    private async Task StartBoxAsync(Spot spot, ScreenRect box, Func<Task<string?>> bookTitle, long clickedAt)
    {
        var started = false;
        try
        {
            started = await TryStartBoxAsync(spot, box, bookTitle, clickedAt);
        }
        finally
        {
            if (!started) _panel.CloseIfOpen();
        }
    }

    /// <summary>
    /// Reads the box's part of the window's picture taken at the press, as a click's (enlarged as
    /// its text height needs), joins its lines as printed, and starts its Translation; false when it starts none.
    /// </summary>
    private async Task<bool> TryStartBoxAsync(Spot spot, ScreenRect box, Func<Task<string?>> bookTitle, long clickedAt)
    {
        using var taken = await spot.Picture;
        var around = new TextBox(box.Left, box.Top, box.Right, box.Bottom);
        var clicked = new ClickedText(around, around, around);
        var text = "";
        if (taken is not null && box.Intersection(taken.Picture.Place) is { } area)
        {
            var timer = Stopwatch.StartNew();
            var picture = taken.Picture;
            var (scale, inkHeight) = TextRecognition.ScaleIn(picture, area, TextHeightIn(spot.Window));
            var lines = await _text.ReadBoxAsync(picture, area, scale);
            // A selection's colour behind some of the text, and the page's own round it, can make
            // text recognition misread the lines where the colours meet. The box is read again on
            // an even ground, and the reading with more words the spell checker knows is taken: an
            // even ground would lose light text on a dark part of the box (a picture's).
            var onEvenGround = await _text.ReadBoxAsync(picture, area, scale, evenGroundFor: inkHeight);
            var even = KnownWords(onEvenGround) > KnownWords(lines);
            if (even) lines = onEvenGround;
            NoteTextHeight(spot.Window, lines);
            text = PrintedText.Paragraphs(lines, _spelling is { } spelling ? spelling.Knows : null);
            Log($"{spot.App.Name}: read a box of {area.Width}×{area.Height} ×{scale}{(even ? " on an even ground" : "")} in {timer.ElapsedMilliseconds} ms, {lines.Count} lines, {text.Length} characters");
            // As wide as the column of text it is in, as for a selection.
            clicked = clicked with { Column = Widened(around, TextRecognition.AreaAround(picture, area.Middle, null).Column) };
        }
        if (!text.Any(PrintedText.IsLatinLetter)) return Show(new LineAsked(ExplainEvent.NoTextInBox), spot.Window, spot.App, clicked, clickedAt);
        return await TranslateAsync(spot, text, clicked, bookTitle, clickedAt);
    }

    /// <summary>
    /// How many words of two letters or more were read, the punctuation round each set aside,
    /// that the spell checker knows (without one, all of them): two words run together, or a
    /// word with letters missing, is none.
    /// </summary>
    private int KnownWords(IReadOnlyList<ReadLine> lines) => lines
        .SelectMany(line => line.Words)
        .Select(word => word.Text.AsSpan().Trim(NotLetters).ToString())
        .Count(word => word.Count(PrintedText.IsLatinLetter) >= 2 && _spelling?.Knows(word) != false);

    /// <summary>What is set aside round a word read, to ask the spell checker about it.</summary>
    private static readonly string NotLetters = "\"'‘’“”«»()[]{}.,;:!?-–—…*/";

    /// <summary>The word pointed at and its sentence, as read in a reading app's window, and where they are on the screen.</summary>
    /// <param name="Clicked">Where its word, sentence and column are on the screen.</param>
    /// <param name="Read">Where the words of its sentence are, to light up its Expression.</param>
    private sealed record Pointed(string Word, int WordStart, string Sentence, string Before, string After, ClickedText Clicked, SentenceAsRead Read);

    /// <summary>
    /// The Lookup at a spot, or the Translation of the selection clicked; false when it starts
    /// none. In Word, the word and its sentence are Word's own text, and so is its selection;
    /// where Word gives none (a picture), and in the other reading apps, they are read off the
    /// window's picture. A rest in Dictionary Mode starts none on the word of the last Lookup.
    /// </summary>
    private async Task<bool> TryStartAtAsync(Spot spot, Func<Task<string?>> bookTitle, Trigger trigger, long clickedAt, SelectedAtPress? selected)
    {
        var waiting = Stopwatch.StartNew();
        using var taken = await spot.Picture;
        Log($"{spot.App.Name}, {trigger}: waited {waiting.ElapsedMilliseconds} ms for the picture");
        Pointed? pointed;
        if (await TextAtAsync(spot) is { } text)
        {
            if (selected is not null && await SelectionClickedAsync(spot, selected) is { } selection)
            {
                if (SelectedText.IsMoreThanOneWord(selection.Text))
                    return await TranslateAsync(spot, SelectedText.FromWord(selection.Text), ClickedSelection(spot, selection.Places, taken), bookTitle, clickedAt);
                // Only a picture: the panel says its text can't be copied, and how to draw a box round it.
                if (IsOnlyPictures(selection.Text))
                    return Show(new LineAsked(ExplainEvent.CantBeCopied), spot.Window, spot.App, ClickedSelection(spot, selection.Places, taken), clickedAt);
            }
            pointed = FindInText(spot, text, taken);
        }
        else
        {
            pointed = await ReadPictureAsync(spot, taken, trigger);
            if (pointed is not null && taken is not null && selected is { SeenInWindow: true } && !GivesItsText(spot.App)
                && OnSelectionColour(spot, pointed, taken))
            {
                // On a selection: what it holds is taken as a copy would take it.
                if (await _copies.CopyAsync(spot.Window, spot.App.Name) is not { } copy) return false;
                // Refused, or only a picture: the panel says so, and how to draw a box round the text instead.
                if (copy.Text is not { } copied || copied.Trim().Length == 0)
                    return Show(new LineAsked(ExplainEvent.CantBeCopied), spot.Window, spot.App, pointed.Clicked, clickedAt);
                if (spot.App.IsKindle) copied = WithoutKindleCitation(spot, copied);
                // One word is a Lookup of the word under the point, as on a web page. So is a copy
                // without the word clicked: a selection elsewhere (on a page turned away from), and
                // the colour clicked the reader's own highlight.
                if (SelectedText.IsMoreThanOneWord(copied) && SelectedText.Holds(copied, pointed.Word))
                    return await TranslateAsync(spot, copied, pointed.Clicked, bookTitle, clickedAt);
            }
        }
        var word = pointed is null ? null : new WordOnScreen(spot.Window.Window, pointed.Clicked.Word, spot.TextMoves);
        if (trigger == Trigger.DictionaryMode)
        {
            if (word is not null && _lookedUpLast?.IsSameAs(word) == true) return false;
            // A rest on empty space or on another word: the last word may be looked up again after it.
            _lookedUpLast = null;
        }
        if (pointed is null || word is null) return false;

        var request = new ExplainRequest
        {
            Word = pointed.Word,
            WordStart = pointed.WordStart,
            Sentence = pointed.Sentence,
            Before = pointed.Before,
            After = pointed.After,
            Trigger = SavedAs(trigger),
            ReadingApp = new InReadingApp(spot.App.Name, await BookTitleAsync(spot.App, bookTitle())),
        };
        if (!request.IsValid || !StillStarts(trigger)) return false;
        if (!Show(new LookupAsked(request, pointed.Read), spot.Window, spot.App, pointed.Clicked, clickedAt)) return false;
        _lookedUpLast = word;
        return true;
    }

    /// <summary>
    /// A Kindle copy without its citation. The reading log gets the citation taken off, to show
    /// what one looks like, and never the book's text, as for every copy.
    /// </summary>
    private string WithoutKindleCitation(Spot spot, string copied)
    {
        var without = SelectedText.WithoutKindleCitation(copied);
        if (ReferenceEquals(without, copied)) Log($"{spot.App.Name}: no citation found in the copy");
        else Log($"{spot.App.Name}: citation taken off: \"{copied.ReplaceLineEndings("\n").TrimEnd()[without.Length..].Trim().ReplaceLineEndings("⏎")}\"");
        return without;
    }

    /// <summary>Whether the word clicked sits on a selection's colour, written in the reading log.</summary>
    private bool OnSelectionColour(Spot spot, Pointed pointed, Taken taken)
    {
        var on = SelectionColours.IsUnder(taken.Picture, pointed.Clicked.Word, pointed.Clicked.Column);
        Log($"{spot.App.Name}: a selection seen; \"{pointed.Word}\" {(on ? "is" : "isn't")} on a selection's colour");
        return on;
    }

    /// <summary>
    /// The selection a Ctrl+click is in, in a document whose program gives it (Word), when it
    /// does so in time; null when the click is on no selection.
    /// </summary>
    private async Task<DocumentSelection?> SelectionClickedAsync(Spot spot, SelectedAtPress selected)
    {
        if (selected.InDocument is null) return null;
        try
        {
            return await selected.InDocument.WaitAsync(TextWait) is { HoldsPoint: true } selection ? selection : null;
        }
        catch (TimeoutException)
        {
            Log($"{spot.App.Name}: no selection in time: a Lookup");
            return null;
        }
    }

    /// <summary>What Word gives for a picture while it is selected: the stand-in for an object. Not selected, it gives none.</summary>
    private const char PictureInWord = '\uFFFC';

    /// <summary>Whether Word's selection is pictures and no text.</summary>
    private static bool IsOnlyPictures(string selected) => selected.Contains(PictureInWord) && !selected.Any(char.IsLetterOrDigit);

    /// <summary>
    /// Where the selection clicked is: its places on the screen, as far as they are known, for
    /// the sentence the panel keeps clear of; the click's point for the word; and the column of
    /// text it is in, as read off the window's picture.
    /// </summary>
    private static ClickedText ClickedSelection(Spot spot, IReadOnlyList<ScreenRect> places, Taken? taken)
    {
        var point = new TextBox(spot.Point.X, spot.Point.Y, spot.Point.X, spot.Point.Y);
        var selection = Around(places) ?? point;
        var column = taken is null ? selection : Widened(selection, TextRecognition.AreaAround(taken.Picture, spot.Point, null).Column);
        return new ClickedText(column, selection, point);
    }

    /// <summary>Starts the Translation of text the reader selected in a reading app; false when it starts none.</summary>
    private async Task<bool> TranslateAsync(Spot spot, string text, ClickedText clicked, Func<Task<string?>> bookTitle, long clickedAt)
    {
        var title = await BookTitleAsync(spot.App, bookTitle());
        var request = new TranslateRequest { Text = text, PageTitle = title ?? "", ReadingApp = new InReadingApp(spot.App.Name, title) };
        Log($"{spot.App.Name}: a Translation of {text.Length} characters");
        return request.IsValid && Show(new TranslationAsked(request), spot.Window, spot.App, clicked, clickedAt);
    }

    /// <summary>The text of the document at a spot, when its reading app gives it there (Word) in time; null when it gives none.</summary>
    private async Task<TextAtPoint?> TextAtAsync(Spot spot)
    {
        if (spot.Text is null) return null;
        try
        {
            return await spot.Text.WaitAsync(TextWait);
        }
        catch (TimeoutException)
        {
            Log($"{spot.App.Name}: no text in time: the screen is read");
            return null;
        }
    }

    /// <summary>
    /// The word at a spot and its sentence in the document's own text there; null when the point
    /// is on no word of it (a space, a full stop, a number): nothing is looked up.
    /// </summary>
    /// <param name="taken">The window's picture, which says how wide the clicked column of text is; null when Windows gave none.</param>
    private Pointed? FindInText(Spot spot, TextAtPoint text, Taken? taken)
    {
        var found = ParagraphText.Find(text.Paragraph, text.At);
        Log($"{spot.App.Name}: word {found?.Word ?? "(none)"} in the document's own text");
        if (found is null || (taken?.WindowPlace ?? _desktop.PlaceOf(spot.Window.Window)) is not { } windowPlace) return null;
        var places = new DocumentSentencePlaces(found, text.Places);
        var pointBox = new TextBox(spot.Point.X, spot.Point.Y, spot.Point.X, spot.Point.Y);
        var wordBox = Around(places.PlacesOf(found.WordStart, found.Word.Length)) ?? pointBox;
        var sentenceBox = Around(places.PlacesOf(0, found.Sentence.Length)) ?? wordBox;
        var paragraph = Around(text.Places.PlacesOf(0, text.Paragraph.Length)) ?? sentenceBox;
        // As wide as the clicked column of text, as on the screen read, so a heading's column is the page's.
        var column = taken is null ? paragraph : Widened(paragraph, TextRecognition.AreaAround(taken.Picture, spot.Point, null).Column);
        return new Pointed(
            found.Word, found.WordStart, found.Sentence, found.Before, found.After, new ClickedText(column, sentenceBox, wordBox),
            new SentenceAsRead(places, windowPlace, spot.TextMoves));
    }

    /// <summary>The box around these places; null for none.</summary>
    private static TextBox? Around(IReadOnlyList<ScreenRect> places) =>
        places.Count == 0 ? null : TextBox.Around(places.Select(p => new TextBox(p.Left, p.Top, p.Right, p.Bottom)));

    /// <summary>A paragraph's box, as wide as the column of text it was clicked in.</summary>
    private static TextBox Widened(TextBox paragraph, ScreenRect column) =>
        paragraph with { Left = Math.Min(paragraph.Left, column.Left), Right = Math.Max(paragraph.Right, column.Right) };

    /// <summary>The text height last read in a window; null before any was read there.</summary>
    private double? TextHeightIn(DesktopWindow window) => _textHeights.TryGetValue(window.Window, out var height) ? height : null;

    /// <summary>The text height read in a window, for its next reading: the middle of its words' heights. None read, it stays as it was.</summary>
    private void NoteTextHeight(DesktopWindow window, IReadOnlyList<ReadLine> lines)
    {
        if (lines.SelectMany(line => line.Words).Select(word => word.Box.Height).Order().ToList() is { Count: > 0 } heights)
            _textHeights[window.Window] = heights[heights.Count / 2];
    }

    /// <summary>
    /// The word at a spot and its sentence, read off the window's picture; null when there is no
    /// word there (empty space, a picture), or Windows gave no picture.
    /// </summary>
    private async Task<Pointed?> ReadPictureAsync(Spot spot, Taken? taken, Trigger trigger)
    {
        if (taken is null) return null;
        var timer = Stopwatch.StartNew();
        var picture = taken.Picture;
        var (area, scale, textColumn) = TextRecognition.AreaAround(picture, spot.Point, TextHeightIn(spot.Window));
        var lines = await _text.ReadAsync(picture, area, scale);
        NoteTextHeight(spot.Window, lines);

        var found = PrintedText.Find(lines, spot.Point, _spelling is { } spelling ? spelling.Knows : null);
        Log($"{spot.App.Name}, {trigger}: read the text ×{scale} in {timer.ElapsedMilliseconds} ms, {lines.Count} lines, word {found?.Word ?? "(none)"}");
        if (found is null) return null;
        // The paragraph's column: as wide as the clicked column of text, which runs between the
        // page's gutters, so a short paragraph's column is the page's.
        var clicked = new ClickedText(Widened(found.Place.Paragraph, textColumn), found.Place.Sentence, found.Place.Word);
        return new Pointed(
            found.Word, found.WordStart, found.Sentence, found.Before, found.After, clicked,
            new SentenceAsRead(new PictureSentencePlaces(found.Place.SentenceWords), taken.WindowPlace, spot.TextMoves));
    }

    /// <summary>The title of the book or document a Lookup was in, as soon as its reading app gives it; null when it gives none in time.</summary>
    private async Task<string?> BookTitleAsync(ReadingApp app, Task<string?> bookTitle)
    {
        try
        {
            var title = await bookTitle.WaitAsync(TitleWait);
            Log($"{app.Name}: title {title ?? "(none: General)"}");
            return title;
        }
        catch (Exception e)
        {
            Log($"{app.Name}: no title: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Whether a Lookup read for a trigger may still start: the reader may have paused the app,
    /// or turned the trigger off, since. A Ctrl+click's Lookup starts, and says so when paused.
    /// </summary>
    private bool StillStarts(Trigger trigger) => trigger == Trigger.CtrlClick || _settings.Switches.Now switch
    {
        { Paused: true } => false,
        var now => trigger == Trigger.DictionaryMode ? now.DictionaryMode : now.DoubleClick,
    };

    /// <summary>
    /// Opens the panel for a Lookup or a Translation, in place of what it showed, and shows its
    /// reply as it comes; false when its window is gone, or its reading app was turned off since
    /// the click.
    /// </summary>
    private bool Show(Asked asked, DesktopWindow window, ReadingApp app, ClickedText clicked, long clickedAt)
    {
        if (IsTurnedOff(app) || _desktop.PlaceOf(window.Window) is not { } place) return false;
        Shown shown;
        Shown? replaced;
        lock (_shownLock)
        {
            replaced = _shown;
            _shown = shown = new Shown(++_lastId, asked, window, app, clicked, new CancellationTokenSource());
        }
        replaced?.Reading.Cancel();
        var why = WhyNothingStarts();
        IAsyncEnumerable<ExplainEvent> reply;
        switch (asked)
        {
            case LookupAsked lookup:
                _highlight.Opens(shown.Id, window, lookup.Read);
                _panel.Open(shown.Id, lookup.Request.Word, lookup.Request.Sentence, clickedAt, window, place, clicked);
                reply = why is not null ? ExplainEvent.NoticeReply(why) : _lookups.ExplainAsync(lookup.Request, shown.Reading.Token);
                break;
            case TranslationAsked translation:
                // A Translation lights nothing up.
                _highlight.NewLookupComes();
                _panel.OpenTranslation(shown.Id, clickedAt, window, place, clicked);
                reply = why is not null ? ExplainEvent.NoticeReply(why) : _lookups.TranslateAsync(translation.Request, shown.Reading.Token);
                break;
            case LineAsked line:
                // Where a Translation would show, with nothing lit up.
                _highlight.NewLookupComes();
                _panel.OpenTranslation(shown.Id, clickedAt, window, place, clicked);
                Log($"{app.Name}: the line {line.Kind}");
                reply = ExplainEvent.NoticeReply(why ?? line.Kind);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(asked));
        }
        _ = RelayAsync(shown, "reply", null, reply);
        return true;
    }

    /// <summary>
    /// Why no model call may start now, as for the extension's requests: the app is paused (the
    /// reader may have paused it since the click, or since the panel opened, before a link).
    /// </summary>
    private string? WhyNothingStarts() => _settings.Switches.Paused ? ExplainEvent.Paused : null;

    /// <summary>Whether a reading app is turned off now: as for a site turned off, no model call starts in it.</summary>
    private bool IsTurnedOff(ReadingApp app) => _settings.ReadingApps.ReadingAppOf(app.ProgramFile) is null;

    /// <summary>Sends the panel each event of a reply, as long as its Lookup is on show.</summary>
    /// <param name="what">For a link's reply, which link: "more" or "another-meaning".</param>
    private async Task RelayAsync(Shown shown, string type, string? what, IAsyncEnumerable<ExplainEvent> reply)
    {
        try
        {
            await foreach (var e in reply.WithCancellation(shown.Reading.Token))
                if (!_panel.SendAbout(shown.Id, new { type, id = shown.Id, what, @event = e })) return;
        }
        catch (OperationCanceledException)
        {
            // The panel closed, or another Lookup took its place: the work itself goes on.
        }
    }

    /// <summary>
    /// The panel closed: its Lookup's reply is no longer read (the Lookup itself goes on, and
    /// is saved). Maybe on the hooks' thread, so what stopping the reading sets off runs elsewhere.
    /// </summary>
    private void OnPanelClosed(int id)
    {
        Shown? closed;
        lock (_shownLock)
        {
            if (_shown?.Id != id) return;
            closed = _shown;
            _shown = null;
        }
        _highlight.Closes(id);
        ThreadPool.QueueUserWorkItem(_ => closed.Reading.Cancel());
    }

    /// <summary>What the reader did in the panel.</summary>
    private void OnPanelMessage(string message)
    {
        PanelMessage? said;
        try
        {
            said = JsonSerializer.Deserialize<PanelMessage>(message, Json);
        }
        catch (JsonException)
        {
            return;
        }
        Shown? shown;
        lock (_shownLock) shown = _shown;
        if (said is null || shown is null || said.Id != shown.Id) return;

        switch (said.Type)
        {
            case "size":
                _panel.Sized(shown.Id, said.Width, said.Height, said.Left, said.Top);
                break;
            case "close":
                _panel.Close(shown.Id);
                break;
            case "drag":
                _panel.DragMayStart(shown.Id);
                break;
            case "retry":
                Show(shown.Asked, shown.Window, shown.App, shown.Clicked, Stopwatch.GetTimestamp());
                break;
            // A link of a reading app turned off since does nothing: its panel is closing.
            case "more" or "another-meaning" when said.LookupId is { } lookupId && !IsTurnedOff(shown.App):
                var reply = WhyNothingStarts() is { } why ? ExplainEvent.NoticeReply(why)
                    : said.Type == "more" ? _lookups.MoreAsync(lookupId, shown.Reading.Token)
                    : _lookups.AnotherMeaningAsync(lookupId, shown.Reading.Token);
                _ = RelayAsync(shown, "link-reply", said.Type, reply ?? ExplainEvent.NoticeReply(ExplainEvent.Failed));
                break;
            case "light-up" when said.Spans is { } spans && shown.Asked is LookupAsked { Read: var read }:
                // Where Word's words are is asked of Word: on the worker, never on the panel's thread, which has windows.
                if (read.Places.AsksTheReadingApp) HandOver(() =>
                {
                    _highlight.LightUp(shown.Id, spans);
                    return Task.CompletedTask;
                });
                else _highlight.LightUp(shown.Id, spans);
                break;
            // "Turn off in this program": its reading app is turned off for this PC, which closes the panel.
            case "turn-off":
                _settings.ReadingApps.Switch(shown.App.ProgramFile, on: false);
                break;
            case "timing" when new TimingReport(said.LookupId, said.FirstWordsMs, said.FirstViewMs) is { IsValid: true } timing:
                _notebook.RecordTiming(timing.LookupId!.Value, timing.FirstWordsMs!.Value, timing.FirstViewMs!.Value);
                Log($"first words {timing.FirstWordsMs} ms, whole {timing.FirstViewMs} ms");
                break;
        }
    }

    /// <summary>
    /// A reading app was turned off or on, in the panel or in the main window: a panel showing a
    /// Lookup of a reading app now off closes, as its later Ctrl+clicks are the app's own.
    /// </summary>
    private void OnReadingAppsChanged()
    {
        Shown? shown;
        lock (_shownLock) shown = _shown;
        if (shown is not null && IsTurnedOff(shown.App)) _panel.Close(shown.Id);
    }

    /// <summary>A message from the panel's page.</summary>
    /// <param name="Spans">What to light up of the sentence, as [start, length] each.</param>
    private sealed record PanelMessage(
        string? Type, int Id, Guid? LookupId, int? FirstWordsMs, int? FirstViewMs, double? Width, double? Height, double? Left, double? Top,
        int[][]? Spans);

    private void Log(string line)
    {
        if (_logFile is null) return;
        try
        {
            File.AppendAllText(_logFile, $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Only the hands-on test reads it.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _desktop.StopHooks();
        _desktop.PanelMessage -= OnPanelMessage;
        _settings.ReadingApps.Changed -= OnReadingAppsChanged;
        _settings.Switches.Changed -= OnSwitchesChanged;
        await _restTimer.DisposeAsync();
        // A first click's picture that no second click came for.
        LetGo(Interlocked.Exchange(ref _firstClick, null));
        _work.Writer.TryComplete();
        await _worker;
        // Every Lookup shown before this one stopped being read when the next took its place, or the panel closed.
        lock (_shownLock) _shown?.Reading.Cancel();
    }
}
