namespace RealtimeDictionary.ReadingSide;

/// <summary>A sentence as it was read off a reading app's window: where its words stood, where the window stood, and how many times the text had moved by then.</summary>
/// <param name="OnScreen">Where each word of the sentence stood on the screen.</param>
/// <param name="WindowPlace">Where the window stood as its picture was taken.</param>
/// <param name="TextMoves">What <see cref="ReadingHighlight.TextMoves"/> was at the press.</param>
internal sealed record SentenceAsRead(SentenceOnScreen OnScreen, ScreenRect WindowPlace, long TextMoves);

/// <summary>
/// The Expression's words lit up over the reading app while the panel shows its Lookup, as a
/// page lights them up: over the boxes of the words read off the screen, so a split Expression
/// lights up in parts. The panel's page says what to light, as it does on a page (explanation.js:
/// the HIGHLIGHT line's places, none after a notice or as another meaning starts); this says
/// where, and takes it away as soon as the text under it may have moved: the wheel over its
/// window, the keys that scroll and turn pages while its window is in front, its window moving
/// or changing size, the panel closing, and a new Ctrl+click. Once the text has moved, nothing
/// more is lit for that Lookup: the words are no longer where they were read.
/// </summary>
/// <remarks>
/// The hooks' thread tells it of every wheel and key, and it answers at once: what is lit is
/// kept under a lock held only for a moment, and what the desktop is asked to do never waits.
/// </remarks>
internal sealed class ReadingHighlight(IDesktop desktop)
{
    /// <summary>The most stretches of the sentence a page may ask to light at once: an Expression has a few.</summary>
    private const int MostSpans = 20;

    /// <summary>
    /// How many times the text in the reading apps may have moved so far: a press notes it,
    /// and its Lookup's words are lit only while it is the same.
    /// </summary>
    private long _textMoves;

    /// <summary>The Lookup whose words may be lit, while its text is where it was read; null when none.</summary>
    private Lit? _lit;
    private readonly Lock _lock = new();

    /// <summary>A Lookup whose words may be lit.</summary>
    /// <param name="Window">The reading app's window it was read in.</param>
    /// <param name="Shown">Whether anything is lit for it now.</param>
    private sealed record Lit(int Id, nint Window, SentenceAsRead Read, bool Shown = false);

    /// <summary>How many times the text may have moved so far, for a press to note.</summary>
    public long TextMoves => Interlocked.Read(ref _textMoves);

    /// <summary>
    /// A Ctrl+click in a reading app, whose Lookup is on its way: what is lit goes at once, before
    /// the window's picture is read, and nothing more is lit for the Lookup it was of.
    /// </summary>
    public void NewLookupComes()
    {
        lock (_lock) Clear();
    }

    /// <summary>
    /// A Lookup opens in the panel: what was lit goes, and its own words may be lit as the page
    /// asks, unless the text has moved since they were read.
    /// </summary>
    public void Opens(int id, DesktopWindow window, SentenceAsRead read)
    {
        var stillThere = desktop.PlaceOf(window.Window) == read.WindowPlace;
        lock (_lock)
        {
            Clear();
            if (stillThere && read.TextMoves == TextMoves) _lit = new Lit(id, window.Window, read);
        }
    }

    /// <summary>
    /// The page asks to light up these stretches of its Lookup's sentence, [start, length] each,
    /// in place of what it lit before; none takes the highlight away.
    /// </summary>
    public void LightUp(int id, IReadOnlyList<int[]> spans)
    {
        lock (_lock)
        {
            if (_lit is not { } lit || lit.Id != id) return;
            var places = spans.Take(MostSpans)
                .Where(span => span is [_, _])
                .SelectMany(span => lit.Read.OnScreen.BoxesOf(span[0], span[1]))
                .Select(OnScreen)
                .ToList();
            if (places.Count > 0) desktop.ShowHighlight(places);
            else if (lit.Shown) desktop.HideHighlight();
            _lit = lit with { Shown = places.Count > 0 };
        }
    }

    /// <summary>
    /// The place a word's box lights up, in whole pixels: a little wider and taller than the
    /// letters' box, as a page's highlight stands a little round its text.
    /// </summary>
    private static ScreenRect OnScreen(TextBox box)
    {
        var margin = Math.Max(1, box.Height * 0.1);
        return new ScreenRect(
            (int)Math.Floor(box.Left - margin), (int)Math.Floor(box.Top - margin),
            (int)Math.Ceiling(box.Right + margin), (int)Math.Ceiling(box.Bottom + margin));
    }

    /// <summary>
    /// The text of a window may have moved: the wheel turned over it, or a key that scrolls or
    /// turns a page went to it; null for no window. On the hooks' thread.
    /// </summary>
    public void TextMayMoveIn(DesktopWindow? window)
    {
        Interlocked.Increment(ref _textMoves);
        lock (_lock)
            if (_lit is { } lit && window?.Window == lit.Window) Clear();
    }

    /// <summary>
    /// A window may have moved or changed size: if it is the one whose words are lit, and it
    /// stands elsewhere now, its text has moved with it.
    /// </summary>
    public void WindowMayHaveMoved(nint window)
    {
        Lit? lit;
        lock (_lock) lit = _lit;
        if (lit is null || lit.Window != window || desktop.PlaceOf(window) == lit.Read.WindowPlace) return;
        lock (_lock)
            if (_lit?.Id == lit.Id) Clear();
    }

    /// <summary>The panel closed for a Lookup: nothing is lit for it any more.</summary>
    public void Closes(int id)
    {
        lock (_lock)
            if (_lit?.Id == id) Clear();
    }

    /// <summary>Takes the highlight away, and lights nothing more for the Lookup it was of. Under the lock.</summary>
    private void Clear()
    {
        if (_lit is { Shown: true }) desktop.HideHighlight();
        _lit = null;
    }
}
