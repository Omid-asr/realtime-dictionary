using System.Diagnostics;
using System.Text.Json;
using System.Threading.Channels;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Lookups in the Windows reading apps: hears the mouse and the keyboard through the
/// desktop's hooks, swallows a Ctrl+click over a reading app (its press and its release, so
/// the app never sees it), reads the word and its sentence off a picture of the app's window,
/// and shows the Lookup in the panel window while the Meaning Engine writes it, its Expression
/// lit up over the words it was read from. Everything else reaches the programs as it would
/// without the dictionary.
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

    /// <summary>Space and the down arrow, and between them Page Up, Page Down, End, Home and the other arrows: the keys that scroll the text or turn its page.</summary>
    private const int VkSpace = 0x20, VkDown = 0x28;

    /// <summary>How often a moving pointer may hand over a look at the process under it.</summary>
    private const long LookEveryMs = 100;

    /// <summary>The trigger a Ctrl+click is saved with, as on web pages.</summary>
    private const string CtrlClick = "ctrl-click";

    /// <summary>
    /// How long a Lookup waits for its reading app to name its book once its word is read. The
    /// title is asked at the press, so it is nearly always there by then; a reading app that
    /// doesn't answer in time gives no title, and the Lookup goes to General.
    /// </summary>
    private static readonly TimeSpan TitleWait = TimeSpan.FromSeconds(2);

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
    private readonly Channel<Func<Task>> _work = Channel.CreateUnbounded<Func<Task>>(new() { SingleReader = true });
    private readonly Task _worker;

    // The hooks' thread's own: read and written there only.
    private Press? _press;
    private long? _lookedAt;

    /// <summary>The text height last read in each window, which says how much its text is enlarged next time (the first time, its ink says).</summary>
    private readonly Dictionary<nint, double> _textHeights = [];

    /// <summary>The Lookup in the panel, and the reading of its reply; null while the panel is closed.</summary>
    private Shown? _shown;
    private readonly Lock _shownLock = new();
    private int _lastId;

    /// <param name="spelling">Windows' spell checker, which mends misread words; null when Windows has none.</param>
    /// <param name="logFile">Where the times of each Lookup are written, for the hands-on test; null for nowhere.</param>
    public ReadingAppLookups(
        IDesktop desktop, ReadingAppProcesses processes, TextRecognition text, Spelling? spelling, LookupRunner lookups, ReaderSettings settings,
        Notebook notebook, string? logFile)
    {
        _desktop = desktop;
        _processes = processes;
        _text = text;
        _spelling = spelling;
        _lookups = lookups;
        _settings = settings;
        _notebook = notebook;
        _logFile = logFile;
        _panel = new ReadingPanel(desktop, settings, OnPanelClosed, HandOver);
        _highlight = new ReadingHighlight(desktop);
        _worker = Task.Run(WorkAsync);
        _desktop.PanelMessage += OnPanelMessage;
        _settings.ReadingApps.Changed += OnReadingAppsChanged;
        try
        {
            _desktop.StartHooks(this);
        }
        catch
        {
            _desktop.PanelMessage -= OnPanelMessage;
            _settings.ReadingApps.Changed -= OnReadingAppsChanged;
            _work.Writer.TryComplete();
            throw;
        }
    }

    /// <summary>A swallowed press of Ctrl with the left button, waiting for its release.</summary>
    /// <param name="Picture">The window's picture, taken at the press.</param>
    /// <param name="BookTitle">The title of the book or document in the window, asked at the press; null when it gives none.</param>
    /// <param name="TextMoves">How many times the text had moved by the press (<see cref="ReadingHighlight.TextMoves"/>).</param>
    private sealed record Press(DesktopWindow Window, ReadingApp App, ScreenPoint Point, Task<Taken?> Picture, Task<string?> BookTitle, long TextMoves);

    /// <summary>A window's picture, and where the window stood as it was taken.</summary>
    private sealed record Taken(ScreenPicture Picture, ScreenRect WindowPlace) : IDisposable
    {
        public void Dispose() => Picture.Dispose();
    }

    /// <summary>A Lookup on show in the panel.</summary>
    /// <param name="Window">The reading app's window it was read in.</param>
    /// <param name="App">The reading app it was read in.</param>
    /// <param name="Clicked">Where its word, sentence and column are on the screen.</param>
    /// <param name="Read">Its sentence as it was read, to light up its Expression.</param>
    /// <param name="Reading">Stops reading its replies (the Lookup itself goes on, and is saved).</param>
    private sealed record Shown(
        int Id, ExplainRequest Request, DesktopWindow Window, ReadingApp App, ClickedText Clicked, SentenceAsRead Read,
        CancellationTokenSource Reading);

    /// <summary>
    /// A key, on the hooks' thread. The keys that scroll the text or turn its page (the arrows,
    /// Page Up, Page Down, Home, End and Space) move the text of the window in front.
    /// </summary>
    public HookAnswer OnKey(KeyEvent e)
    {
        if (e.Down && e.Key is >= VkSpace and <= VkDown) _highlight.TextMayMoveIn(_desktop.WindowInFront());
        return _panel.OnKey(e);
    }

    public void OnWindow(WindowEvent e)
    {
        if (e.Change == WindowChange.Moved) _highlight.WindowMayHaveMoved(e.Window.Window);
        _panel.OnWindow(e);
    }

    public HookAnswer OnMouse(MouseEvent e)
    {
        switch (e.Action)
        {
            case MouseAction.Move when _lookedAt is not { } lookedAt || Environment.TickCount64 - lookedAt >= LookEveryMs:
                _lookedAt = Environment.TickCount64;
                LookAtProcessAt(e.Point);
                break;

            // A Ctrl+click in a reading app: its Lookup takes the panel's place, or, on no word, closes it.
            // A press on the panel is the panel's, with Ctrl held or not: its page has it, and may drag the panel by it.
            case MouseAction.LeftDown when !_panel.Holds(e.Point) && CtrlClickAt(e.Point) is { } press:
                // A press whose release never came: its picture is let go.
                if (_press is { } unreleased) HandOver(async () => (await unreleased.Picture)?.Dispose());
                _press = press;
                return HookAnswer.Swallow;

            // The wheel scrolls the window under the pointer, in front or not; over the panel, the panel's own text.
            case MouseAction.Wheel or MouseAction.HorizontalWheel when !_panel.Holds(e.Point):
                _highlight.TextMayMoveIn(_desktop.WindowAt(e.Point));
                break;

            case MouseAction.LeftUp when _press is { } press:
                // The release of a swallowed press is swallowed too, with Ctrl still down or not.
                _press = null;
                var clickedAt = Stopwatch.GetTimestamp();
                HandOver(() => LookUpAsync(press, clickedAt));
                return HookAnswer.Swallow;
        }
        // All else is the panel's to hear, and reaches the programs as it would without the dictionary.
        _panel.OnMouse(e);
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
        // What is lit goes before the picture is taken, which is taken at once, beside the worker: a reading still under way for an earlier Lookup doesn't hold it up.
        _highlight.NewLookupComes();
        return new Press(
            clicked, app, point, Task.Run(() => TakePicture(clicked.Window, app.Name)), Task.Run(() => AskTitle(clicked.Window, app)),
            _highlight.TextMoves);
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
        if (_processes.NeedsLook(window.ProcessId)) HandOver(() =>
        {
            _processes.Look(window.ProcessId);
            return Task.CompletedTask;
        });
        return window;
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

    /// <summary>Waits until all the work handed over so far is done (not the replies being read).</summary>
    public Task WorkDoneAsync()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_work.Writer.TryWrite(() =>
        {
            done.SetResult();
            return Task.CompletedTask;
        })) done.SetResult();
        return done.Task;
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
    /// Reads the word at the press and its sentence off the window's picture, and starts its
    /// Lookup in the panel. A press on no word (empty space, a picture) starts nothing, and
    /// closes the panel, as any click outside it does.
    /// </summary>
    private async Task LookUpAsync(Press press, long clickedAt)
    {
        var started = false;
        try
        {
            started = await TryLookUpAsync(press, clickedAt);
        }
        finally
        {
            if (!started) _panel.CloseIfOpen();
        }
    }

    /// <summary>The Lookup of a press; false when it starts none.</summary>
    private async Task<bool> TryLookUpAsync(Press press, long clickedAt)
    {
        var timer = Stopwatch.StartNew();
        using var taken = await press.Picture;
        if (taken is null) return false;
        var picture = taken.Picture;
        var pictureMs = timer.ElapsedMilliseconds;

        var (area, scale, textColumn) = TextRecognition.AreaAround(
            picture, press.Point, _textHeights.TryGetValue(press.Window.Window, out var height) ? height : null);
        var lines = await _text.ReadAsync(picture, area, scale);
        var readMs = timer.ElapsedMilliseconds - pictureMs;
        if (lines.SelectMany(line => line.Words).Select(word => word.Box.Height).Order().ToList() is { Count: > 0 } heights)
            _textHeights[press.Window.Window] = heights[heights.Count / 2];

        var found = PrintedText.Find(lines, press.Point, _spelling is { } spelling ? spelling.Knows : null);
        Log($"{press.App.Name}: waited {pictureMs} ms for the picture after the release, read the text ×{scale} in {readMs} ms, {lines.Count} lines, word {found?.Word ?? "(none)"}");
        if (found is null) return false;

        var request = new ExplainRequest
        {
            Word = found.Word,
            WordStart = found.WordStart,
            Sentence = found.Sentence,
            Before = found.Before,
            After = found.After,
            Trigger = CtrlClick,
            ReadingApp = new InReadingApp(press.App.Name, await BookTitleAsync(press)),
        };
        if (!request.IsValid) return false;
        // The paragraph's column: as wide as the clicked column of text, which runs between the
        // page's gutters, so a short paragraph's column is the page's.
        var paragraph = found.Place.Paragraph;
        var column = paragraph with { Left = Math.Min(paragraph.Left, textColumn.Left), Right = Math.Max(paragraph.Right, textColumn.Right) };
        var clicked = new ClickedText(column, found.Place.Sentence, found.Place.Word);
        return Show(
            request, press.Window, press.App, clicked, new SentenceAsRead(found.Place.SentenceWords, taken.WindowPlace, press.TextMoves),
            clickedAt);
    }

    /// <summary>The title of the book or document a press was in, as soon as its reading app gives it; null when it gives none in time.</summary>
    private async Task<string?> BookTitleAsync(Press press)
    {
        try
        {
            var title = await press.BookTitle.WaitAsync(TitleWait);
            Log($"{press.App.Name}: title {title ?? "(none: General)"}");
            return title;
        }
        catch (Exception e)
        {
            Log($"{press.App.Name}: no title: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Opens the panel for a Lookup, in place of what it showed, and shows its reply as it comes;
    /// false when its window is gone, or its reading app was turned off since the click.
    /// </summary>
    private bool Show(ExplainRequest request, DesktopWindow window, ReadingApp app, ClickedText clicked, SentenceAsRead read, long clickedAt)
    {
        if (IsTurnedOff(app) || _desktop.PlaceOf(window.Window) is not { } place) return false;
        Shown shown;
        Shown? replaced;
        lock (_shownLock)
        {
            replaced = _shown;
            _shown = shown = new Shown(++_lastId, request, window, app, clicked, read, new CancellationTokenSource());
        }
        replaced?.Reading.Cancel();
        _highlight.Opens(shown.Id, window, read);
        _panel.Open(shown.Id, request.Word, request.Sentence, clickedAt, window, place, clicked);
        _ = RelayAsync(shown, "reply", null, WhyNothingStarts() is { } why
            ? ExplainEvent.NoticeReply(why)
            : _lookups.ExplainAsync(request, shown.Reading.Token));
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
                Show(shown.Request, shown.Window, shown.App, shown.Clicked, shown.Read, Stopwatch.GetTimestamp());
                break;
            // A link of a reading app turned off since does nothing: its panel is closing.
            case "more" or "another-meaning" when said.LookupId is { } lookupId && !IsTurnedOff(shown.App):
                var reply = WhyNothingStarts() is { } why ? ExplainEvent.NoticeReply(why)
                    : said.Type == "more" ? _lookups.MoreAsync(lookupId, shown.Reading.Token)
                    : _lookups.AnotherMeaningAsync(lookupId, shown.Reading.Token);
                _ = RelayAsync(shown, "link-reply", said.Type, reply ?? ExplainEvent.NoticeReply(ExplainEvent.Failed));
                break;
            case "light-up" when said.Spans is { } spans:
                _highlight.LightUp(shown.Id, spans);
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
        _work.Writer.TryComplete();
        await _worker;
        // Every Lookup shown before this one stopped being read when the next took its place, or the panel closed.
        lock (_shownLock) _shown?.Reading.Cancel();
    }
}
