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
/// and shows the Lookup in the panel window while the Meaning Engine writes it. Everything
/// else reaches the programs as it would without the dictionary.
/// </summary>
/// <remarks>
/// The hooks' thread only decides and hands work over: the text recognition and finding out
/// what a process is are done on a worker of their own, one at a time; a press's picture is
/// taken beside it at once; and a Lookup's reply comes on yet another thread, so a new click is
/// never kept waiting by an answer.
/// </remarks>
public sealed class ReadingAppLookups : IHookListener, IAsyncDisposable
{
    private const int VkControl = 0x11, VkLeftControl = 0xA2, VkRightControl = 0xA3;

    /// <summary>How often a moving pointer may hand over a look at the process under it.</summary>
    private const long LookEveryMs = 100;

    /// <summary>The trigger a Ctrl+click is saved with, as on web pages.</summary>
    private const string CtrlClick = "ctrl-click";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IDesktop _desktop;
    private readonly ReadingApps _apps;
    private readonly TextRecognition _text;
    private readonly Spelling? _spelling;
    private readonly LookupRunner _lookups;
    private readonly ReaderSettings _settings;
    private readonly Notebook _notebook;
    private readonly string? _logFile;
    private readonly Channel<Func<Task>> _work = Channel.CreateUnbounded<Func<Task>>(new() { SingleReader = true });
    private readonly Task _worker;

    // The hooks' thread's own: read and written there only.
    private bool _ctrlDown;
    private Press? _press;
    private long? _lookedAt;

    /// <summary>The text height last read in each window, which says how much its text is enlarged next time.</summary>
    private readonly Dictionary<nint, double> _textHeights = [];

    /// <summary>The Lookup in the panel, and the reading of its reply; null while the panel is closed.</summary>
    private Shown? _shown;
    private readonly Lock _shownLock = new();
    private int _lastId;

    /// <param name="spelling">Windows' spell checker, which mends misread words; null when Windows has none.</param>
    /// <param name="logFile">Where the times of each Lookup are written, for the hands-on test; null for nowhere.</param>
    public ReadingAppLookups(
        IDesktop desktop, ReadingApps apps, TextRecognition text, Spelling? spelling, LookupRunner lookups, ReaderSettings settings,
        Notebook notebook, string? logFile)
    {
        _desktop = desktop;
        _apps = apps;
        _text = text;
        _spelling = spelling;
        _lookups = lookups;
        _settings = settings;
        _notebook = notebook;
        _logFile = logFile;
        _worker = Task.Run(WorkAsync);
        _desktop.PanelMessage += OnPanelMessage;
        try
        {
            _desktop.StartHooks(this);
        }
        catch
        {
            _desktop.PanelMessage -= OnPanelMessage;
            _work.Writer.TryComplete();
            throw;
        }
    }

    /// <summary>A swallowed press of Ctrl with the left button, waiting for its release.</summary>
    /// <param name="Picture">The window's picture, taken at the press.</param>
    private sealed record Press(DesktopWindow Window, string App, ScreenPoint Point, Task<ScreenPicture?> Picture);

    /// <summary>A Lookup on show in the panel.</summary>
    /// <param name="Reading">Stops reading its replies (the Lookup itself goes on, and is saved).</param>
    private sealed record Shown(int Id, ExplainRequest Request, nint Window, long ClickedAt, CancellationTokenSource Reading);

    public HookAnswer OnKey(KeyEvent e)
    {
        if (e.Key is VkControl or VkLeftControl or VkRightControl) _ctrlDown = e.Down;
        return HookAnswer.LetThrough;
    }

    public HookAnswer OnMouse(MouseEvent e)
    {
        switch (e.Action)
        {
            case MouseAction.Move:
                if (_lookedAt is not { } lookedAt || Environment.TickCount64 - lookedAt >= LookEveryMs)
                {
                    _lookedAt = Environment.TickCount64;
                    LookAtProcessAt(e.Point);
                }
                return HookAnswer.LetThrough;

            case MouseAction.LeftDown:
                var window = LookAtProcessAt(e.Point);
                if (!_ctrlDown || _settings.Switches.Paused || window is null || _apps.Of(window.Value.ProcessId) is not { } app)
                    return HookAnswer.LetThrough;
                // A press whose release never came: its picture is let go.
                if (_press is { } unreleased) HandOver(async () => (await unreleased.Picture)?.Dispose());
                // Taken at once, beside the worker: a reading still under way for an earlier Lookup doesn't hold it up.
                _press = new Press(window.Value, app, e.Point, Task.Run(() => TakePicture(window.Value.Window, app)));
                return HookAnswer.Swallow;

            case MouseAction.LeftUp when _press is { } press:
                // The release of a swallowed press is swallowed too, with Ctrl still down or not.
                _press = null;
                var clickedAt = Stopwatch.GetTimestamp();
                HandOver(() => LookUpAsync(press, clickedAt));
                return HookAnswer.Swallow;

            default:
                return HookAnswer.LetThrough;
        }
    }

    /// <summary>The window under a point; a process not known yet, or not lately, is looked at off this thread.</summary>
    private DesktopWindow? LookAtProcessAt(ScreenPoint point)
    {
        if (_desktop.WindowAt(point) is not { } window) return null;
        if (_apps.NeedsLook(window.ProcessId)) HandOver(() =>
        {
            _apps.Look(window.ProcessId);
            return Task.CompletedTask;
        });
        return window;
    }

    private void HandOver(Func<Task> work) => _work.Writer.TryWrite(work);

    /// <summary>The picture of a reading app's window at a press; null when Windows couldn't take one, and that click does nothing.</summary>
    private ScreenPicture? TakePicture(nint window, string app)
    {
        var taking = Stopwatch.StartNew();
        try
        {
            var picture = _desktop.PictureOf(window);
            Log($"{app}: picture taken at the press in {taking.ElapsedMilliseconds} ms");
            return picture;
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
    /// Lookup in the panel. A press on no word (empty space, a picture) does nothing.
    /// </summary>
    private async Task LookUpAsync(Press press, long clickedAt)
    {
        var timer = Stopwatch.StartNew();
        using var picture = await press.Picture;
        if (picture is null) return;
        var pictureMs = timer.ElapsedMilliseconds;

        var scale = TextRecognition.ScaleFor(_textHeights.TryGetValue(press.Window.Window, out var height) ? height : null);
        var area = TextRecognition.AreaAround(picture, press.Point, scale);
        var lines = await _text.ReadAsync(picture, area, scale);
        var readMs = timer.ElapsedMilliseconds - pictureMs;
        if (lines.SelectMany(line => line.Words).Select(word => word.Box.Height).Order().ToList() is { Count: > 0 } heights)
            _textHeights[press.Window.Window] = heights[heights.Count / 2];

        var found = PrintedText.Find(lines, press.Point, _spelling is { } spelling ? spelling.Knows : null);
        Log($"{press.App}: waited {pictureMs} ms for the picture after the release, read the text ×{scale} in {readMs} ms, {lines.Count} lines, word {found?.Word ?? "(none)"}");
        if (found is null) return;

        var request = new ExplainRequest
        {
            Word = found.Word,
            WordStart = found.WordStart,
            Sentence = found.Sentence,
            Before = found.Before,
            After = found.After,
            Trigger = CtrlClick,
            ReadingApp = new InReadingApp(press.App),
        };
        if (!request.IsValid) return;
        Show(request, press.Window.Window, clickedAt);
    }

    /// <summary>Opens the panel for a Lookup, in place of what it showed, and shows its reply as it comes.</summary>
    private void Show(ExplainRequest request, nint window, long clickedAt)
    {
        if (_desktop.PlaceOf(window) is not { } place) return;
        Shown shown;
        lock (_shownLock)
        {
            _shown?.Reading.Cancel();
            _shown = shown = new Shown(++_lastId, request, window, clickedAt, new CancellationTokenSource());
        }
        var choices = _settings.Choices.Now;
        Send(new
        {
            type = "open",
            id = shown.Id,
            word = request.Word,
            language = choices.ExplanationLanguage,
            textSize = choices.TextSize,
            look = _desktop.AppsAreDark ? "dark" : "light",
            sinceClickMs = (int)Stopwatch.GetElapsedTime(clickedAt).TotalMilliseconds,
        });
        _desktop.ShowPanel(place);
        _ = RelayAsync(shown, "reply", null, WhyNothingStarts() is { } why
            ? ExplainEvent.NoticeReply(why)
            : _lookups.ExplainAsync(request, shown.Reading.Token));
    }

    /// <summary>
    /// Why no model call may start now, as for the extension's requests: the app is paused (the
    /// reader may have paused it since the click, or since the panel opened, before a link).
    /// </summary>
    private string? WhyNothingStarts() => _settings.Switches.Paused ? ExplainEvent.Paused : null;

    /// <summary>Sends the panel each event of a reply, as long as its Lookup is on show.</summary>
    /// <param name="what">For a link's reply, which link: "more" or "another-meaning".</param>
    private async Task RelayAsync(Shown shown, string type, string? what, IAsyncEnumerable<ExplainEvent> reply)
    {
        try
        {
            await foreach (var e in reply.WithCancellation(shown.Reading.Token))
            {
                if (!IsShown(shown)) return;
                Send(new { type, id = shown.Id, what, @event = e });
            }
        }
        catch (OperationCanceledException)
        {
            // The panel closed, or another Lookup took its place: the work itself goes on.
        }
    }

    private bool IsShown(Shown shown)
    {
        lock (_shownLock) return _shown == shown;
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
            case "close":
                lock (_shownLock)
                {
                    if (_shown != shown) return;
                    _shown = null;
                }
                shown.Reading.Cancel();
                _desktop.HidePanel();
                break;
            case "retry":
                Show(shown.Request, shown.Window, Stopwatch.GetTimestamp());
                break;
            case "more" or "another-meaning" when said.LookupId is { } lookupId:
                var reply = WhyNothingStarts() is { } why ? ExplainEvent.NoticeReply(why)
                    : said.Type == "more" ? _lookups.MoreAsync(lookupId, shown.Reading.Token)
                    : _lookups.AnotherMeaningAsync(lookupId, shown.Reading.Token);
                _ = RelayAsync(shown, "link-reply", said.Type, reply ?? ExplainEvent.NoticeReply(ExplainEvent.Failed));
                break;
            case "timing" when new TimingReport(said.LookupId, said.FirstWordsMs, said.FirstViewMs) is { IsValid: true } timing:
                _notebook.RecordTiming(timing.LookupId!.Value, timing.FirstWordsMs!.Value, timing.FirstViewMs!.Value);
                Log($"first words {timing.FirstWordsMs} ms, whole {timing.FirstViewMs} ms");
                break;
        }
    }

    /// <summary>A message from the panel's page.</summary>
    private sealed record PanelMessage(string? Type, int Id, Guid? LookupId, int? FirstWordsMs, int? FirstViewMs);

    private void Send(object message) => _desktop.SendToPanel(JsonSerializer.Serialize(message, Json));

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
        _work.Writer.TryComplete();
        await _worker;
        // Every Lookup shown before this one stopped being read when the next took its place, or the panel closed.
        lock (_shownLock) _shown?.Reading.Cancel();
    }
}
