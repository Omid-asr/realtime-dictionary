using System.Runtime.InteropServices;
using static RealtimeDictionary.ReadingSide.UiAutomation;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Asks UI Automation's text pattern for the text of the document under a point of a window,
/// and for its selection: Word's, written down from the real Word in ticket 08.
/// <list type="bullet">
/// <item>The text pattern is on the element of the child window under the point (Word's
/// "_WwG"), a Document; its text is the main story only.</item>
/// <item>The range at a point is a caret between two characters. The character under the point
/// is the one after or before it whose box holds the point and whose text isn't empty: beside a
/// line's end, or in the margin, the caret is at the nearest character, whose box doesn't hold
/// the point; on a picture, it is at the picture's own character, which has no text.</item>
/// <item>A footnote's mark and a picture each take a character's place for moving a range,
/// but give no text: a range for a stretch of the text is grown until its text is long enough.</item>
/// </list>
/// Only reading calls are made: the program keeps its focus and its selection. Every call may
/// wait on the program, so none is made on the hooks' thread or on a thread with windows.
/// </summary>
internal static class DocumentTexts
{
    /// <summary>How far a point may stand outside a character's box, in the screen's pixels, and still be on it.</summary>
    private const double Slack = 1;

    /// <summary>How many times a range is moved on at most, to make up for the characters that give no text.</summary>
    private const int MostTries = 8;

    /// <summary>The text under a point of a window, as its document gives it; null when no document gives text there.</summary>
    public static TextAtPoint? TextAt(nint window, ScreenPoint point)
    {
        try
        {
            if (TextPatternAt(window, point) is not { } pattern || CharacterAt(pattern, point) is not { } character) return null;
            var paragraph = character.Clone();
            paragraph.ExpandToEnclosingUnit(TextUnit.Paragraph);
            var text = paragraph.GetText(-1) ?? "";
            var before = paragraph.Clone();
            before.MoveEndpointByRange(RangeEndpoint.End, character, RangeEndpoint.Start);
            var at = (before.GetText(-1) ?? "").Length;
            // The character under the point must be where its paragraph's text says it is.
            if (at >= text.Length || character.GetText(1) is not { Length: > 0 } under || text[at] != under[0]) return null;
            return new TextAtPoint(text, at, new RangePlaces(paragraph));
        }
        catch (Exception)
        {
            // The window went away, or its program doesn't answer UI Automation, or not in time, or
            // runs as administrator: each comes as an exception of its own kind, and each means no text.
            return null;
        }
    }

    /// <summary>What is selected in the document under a point of a window, and whether the character under the point is; null when nothing is.</summary>
    public static DocumentSelection? SelectionAt(nint window, ScreenPoint point)
    {
        try
        {
            if (TextPatternAt(window, point) is not { } pattern) return null;
            var selections = pattern.GetSelection();
            if (selections.Length == 0) return null;
            var selected = selections.GetElement(0);
            if (selected.GetText(-1) is not { Length: > 0 } text) return null;
            var holds = CharacterAt(pattern, point) is { } character
                && selected.CompareEndpoints(RangeEndpoint.Start, character, RangeEndpoint.Start) <= 0
                && selected.CompareEndpoints(RangeEndpoint.End, character, RangeEndpoint.End) >= 0;
            return new DocumentSelection(text, holds, [.. BoxesOf(selected).Select(ScreenRectOf)]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The text pattern of the document shown under a point of a window: of the element of the deepest child window there, when it is a Document.</summary>
    private static IUIAutomationTextPattern? TextPatternAt(nint window, ScreenPoint point)
    {
        var element = Automation.ElementFromHandle(ChildWindowAt(window, point));
        if (element?.GetCurrentPropertyValue(ControlTypeProperty) is not DocumentControlType) return null;
        return element.GetCurrentPattern(TextPatternId) as IUIAutomationTextPattern;
    }

    /// <summary>The deepest child window of a window under a point, seen and enabled; the window itself when none of its children is there. No message is sent to it.</summary>
    private static nint ChildWindowAt(nint window, ScreenPoint point)
    {
        const uint SkipInvisible = 1, SkipDisabled = 2, SkipTransparent = 4;
        for (var depth = 0; depth < 16; depth++)
        {
            var inWindow = new NativePoint { X = point.X, Y = point.Y };
            if (!ScreenToClient(window, ref inWindow)) return window;
            var child = ChildWindowFromPointEx(window, inWindow, SkipInvisible | SkipDisabled | SkipTransparent);
            if (child == 0 || child == window) return window;
            window = child;
        }
        return window;
    }

    /// <summary>The character drawn under a point, as a range; null when no text is there.</summary>
    private static IUIAutomationTextRange? CharacterAt(IUIAutomationTextPattern pattern, ScreenPoint point)
    {
        var caret = pattern.RangeFromPoint(new PointOnScreen(point.X, point.Y));
        var after = caret.Clone();
        if (after.MoveEndpointByUnit(RangeEndpoint.End, TextUnit.Character, 1) == 1 && IsCharacterAt(after, point)) return after;
        var before = caret.Clone();
        if (before.MoveEndpointByUnit(RangeEndpoint.Start, TextUnit.Character, -1) == -1 && IsCharacterAt(before, point)) return before;
        return null;
    }

    /// <summary>
    /// Whether a range of one character has text, and is drawn where the point is. A paragraph's
    /// or a table cell's end mark is text: the point is on the document's text, on no word.
    /// </summary>
    private static bool IsCharacterAt(IUIAutomationTextRange character, ScreenPoint point) =>
        character.GetText(1) is { Length: > 0 }
        && BoxesOf(character).Any(box =>
            point.X >= box.Left - Slack && point.X <= box.Right + Slack && point.Y >= box.Top - Slack && point.Y <= box.Bottom + Slack);

    /// <summary>Where a range is drawn: a box for each line it is on, in the screen's pixels; none when it isn't drawn.</summary>
    private static List<(double Left, double Top, double Right, double Bottom)> BoxesOf(IUIAutomationTextRange range)
    {
        var numbers = range.GetBoundingRectangles() ?? [];
        var boxes = new List<(double, double, double, double)>();
        for (var i = 0; i + 3 < numbers.Length; i += 4)
            if (numbers[i + 2] > 0 && numbers[i + 3] > 0)
                boxes.Add((numbers[i], numbers[i + 1], numbers[i] + numbers[i + 2], numbers[i + 1] + numbers[i + 3]));
        return boxes;
    }

    /// <summary>A box of a range on the screen, in whole pixels, holding all of it.</summary>
    private static ScreenRect ScreenRectOf((double Left, double Top, double Right, double Bottom) box) =>
        new((int)Math.Floor(box.Left), (int)Math.Floor(box.Top), (int)Math.Ceiling(box.Right), (int)Math.Ceiling(box.Bottom));

    /// <summary>The stretches of a paragraph on the screen, as its text ranges give them.</summary>
    private sealed class RangePlaces(IUIAutomationTextRange paragraph) : IParagraphPlaces
    {
        public IReadOnlyList<ScreenRect> PlacesOf(int start, int length)
        {
            try
            {
                if (start < 0 || length <= 0 || RangeOf(start, length) is not { } range) return [];
                return [.. BoxesOf(range).Select(ScreenRectOf)];
            }
            catch (Exception)
            {
                // The program closed, or doesn't answer: nothing of it is drawn where it was.
                return [];
            }
        }

        /// <summary>The range of a stretch of the paragraph's text; null when the paragraph is shorter now.</summary>
        private IUIAutomationTextRange? RangeOf(int start, int length)
        {
            var range = paragraph.Clone();
            range.MoveEndpointByRange(RangeEndpoint.End, range, RangeEndpoint.Start);
            // On to the stretch's start: as many characters as the text before it, and one more for each that gives no text.
            var before = paragraph.Clone();
            for (var (moved, tries) = (0, 0); moved < start; tries++)
            {
                if (tries == MostTries || range.Move(TextUnit.Character, start - moved) == 0) return null;
                before.MoveEndpointByRange(RangeEndpoint.End, range, RangeEndpoint.Start);
                moved = (before.GetText(-1) ?? "").Length;
            }
            // Then its end, likewise.
            for (var (got, tries) = (0, 0); got < length; tries++)
            {
                if (tries == MostTries || range.MoveEndpointByUnit(RangeEndpoint.End, TextUnit.Character, length - got) == 0) return null;
                got = (range.GetText(-1) ?? "").Length;
            }
            return range;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(nint window, ref NativePoint point);

    [DllImport("user32.dll")]
    private static extern nint ChildWindowFromPointEx(nint parent, NativePoint point, uint flags);
}
