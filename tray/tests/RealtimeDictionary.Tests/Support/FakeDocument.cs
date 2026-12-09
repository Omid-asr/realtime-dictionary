using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// A document a window of the fake desktop shows, as UI Automation's text pattern gives it,
/// played as Word's own (written down from the real Word in ticket 08): its paragraphs laid out
/// down the screen from a point, each character as wide as the others, a line broken after a
/// space before it grows too long, and the paragraph's end mark ("\r", or "\a" in a table cell)
/// just after its last character. A picture stands among them as a place with no text; but
/// while it is selected, Word gives it as one stand-in character (U+FFFC), both under the point
/// and as its selection (written down from the real Word in ticket 10). Some of
/// its words are a link, which Word opens on a Ctrl+click it gets; and a Ctrl+click it gets
/// selects the sentence there, as Word does.
/// </summary>
public sealed class FakeDocument(ScreenPoint topLeft)
{
    public const int CharacterWidth = 12, LineHeight = 30;

    /// <summary>What Word gives for a picture while it is selected: the stand-in for an object.</summary>
    private const char PictureCharacter = '\uFFFC';

    /// <summary>How many characters a line holds at most.</summary>
    public const int LongestLine = 80;

    /// <summary>The space between two paragraphs, in the screen's pixels.</summary>
    private const int ParagraphGap = 10;

    private readonly List<Block> _blocks = [];
    private readonly List<(int Start, int Length)> _links = [];
    private int _nextTop = topLeft.Y;

    /// <summary>The stretch of the document's text that is selected; null when nothing is.</summary>
    private (int Start, int Length)? _selected;

    /// <summary>Where the picture the reader selected is drawn; null when no picture is selected.</summary>
    private ScreenRect? _selectedPicture;
    private readonly Lock _lock = new();

    /// <summary>Where each picture is drawn, in the document's order.</summary>
    private readonly List<ScreenRect> _pictures = [];

    /// <summary>A paragraph, or a picture's: where its text starts in the document's, its text with its end mark, and where each of its characters is drawn.</summary>
    private sealed record Block(int Start, string Text, IReadOnlyList<ScreenRect> Boxes);

    /// <summary>The document's text, all its paragraphs one after another, as UI Automation gives it.</summary>
    public string Text => string.Concat(_blocks.Select(b => b.Text));

    /// <summary>How long Word takes to give its text at a point: it may be busy (a dialog of its own open); at once by default.</summary>
    public TimeSpan Busy { get; set; }

    /// <summary>How many times Word opened a link of it.</summary>
    public int LinksOpened { get; private set; }

    /// <summary>What is selected in it; null when nothing is.</summary>
    public string? Selected
    {
        get
        {
            lock (_lock) return _selected is var (start, length) ? Text.Substring(start, length) : null;
        }
    }

    /// <summary>A paragraph of text, under what is there already; Word ends it with "\r", and a table cell with "\a".</summary>
    public FakeDocument Paragraph(string text, string end = "\r")
    {
        var boxes = new List<ScreenRect>();
        var (line, column) = (0, 0);
        for (var i = 0; i < text.Length; i++)
        {
            // A word that doesn't fit on the line starts the next; the space before it stays behind.
            if (column > 0 && text[i] != ' ' && text[i - 1] == ' ')
            {
                var wordEnd = text.IndexOf(' ', i);
                if (column + (wordEnd < 0 ? text.Length : wordEnd) - i > LongestLine) (line, column) = (line + 1, 0);
            }
            boxes.Add(BoxAt(line, column++));
        }
        boxes.Add(BoxAt(line, column));   // the end mark
        _blocks.Add(new Block(Text.Length, text + end, boxes));
        _nextTop += (line + 1) * LineHeight + ParagraphGap;
        return this;
    }

    /// <summary>A picture of so many pixels' height, under what is there already: its paragraph has no text but its end mark, which stands under it.</summary>
    public FakeDocument Picture(int width, int height)
    {
        var picture = new ScreenRect(topLeft.X, _nextTop, topLeft.X + width, _nextTop + height);
        _pictures.Add(picture);
        _blocks.Add(new Block(Text.Length, "\r", [new ScreenRect(picture.Left, picture.Bottom, picture.Left + CharacterWidth, picture.Bottom + LineHeight)]));
        _nextTop += height + LineHeight + ParagraphGap;
        return this;
    }

    private ScreenRect BoxAt(int line, int column) => new(
        topLeft.X + column * CharacterWidth, _nextTop + line * LineHeight,
        topLeft.X + (column + 1) * CharacterWidth, _nextTop + (line + 1) * LineHeight);

    /// <summary>The first time a stretch of text is in the document is a link.</summary>
    public FakeDocument Link(string text)
    {
        _links.Add((IndexOf(text), text.Length));
        return this;
    }

    /// <summary>The reader selects the first time a stretch of text is in the document.</summary>
    public void Select(string text)
    {
        lock (_lock) (_selected, _selectedPicture) = ((IndexOf(text), text.Length), null);
    }

    /// <summary>The reader clicks a picture of the document, which selects it: by default its first.</summary>
    public void SelectPicture(int which = 0)
    {
        lock (_lock) (_selected, _selectedPicture) = (null, _pictures[which]);
    }

    private int IndexOf(string text)
    {
        var at = Text.IndexOf(text, StringComparison.Ordinal);
        return at >= 0 ? at : throw new ArgumentException($"The document has no \"{text}\".");
    }

    /// <summary>The middle of a character of the first time a stretch of text is in the document: by default its first.</summary>
    public ScreenPoint On(string text, int character = 0)
    {
        var box = BoxOf(IndexOf(text) + character);
        return new ScreenPoint(box.Left + box.Width / 2, box.Top + box.Height / 2);
    }

    /// <summary>Where the first time a stretch of text is in the document is drawn, one rectangle for each line.</summary>
    public IReadOnlyList<ScreenRect> PlacesOf(string text) => PlacesOf(IndexOf(text), text.Length);

    private ScreenRect BoxOf(int at)
    {
        var block = _blocks.Last(b => b.Start <= at);
        return block.Boxes[at - block.Start];
    }

    /// <summary>Where a stretch of the document's text is drawn: a rectangle for each line it is on.</summary>
    private IReadOnlyList<ScreenRect> PlacesOf(int start, int length)
    {
        var places = new List<ScreenRect>();
        for (var at = start; at < start + length && at < Text.Length; at++)
        {
            var box = BoxOf(at);
            if (places.Count > 0 && places[^1].Top == box.Top) places[^1] = places[^1] with { Right = box.Right };
            else places.Add(box);
        }
        return places;
    }

    /// <summary>The character drawn under a point, and its paragraph; null when no text is there.</summary>
    private (Block Block, int At)? CharacterAt(ScreenPoint point)
    {
        foreach (var block in _blocks)
            for (var i = 0; i < block.Boxes.Count; i++)
                if (block.Boxes[i].Contains(point)) return (block, i);
        return null;
    }

    /// <summary>As UI Automation's text pattern gives it: the paragraph under the point, and where in it the point is; null when no text is there.</summary>
    public TextAtPoint? TextAt(ScreenPoint point)
    {
        if (Busy > TimeSpan.Zero) Thread.Sleep(Busy);
        lock (_lock)
        {
            if (_selectedPicture is { } picture && picture.Contains(point))
                return new TextAtPoint($"{PictureCharacter}\r", 0, new PicturePlaces(picture));
        }
        return CharacterAt(point) is var (block, at) ? new TextAtPoint(block.Text, at, new Places(this, block.Start)) : null;
    }

    /// <summary>As UI Automation's text pattern gives it: what is selected, and whether the character under the point is.</summary>
    public DocumentSelection? SelectionAt(ScreenPoint point)
    {
        lock (_lock)
        {
            if (_selectedPicture is { } picture) return new DocumentSelection($"{PictureCharacter}", picture.Contains(point), [picture]);
            if (_selected is not var (start, length) || length == 0) return null;
            var holds = CharacterAt(point) is var (block, at) && block.Start + at >= start && block.Start + at < start + length;
            return new DocumentSelection(Text.Substring(start, length), holds, PlacesOf(start, length));
        }
    }

    /// <summary>
    /// Word gets a Ctrl+click at a point: a link there opens, and the sentence there is selected
    /// (from its last full stop to its next, as Word judges it).
    /// </summary>
    public void CtrlClicked(ScreenPoint point)
    {
        if (CharacterAt(point) is not var (block, at)) return;
        var inDocument = block.Start + at;
        if (_links.Any(link => inDocument >= link.Start && inDocument < link.Start + link.Length)) LinksOpened++;
        var text = Text;
        var start = text.LastIndexOfAny(['.', '\r', '\a'], Math.Max(0, inDocument - 1)) + 1;
        var end = text.IndexOfAny(['.', '\r', '\a'], inDocument);
        lock (_lock) (_selected, _selectedPicture) = ((start, (end < 0 ? text.Length : end + 1) - start), null);
    }

    /// <summary>The stretches of a paragraph on the screen, as Word's text ranges give them.</summary>
    private sealed class Places(FakeDocument document, int paragraphStart) : IParagraphPlaces
    {
        public IReadOnlyList<ScreenRect> PlacesOf(int start, int length) => document.PlacesOf(paragraphStart + start, length);
    }

    /// <summary>A selected picture's paragraph on the screen: its stand-in character is the picture.</summary>
    private sealed class PicturePlaces(ScreenRect picture) : IParagraphPlaces
    {
        public IReadOnlyList<ScreenRect> PlacesOf(int start, int length) => start == 0 && length > 0 ? [picture] : [];
    }
}
