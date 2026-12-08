// Read-only probe of DocumentTexts on the real Word: finds words with the managed UI Automation,
// then asks the app's own DocumentTexts at their middles, and prints what it gives and how long it took.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using RealtimeDictionary.ReadingSide;

SetProcessDpiAwarenessContext(-4);
var window = (nint)long.Parse(args[0]);
var documentTexts = typeof(TextAtPoint).Assembly.GetType("RealtimeDictionary.ReadingSide.DocumentTexts")!;
var textAt = documentTexts.GetMethod("TextAt")!;
var selectionAt = documentTexts.GetMethod("SelectionAt")!;

// The document's own window, _WwF > _WwB > _WwG: a search of the whole tree for it can come back empty.
var documentWindow = FindWindowEx(FindWindowEx(FindWindowEx(window, 0, "_WwF", null), 0, "_WwB", null), 0, "_WwG", null);
if (documentWindow == 0) { Console.Error.WriteLine("No document window (_WwF > _WwB > _WwG) in that window: is it Word's?"); return 1; }
var document = AutomationElement.FromHandle(documentWindow);
var pattern = (TextPattern)document.GetCurrentPattern(TextPattern.Pattern);
static string Show(string s) => s.Replace("\r", "\\r").Replace("\a", "\\a").Replace("\v", "\\v");

foreach (var arg in args.Skip(1))
{
    // "text" or "text@n" (the n-th character of it) or "x,y" (a point)
    ScreenPoint point;
    if (arg.Contains(',') && arg.Split(',').All(p => int.TryParse(p, out _)))
    {
        var xy = arg.Split(',').Select(int.Parse).ToArray();
        point = new ScreenPoint(xy[0], xy[1]);
    }
    else
    {
        var (text, n) = arg.Contains('@') ? (arg[..arg.LastIndexOf('@')], int.Parse(arg[(arg.LastIndexOf('@') + 1)..])) : (arg, 0);
        var found = pattern.DocumentRange.FindText(text, false, false);
        if (found is null) { Console.WriteLine($"{arg}: not found"); continue; }
        var ch = found.Clone();
        ch.MoveEndpointByRange(TextPatternRangeEndpoint.End, ch, TextPatternRangeEndpoint.Start);
        ch.Move(TextUnit.Character, n);
        ch.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, 1);
        var boxes = ch.GetBoundingRectangles();
        if (boxes.Length == 0) { Console.WriteLine($"{arg}: not drawn"); continue; }
        point = new ScreenPoint((int)(boxes[0].X + boxes[0].Width / 2), (int)(boxes[0].Y + boxes[0].Height / 2));
    }
    var timer = Stopwatch.StartNew();
    var at = (TextAtPoint?)textAt.Invoke(null, [window, point]);
    var ms = timer.ElapsedMilliseconds;
    if (at is null) { Console.WriteLine($"{arg} at {point.X},{point.Y}: no text ({ms} ms)"); }
    else
    {
        var found = ParagraphText.Find(at.Paragraph, at.At);
        Console.WriteLine($"{arg} at {point.X},{point.Y}: '{Show(at.Paragraph[at.At].ToString())}' at {at.At} of {at.Paragraph.Length} ({ms} ms)");
        if (found is null) Console.WriteLine("   no word");
        else
        {
            timer.Restart();
            var places = string.Join(" ", new TextSentencePlacesProbe(found, at.Places).Word().Select(r => $"[{r.Left},{r.Top} {r.Width}x{r.Height}]"));
            Console.WriteLine($"   word '{found.Word}' in '{Show(found.Sentence)}'\n   word's places {places} ({timer.ElapsedMilliseconds} ms)");
            var sentence = found.InParagraph(0, found.Sentence.Length)!.Value;
            timer.Restart();
            Console.WriteLine($"   sentence's places {at.Places.PlacesOf(sentence.Start, sentence.Length).Count} lines ({timer.ElapsedMilliseconds} ms)");
        }
    }
    var selection = (DocumentSelection?)selectionAt.Invoke(null, [window, point]);
    Console.WriteLine($"   selection: {(selection is null ? "none" : $"'{Show(selection.Text)}' holds the point: {selection.HoldsPoint}")}");
}
return 0;

[DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(nint value);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint after, string? className, string? title);

sealed class TextSentencePlacesProbe(WordInParagraph found, IParagraphPlaces places)
{
    public IReadOnlyList<ScreenRect> Word() => found.InParagraph(found.WordStart, found.Word.Length) is var (s, l) ? places.PlacesOf(s, l) : [];
}
