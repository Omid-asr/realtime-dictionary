using System.Text.RegularExpressions;

namespace RealtimeDictionary.ReadingSide;

/// <summary>A box on the screen, in the screen's pixels, as text recognition gives it: not whole pixels.</summary>
public readonly record struct TextBox(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;
    public double Height => Bottom - Top;

    /// <summary>The box around all of these.</summary>
    public static TextBox Around(IEnumerable<TextBox> boxes) => boxes.Aggregate((all, box) => new TextBox(
        Math.Min(all.Left, box.Left), Math.Min(all.Top, box.Top), Math.Max(all.Right, box.Right), Math.Max(all.Bottom, box.Bottom)));
}

/// <summary>A word as Windows' text recognition read it, with its box on the screen.</summary>
public sealed record ReadWord(string Text, TextBox Box);

/// <summary>A line as Windows' text recognition read it: its words, left to right.</summary>
public sealed record ReadLine(IReadOnlyList<ReadWord> Words);

/// <summary>The word under the pointer and its sentence, as read off the screen.</summary>
/// <param name="WordStart">Where the word starts in the sentence.</param>
/// <param name="Before">A little of the text before the sentence, in the same paragraph.</param>
/// <param name="After">A little of the text after it.</param>
/// <param name="Place">Where the word, its sentence and its paragraph are on the screen.</param>
public sealed record PointedText(string Word, int WordStart, string Sentence, string Before, string After, PointedPlace Place);

/// <summary>Where a pointed word, its sentence and its paragraph are on the screen: the boxes around what was read of each.</summary>
/// <param name="SentenceWords">Where each word of the sentence is, to find a stretch of the sentence on the screen.</param>
public sealed record PointedPlace(TextBox Paragraph, TextBox Sentence, TextBox Word, SentenceOnScreen SentenceWords);

/// <summary>
/// Where the words of a sentence read off the screen stand, so that a stretch of the sentence
/// (an Expression's words, as [start, length] in its text) can be found on the screen again.
/// </summary>
public sealed class SentenceOnScreen
{
    private readonly IReadOnlyList<DrawnWord> _words;

    internal SentenceOnScreen(IReadOnlyList<DrawnWord> words) => _words = words;

    /// <summary>A word of the sentence: where its text is in the sentence's, and the pieces it was read from, one for each line it is on.</summary>
    internal sealed record DrawnWord(int Start, int Length, IReadOnlyList<DrawnPiece> Pieces);

    /// <summary>
    /// A piece of a word, as read on one line: its box, and its line's top and bottom; it holds
    /// so many of the word's characters, and was read as so many (a hyphen at a line end is read,
    /// and taken out of the word).
    /// </summary>
    internal sealed record DrawnPiece(TextBox Box, double LineTop, double LineBottom, int Holds, int ReadAs);

    /// <summary>
    /// Where a stretch of the sentence is drawn: one box for each line it is on, across its
    /// characters and as tall as the line, as a page lights up its text. A stretch that holds
    /// part of a word read as one (a word with its full stop) gets that part, by its characters.
    /// None when it is no stretch of the sentence.
    /// </summary>
    public IReadOnlyList<TextBox> BoxesOf(int start, int length)
    {
        var boxes = new List<TextBox>();
        if (start < 0 || length <= 0) return boxes;
        var end = start + length;
        foreach (var word in _words)
        {
            var from = Math.Max(start, word.Start) - word.Start;
            var to = Math.Min(end, word.Start + word.Length) - word.Start;
            if (to <= from) continue;
            // The word's characters as its pieces hold them: mending a misread may have changed its length.
            var holds = word.Pieces.Sum(p => p.Holds);
            var scale = word.Length > 0 ? (double)holds / word.Length : 1;
            var (first, last) = (from * scale, to * scale);
            var at = 0;
            foreach (var piece in word.Pieces)
            {
                var (a, b) = (Math.Max(first, at), Math.Min(last, at + piece.Holds));
                if (b > a)
                {
                    var across = piece.Box.Width / Math.Max(1, piece.ReadAs);
                    var box = new TextBox(piece.Box.Left + (a - at) * across, piece.LineTop, piece.Box.Left + (b - at) * across, piece.LineBottom);
                    // The words of the stretch on one line are lit as one, the spaces between them too.
                    if (boxes.Count > 0 && boxes[^1] is var before && before.Top == box.Top && before.Bottom == box.Bottom && before.Right <= box.Left)
                        boxes[^1] = before with { Right = box.Right };
                    else boxes.Add(box);
                }
                at += piece.Holds;
            }
        }
        return boxes;
    }
}

/// <summary>
/// Finds the word under the pointer and its sentence in the lines text recognition read off a
/// window, with the rules the Windows capture test settled:
/// <list type="bullet">
/// <item>The word is the one whose box holds the point (or nearly). It follows the extension's
/// rule: at least one Latin letter; apostrophes and hyphens inside belong to it; letters mixed
/// with digits count; web and email addresses are skipped.</item>
/// <item>The sentence is found in the word's paragraph: the lines of its column above and below,
/// up to a paragraph or heading break (a line pitch more than 1.2 times the usual) or a change
/// of text size. Pieces of one printed line that text recognition read as two lines are joined,
/// and a word broken by a hyphen at a line end is joined again. The sentence ends at a full stop,
/// except after abbreviations and initials. A sentence cut by the edge of what was read is taken
/// as far as it is visible.</item>
/// <item>With Windows' spell checker, the paragraph's misread words are mended (<see cref="Misreads"/>).</item>
/// </list>
/// The text read is English, so these rules are English's.
/// </summary>
public static class PrintedText
{
    /// <summary>How far, in pixels, a point may be from a word's box and still be on it (across; a line's height counts three times as much).</summary>
    private const double MostDistance = 40;

    /// <summary>How many lines the paragraph is followed up or down at most.</summary>
    private const int MostLinesEachWay = 14;

    /// <summary>How much of the text before and after the sentence goes with it, in characters.</summary>
    internal const int ContextLength = 300;

    /// <summary>How many characters a line needs for the width of its characters to tell its text size.</summary>
    private const int LeastCharactersToJudge = 4;

    /// <summary>
    /// What a full stop doesn't end a sentence after, in capitals or not: the capture test's
    /// abbreviations, which printed books and papers use ("Fig. 3", "No. 5", "pp. 12", "etc."),
    /// with the extension's titles (ABBREVIATION_AT_END in find-word.js); and a letter alone, an initial.
    /// </summary>
    private static readonly HashSet<string> Abbreviations = new(
        ["mr", "mrs", "ms", "dr", "prof", "st", "sr", "jr", "gen", "col", "lt", "sgt", "rev", "mt", "vs", "e.g", "i.e",
         "no", "etc", "fig", "vol", "ch", "pp", "inc", "co"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>What may close a sentence after its full stop: quotes and brackets.</summary>
    private const string Closers = "\"'”’)]»";

    /// <summary>What may open a word before an abbreviation: quotes and brackets.</summary>
    private const string Openers = "\"'“‘([«";

    /// <summary>A word: letters and digits, with apostrophes and hyphens inside it.</summary>
    internal static readonly Regex Word = new(@"[\p{L}\p{N}]+(?:['’-][\p{L}\p{N}]+)*", RegexOptions.CultureInvariant);

    /// <summary>
    /// The shape of a web address or an email address, as the extension knows it (ADDRESS in
    /// find-word.js): a scheme or "www." first, an "@" before a dot, a name ending in a common
    /// ending, or a name with a dot and a path after it.
    /// </summary>
    private static readonly Regex Address = new(
        @"^(?:[a-z][a-z0-9+.-]*://\S+"
        + @"|www\.\S+"
        + @"|[^\s@]+@[^\s@]+\.[^\s@]+"
        + @"|(?:[a-z0-9-]+\.)+(?:com|org|net|edu|gov|io|co|ir|uk|de|fr|info|app|dev|ai)(?:\.[a-z]{2})?(?:[/:?#]\S*)?"
        + @"|(?:[a-z0-9-]+\.)+[a-z]{2,}/\S*"
        + @")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>What stands around an address in running text: "(see example.com).", "example.com's".</summary>
    private static readonly Regex AroundAnAddress = new(@"^[(\[<""'“‘«]+|(?:['’]s)?[)\]>""'”’».,;:!?]*$", RegexOptions.CultureInvariant);

    /// <summary>What an address ends at inside a word as read (ENDS_AN_ADDRESS in find-word.js, but for the space).</summary>
    private static readonly char[] EndsAnAddress = ['—', '–'];

    /// <summary>
    /// The word at a point and its sentence; null when there is no word there that can be looked
    /// up: empty space, a picture, a number, a symbol, an address.
    /// </summary>
    /// <param name="lines">What was read, with its boxes on the screen.</param>
    /// <param name="knows">
    /// Whether Windows' spell checker knows a word, when there is one: the paragraph's misread
    /// words are mended (<see cref="Misreads"/>), and a compound broken at its own hyphen at a
    /// line end ("well-" "remembered") keeps the hyphen.
    /// </param>
    public static PointedText? Find(IReadOnlyList<ReadLine> lines, ScreenPoint point, Func<string, bool>? knows = null)
    {
        var segments = Segments(lines);
        if (Hit(segments, point) is not var (hitSegment, hitWord)) return null;
        var block = Block(segments, hitSegment);

        // The paragraph's words in reading order, a word broken by a hyphen at a line end joined again.
        var tokens = new List<Token>();
        var pointed = -1;
        for (var b = 0; b < block.Count; b++)
        {
            var segment = segments[block[b]];
            var words = segment.Words;
            for (var w = 0; w < words.Count; w++)
            {
                var read = words[w];
                var piece = new SentenceOnScreen.DrawnPiece(read.Box, segment.Top, segment.Bottom, read.Text.Length, read.Text.Length);
                if (w == 0 && tokens.Count > 0 && tokens[^1].EndsInBreak)
                {
                    var broken = tokens[^1];
                    var (joined, keepsHyphen) = JoinedAtLineEnd(broken.Text, read.Text, knows);
                    // The hyphen at the line end is drawn, though the word read on leaves it out.
                    var brokenPiece = broken.Pieces[0] with { Holds = broken.Text.Length - (keepsHyphen ? 0 : 1) };
                    tokens[^1] = new Token(joined, [brokenPiece, piece], EndsInBreak: false);
                }
                else
                {
                    var lastOfLine = w == words.Count - 1 && b < block.Count - 1;
                    tokens.Add(new Token(read.Text, [piece], lastOfLine && BrokenAtLineEnd(read.Text)));
                }
                if (block[b] == hitSegment && w == hitWord) pointed = tokens.Count - 1;
            }
        }
        if (knows is not null)
            for (var t = 0; t < tokens.Count; t++) tokens[t] = tokens[t] with { Text = Misreads.Mend(tokens[t].Text, knows) };

        var target = tokens[pointed];
        if (WordIn(target, point) is not { } word) return null;

        var start = pointed;
        while (start > 0 && !EndsSentence(tokens[start - 1].Text)) start--;
        var end = pointed;
        while (end < tokens.Count - 1 && !EndsSentence(tokens[end].Text)) end++;

        var sentence = new System.Text.StringBuilder();
        var wordStart = 0;
        var drawn = new List<SentenceOnScreen.DrawnWord>();
        for (var t = start; t <= end; t++)
        {
            if (t > start) sentence.Append(' ');
            if (t == pointed) wordStart = sentence.Length + word.Index;
            drawn.Add(new SentenceOnScreen.DrawnWord(sentence.Length, tokens[t].Text.Length, tokens[t].Pieces));
            sentence.Append(tokens[t].Text);
        }

        var before = string.Join(' ', tokens.Take(start).Select(t => t.Text));
        var after = string.Join(' ', tokens.Skip(end + 1).Select(t => t.Text));
        var place = new PointedPlace(
            TextBox.Around(block.Select(b => new TextBox(segments[b].Left, segments[b].Top, segments[b].Right, segments[b].Bottom))),
            TextBox.Around(tokens[start..(end + 1)].SelectMany(t => t.Boxes)),
            TextBox.Around(target.Boxes),
            new SentenceOnScreen(drawn));
        return new PointedText(
            word.Value, wordStart, sentence.ToString(),
            before.Length > ContextLength ? before[^ContextLength..] : before,
            after.Length > ContextLength ? after[..ContextLength] : after,
            place);
    }

    /// <summary>
    /// A word broken by a hyphen at a line end ("con-"), joined again with its rest on the next
    /// line ("siderably"); a compound broken at its own hyphen ("well-" "remembered") keeps it,
    /// when the spell checker knows its halves and not the word joined. Mended first, so a
    /// misread broken word ("Gen-" "nan") is joined, not kept as two known halves.
    /// </summary>
    private static (string Joined, bool KeepsHyphen) JoinedAtLineEnd(string broken, string rest, Func<string, bool>? knows)
    {
        var keepsHyphen = knows is not null
            && !Misreads.AllKnown(Misreads.Mend(broken[..^1] + rest, knows), knows) && Misreads.AllKnown(broken + rest, knows);
        return (keepsHyphen ? broken + rest : broken[..^1] + rest, keepsHyphen);
    }

    /// <summary>
    /// The text read in a box the reader dragged, as it was printed: column by column, left to
    /// right, each paragraph's lines joined into one (a word broken by a hyphen at a line end
    /// joined again, misread words mended), and an empty line between paragraphs. A paragraph
    /// ends where a line is set apart (a line pitch more than 1.2 times the column's usual one), a
    /// line of another text size comes (a heading), or a line after a sentence's end is indented.
    /// Empty when nothing was read.
    /// </summary>
    /// <param name="lines">What was read in the box, with its boxes on the screen.</param>
    /// <param name="knows">Whether Windows' spell checker knows a word, when there is one: misread words are mended (<see cref="Misreads"/>).</param>
    public static string Paragraphs(IReadOnlyList<ReadLine> lines, Func<string, bool>? knows = null)
    {
        var paragraphs = new List<string>();
        foreach (var column in ColumnsOf(Segments(lines)))
        {
            var lineHeight = Median(column.Select(s => s.Height));
            var pitch = UsualPitch(column, lineHeight);
            var left = column.Min(s => s.Left);
            var paragraph = new List<Segment> { column[0] };
            foreach (var line in column.Skip(1))
            {
                var before = paragraph[^1];
                var setApart = SetApart(line.Top - before.Bottom, line.Top - before.Top, lineHeight, pitch);
                var indented = line.Left - left > 0.8 * line.WordHeight && EndsSentence(before.Words[^1].Text);
                if (setApart || indented || OtherSize(line, before))
                {
                    paragraphs.Add(Joined(paragraph, knows));
                    paragraph = [];
                }
                paragraph.Add(line);
            }
            paragraphs.Add(Joined(paragraph, knows));
        }
        return string.Join("\n\n", paragraphs);
    }

    /// <summary>The lines of a paragraph as one: a word broken by a hyphen at a line end joined again, misread words mended.</summary>
    private static string Joined(List<Segment> paragraph, Func<string, bool>? knows)
    {
        var words = new List<string>();
        var broken = false;
        foreach (var line in paragraph)
        {
            for (var w = 0; w < line.Words.Count; w++)
            {
                var read = line.Words[w].Text;
                if (w == 0 && broken) words[^1] = JoinedAtLineEnd(words[^1], read, knows).Joined;
                else if (words.Count > 0 && ClosesWordBefore(read, words[^1], lastOnLine: w == line.Words.Count - 1)) words[^1] += read;
                else words.Add(read);
            }
            broken = BrokenAtLineEnd(line.Words[^1].Text);
        }
        return string.Join(' ', knows is null ? words : words.Select(word => Misreads.Mend(word, knows)));
    }

    /// <summary>
    /// Whether a word read alone is a closing mark of the word before it, which text recognition
    /// read apart ("attention." "”"): only closing quotes and brackets; a straight quote, which
    /// may open the next word too, only after a sentence's or a clause's mark, or at a line's end.
    /// </summary>
    private static bool ClosesWordBefore(string read, string before, bool lastOnLine)
    {
        if (read.Length == 0 || !read.All(c => Closers.Contains(c))) return false;
        if (read.All(c => c is '”' or '’' or ')' or ']' or '»')) return true;
        return lastOnLine || before[^1] is '.' or ',' or '!' or '?' or ';' or ':';
    }

    /// <summary>
    /// The lines read, in columns, left to right: the lines one above another, each column's top
    /// to bottom. Lines are in one column when they overlap across.
    /// </summary>
    private static List<List<Segment>> ColumnsOf(List<Segment> segments)
    {
        var columns = new List<(double Right, List<Segment> Lines)>();
        foreach (var segment in segments.OrderBy(s => s.Left))
        {
            if (columns.Count > 0 && segment.Left < columns[^1].Right)
                columns[^1] = (Math.Max(columns[^1].Right, segment.Right), [.. columns[^1].Lines, segment]);
            else columns.Add((segment.Right, [segment]));
        }
        return [.. columns.Select(c => c.Lines.OrderBy(s => s.Top).ToList())];
    }

    /// <summary>
    /// The word of a token that the point is on: a token can hold more than a word ("Eglow,Eglonitz—here"),
    /// and the point's place across the token tells which. Null when it is no word to look up.
    /// </summary>
    private static Match? WordIn(Token token, ScreenPoint point)
    {
        var words = Word.Matches(token.Text);
        if (words.Count == 0) return null;
        // Where across the token the point is, as a character of it: on the token's own line, when it was joined.
        var box = token.Boxes.FirstOrDefault(b => point.Y >= b.Top - 3 && point.Y <= b.Bottom + 3, token.Boxes[0]);
        var share = box.Width > 0 ? Math.Clamp((point.X - box.Left) / box.Width, 0, 1) : 0.5;
        var firstBox = token.Boxes[0] == box;
        var at = firstBox ? (int)(share * token.Text.Length) : token.Text.Length - 1;
        var word = words.MinBy(w => at < w.Index ? w.Index - at : at >= w.Index + w.Length ? at - (w.Index + w.Length - 1) : 0)!;
        return word.Value.Any(IsLatinLetter) && !IsInAddress(token.Text, word) ? word : null;
    }

    /// <summary>
    /// Whether a word is part of an address, as the extension tells (isInAddress in find-word.js):
    /// the address runs to a space, which already parts what was read into words, or to a dash
    /// with no spaces around it ("see—example.com").
    /// </summary>
    internal static bool IsInAddress(string text, Match word)
    {
        var start = text.LastIndexOfAny(EndsAnAddress, word.Index) + 1;
        var end = text.IndexOfAny(EndsAnAddress, word.Index + word.Length);
        return Address.IsMatch(AroundAnAddress.Replace(text[start..(end < 0 ? text.Length : end)], ""));
    }

    internal static bool IsLatinLetter(char c) =>
        char.IsLetter(c) && (c <= 'ɏ' || c is >= 'Ḁ' and <= 'ỿ' || c is >= 'Ａ' and <= 'ｚ');

    /// <summary>Whether a word at a line's end was broken there: a letter, then a hyphen.</summary>
    private static bool BrokenAtLineEnd(string text) =>
        text.Length >= 2 && text[^1] == '-' && char.IsLetter(text[^2]);

    /// <summary>Whether a word ends its sentence: a full stop, a question or an exclamation mark, but not after an abbreviation or an initial.</summary>
    private static bool EndsSentence(string text)
    {
        var bare = text.TrimEnd(Closers.ToCharArray());
        if (bare.Length == 0 || bare[^1] is not ('.' or '!' or '?')) return false;
        if (bare[^1] != '.') return true;
        var core = bare[..^1].TrimStart(Openers.ToCharArray());
        return !(Abbreviations.Contains(core) || core.Length == 1 && char.IsLetter(core[0]));
    }

    /// <summary>A word of the paragraph as it reads, and the pieces it was read from (two when it was broken at a line end).</summary>
    private sealed record Token(string Text, IReadOnlyList<SentenceOnScreen.DrawnPiece> Pieces, bool EndsInBreak)
    {
        public IReadOnlyList<TextBox> Boxes { get; } = [.. Pieces.Select(p => p.Box)];
    }

    /// <summary>A stretch of one printed line: its words, and the box around them.</summary>
    private sealed class Segment(IReadOnlyList<ReadWord> words)
    {
        public IReadOnlyList<ReadWord> Words { get; } = words;
        public double Left { get; } = words.Min(w => w.Box.Left);
        public double Top { get; } = words.Min(w => w.Box.Top);
        public double Right { get; } = words.Max(w => w.Box.Right);
        public double Bottom { get; } = words.Max(w => w.Box.Bottom);
        public double Height => Bottom - Top;

        /// <summary>The usual height of its words.</summary>
        public double WordHeight { get; } = Median(words.Select(w => w.Box.Height));

        /// <summary>Its tallest word: about the font's full height. A median misjudges a line of one short word ("days.").</summary>
        public double FullHeight { get; } = words.Max(w => w.Box.Height);

        /// <summary>How many characters it reads as, the spaces between its words counted.</summary>
        public int Characters { get; } = words.Sum(w => w.Text.Length) + words.Count - 1;

        /// <summary>How wide a character of it is, on average: the text's size across, which no tall or short letter changes.</summary>
        public double CharacterWidth => (Right - Left) / Math.Max(1, Characters);
    }

    /// <summary>
    /// The lines cut where a gap as wide as between two columns parts them, then the pieces of one
    /// printed line that text recognition read as two lines joined again.
    /// </summary>
    private static List<Segment> Segments(IReadOnlyList<ReadLine> lines)
    {
        var segments = new List<Segment>();
        foreach (var line in lines)
        {
            if (line.Words.Count == 0) continue;
            var height = Median(line.Words.Select(w => w.Box.Height));
            var current = new List<ReadWord> { line.Words[0] };
            for (var i = 1; i < line.Words.Count; i++)
            {
                if (line.Words[i].Box.Left - line.Words[i - 1].Box.Right > ColumnGap(height))
                {
                    segments.Add(new Segment(current));
                    current = [];
                }
                current.Add(line.Words[i]);
            }
            segments.Add(new Segment(current));
        }

        for (var joined = true; joined;)
        {
            joined = false;
            foreach (var a in segments)
            {
                foreach (var b in segments)
                {
                    if (a == b) continue;
                    var overlap = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
                    var gap = b.Left - a.Right;
                    if (overlap > 0.5 * Math.Min(a.Height, b.Height) && gap >= -2 && gap <= ColumnGap(Math.Min(a.WordHeight, b.WordHeight)))
                    {
                        segments.Remove(a);
                        segments.Remove(b);
                        segments.Add(new Segment([.. a.Words.Concat(b.Words).OrderBy(w => w.Box.Left)]));
                        joined = true;
                        break;
                    }
                }
                if (joined) break;
            }
        }
        return segments;
    }

    /// <summary>The gap between two words that parts two columns, for text of this height.</summary>
    private static double ColumnGap(double height) => Math.Max(2.5 * height, 25);

    /// <summary>The segment and the word in it nearest the point, if one is near enough.</summary>
    private static (int Segment, int Word)? Hit(List<Segment> segments, ScreenPoint point)
    {
        (int, int)? best = null;
        var bestDistance = double.MaxValue;
        for (var s = 0; s < segments.Count; s++)
        {
            for (var w = 0; w < segments[s].Words.Count; w++)
            {
                var box = segments[s].Words[w].Box;
                var dx = box.Left - 3 <= point.X && point.X <= box.Right + 3 ? 0 : Math.Min(Math.Abs(point.X - box.Left), Math.Abs(point.X - box.Right));
                var dy = box.Top - 3 <= point.Y && point.Y <= box.Bottom + 3 ? 0 : Math.Min(Math.Abs(point.Y - box.Top), Math.Abs(point.Y - box.Bottom));
                var distance = dx + 3 * dy;
                if (distance < bestDistance) (best, bestDistance) = ((s, w), distance);
            }
        }
        return bestDistance <= MostDistance ? best : null;
    }

    /// <summary>How much two segments overlap across, as a share of the narrower one.</summary>
    private static double Across(Segment a, Segment b) =>
        (Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left)) / Math.Max(1, Math.Min(a.Right - a.Left, b.Right - b.Left));

    /// <summary>
    /// The lines of the pointed segment's paragraph, top to bottom: followed up and down its
    /// column, to a paragraph or heading break (a line pitch clearly larger than the column's
    /// usual one) or a line of another text size (a toolbar, a caption, a page header).
    /// </summary>
    private static List<int> Block(List<Segment> segments, int pointed)
    {
        var target = segments[pointed];
        var lineHeight = target.Height;
        var block = new List<int> { pointed };
        var column = segments.Where(s => Across(s, target) > 0.3).OrderBy(s => s.Top).ToList();
        var pitch = UsualPitch(column, lineHeight);

        foreach (var up in new[] { true, false })
        {
            var current = target;
            for (var step = 0; step < MostLinesEachWay; step++)
            {
                var candidates = Enumerable.Range(0, segments.Count)
                    .Where(i => !block.Contains(i) && Across(segments[i], target) > 0.3
                        && (up ? segments[i].Bottom <= current.Top + lineHeight * 0.3 : segments[i].Top >= current.Bottom - lineHeight * 0.3))
                    .ToList();
                if (candidates.Count == 0) break;
                var next = up ? candidates.MaxBy(i => segments[i].Bottom) : candidates.MinBy(i => segments[i].Top);
                var line = segments[next];
                var gap = up ? current.Top - line.Bottom : line.Top - current.Bottom;
                var pitchHere = up ? current.Top - line.Top : line.Top - current.Top;
                if (SetApart(gap, pitchHere, lineHeight, pitch) || OtherSize(line, target)) break;
                if (up) block.Insert(0, next);
                else block.Add(next);
                current = line;
            }
        }
        return block;
    }

    /// <summary>
    /// The usual line pitch of a column of lines, top to bottom: the middle of the distances from
    /// one line's top to the next's that are a line's, not a gap's or an overlap's; one and a half
    /// line heights when there is none.
    /// </summary>
    private static double UsualPitch(List<Segment> column, double lineHeight)
    {
        var pitches = column.Zip(column.Skip(1), (a, b) => b.Top - a.Top).Where(p => p > 0.6 * lineHeight && p < 3 * lineHeight).ToList();
        return pitches.Count > 0 ? Median(pitches) : 1.5 * lineHeight;
    }

    /// <summary>
    /// Whether a line is set apart from the one next to it, as a paragraph or a heading is: a
    /// blank more than two lines high between them, or a pitch more than 1.2 times the usual one.
    /// </summary>
    /// <param name="gap">The blank between the two lines.</param>
    /// <param name="pitchHere">The distance from one line's top to the other's.</param>
    private static bool SetApart(double gap, double pitchHere, double lineHeight, double pitch) => gap > 2.2 * lineHeight || pitchHere > 1.2 * pitch;

    /// <summary>
    /// Whether a line is of another text size than another: both its height and its characters'
    /// width differ. Text recognition reads some lines of the same print shorter, and a line of one
    /// short word ("street.") has no tall letter, but their characters are as wide. When one of the
    /// two has too few characters to judge by, only its being the taller tells: "me." alone is the
    /// same print, "IV" a heading.
    /// </summary>
    private static bool OtherSize(Segment s, Segment than)
    {
        if (!Differ(s.FullHeight, than.FullHeight)) return false;
        if (s.Characters >= LeastCharactersToJudge && than.Characters >= LeastCharactersToJudge)
            return Differ(s.CharacterWidth, than.CharacterWidth);
        var (fewer, more) = s.Characters < than.Characters ? (s, than) : (than, s);
        return fewer.FullHeight > more.FullHeight;

        static bool Differ(double size, double thanSize) => Math.Abs(size - thanSize) > 0.3 * thanSize;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        if (sorted.Count == 0) return 0;
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
