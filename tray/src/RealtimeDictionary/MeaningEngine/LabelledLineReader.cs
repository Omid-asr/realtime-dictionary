using System.Text;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// A labelled line of an answer, or the next piece of one. <paramref name="First"/> says
/// that the piece begins its line.
/// </summary>
public readonly record struct LinePiece(string Label, string Text, bool First);

/// <summary>
/// Turns the model's text, which arrives in arbitrary pieces, into the labelled lines
/// of an answer. Short lines come out whole, once their line has ended. The two long
/// lines come out piece by piece, so the reader can start reading before they finish.
/// Lines without a known label are ignored.
/// </summary>
public sealed class LabelledLineReader
{
    private static readonly string[] Labels =
        ["EXPRESSION", "HIGHLIGHT", "PRONUNCIATION", "KIND", "MEANING", "EQUIVALENTS", "IN THIS SENTENCE"];

    private static readonly HashSet<string> StreamedInPieces = ["MEANING", "IN THIS SENTENCE"];

    private readonly StringBuilder _line = new();
    private string? _label;      // set once the current line's label has been read
    private bool _ignore;        // the current line has no known label
    private bool _started;       // a streamed line has given out its first piece

    /// <summary>Takes the next piece of the model's text and gives back what is ready to show.</summary>
    public IEnumerable<LinePiece> Read(string text)
    {
        foreach (var c in text)
        {
            if (c == '\n')
            {
                if (EndLine() is { } piece) yield return piece;
                continue;
            }
            if (_ignore) continue;
            _line.Append(c);
            if (_label is null) FindLabel();
        }
        if (FlushStreamed() is { } ready) yield return ready;
    }

    /// <summary>Call when the model's text has ended, to get a last line that had no line end.</summary>
    public IEnumerable<LinePiece> Finish()
    {
        if (EndLine() is { } piece) yield return piece;
    }

    private void FindLabel()
    {
        var soFar = _line.ToString();
        var colon = soFar.IndexOf(':');
        if (colon < 0)
        {
            // Not a label any more once it is longer than every label, or matches none of them.
            if (!Labels.Any(l => l.StartsWith(soFar, StringComparison.Ordinal))) _ignore = true;
            return;
        }
        var label = soFar[..colon];
        if (!Labels.Contains(label)) { _ignore = true; return; }
        _label = label;
        _line.Remove(0, colon + 1);
    }

    private LinePiece? FlushStreamed()
    {
        if (_label is null || !StreamedInPieces.Contains(_label)) return null;
        var text = _line.ToString();
        if (!_started) text = text.TrimStart();
        if (text.Length == 0) return null;
        // A trailing space is held back: it may be the line's last character, to be trimmed.
        var keep = text.Length - text.TrimEnd().Length;
        if (keep == text.Length) return null;
        _line.Clear().Append(text, text.Length - keep, keep);
        var first = !_started;
        _started = true;
        return new LinePiece(_label, text[..^keep], first);
    }

    private LinePiece? EndLine()
    {
        LinePiece? piece = null;
        if (_label is not null)
        {
            var text = _line.ToString();
            text = _started ? text.TrimEnd() : text.Trim();
            if (text.Length > 0) piece = new LinePiece(_label, text, First: !_started);
        }
        _line.Clear();
        _label = null;
        _ignore = false;
        _started = false;
        return piece;
    }
}
