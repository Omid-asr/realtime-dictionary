namespace RealtimeDictionary.MeaningEngine;

/// <summary>Reads one answer as the model writes it, and gives out what is ready to show.</summary>
public interface IAnswerReader
{
    /// <summary>Takes the next piece of the model's text and gives back what is ready to show.</summary>
    IEnumerable<EngineOutput> Read(string text);

    /// <summary>Call when the model's text has ended.</summary>
    IEnumerable<EngineOutput> Finish();

    /// <summary>The complete answer, once <see cref="Finish"/> has run; null when the model gave none.</summary>
    LabelledAnswer? Result { get; }
}

/// <summary>
/// Turns the model's text into the lines of an answer and applies the guards for the
/// model's rare format slips, so that what is shown and what is saved are the same
/// lines: the [[ ]] marks are taken out of HIGHLIGHT, a Persian equivalent that contains
/// Latin letters is dropped, lines without a known label are ignored, and when the model
/// writes its answer more than once, the last complete one is kept. The marks in an
/// EXAMPLE line stay: they are saved with it, and say where to light it up when shown.
/// </summary>
public sealed class AnswerReader(AnswerShape shape) : IAnswerReader
{
    private readonly LabelledLineReader _lines = new(shape);

    private readonly List<(string Label, string Text)> _answer = [];   // the answer being written, as shown
    private readonly HashSet<string> _written = [];                    // the labels the model wrote in it
    private LabelledAnswer? _lastComplete;                             // an earlier, complete copy of the answer

    /// <summary>The complete answer, once <see cref="Finish"/> has run; null when the model gave none.</summary>
    public LabelledAnswer? Result { get; private set; }

    /// <summary>Takes the next piece of the model's text and gives back what is ready to show.</summary>
    public IEnumerable<EngineOutput> Read(string text) => Guarded(_lines.Read(text));

    /// <summary>Call when the model's text has ended.</summary>
    public IEnumerable<EngineOutput> Finish()
    {
        foreach (var output in Guarded(_lines.Finish())) yield return output;

        if (IsComplete)
        {
            Result = new LabelledAnswer([.. _answer]);
        }
        else if (_lastComplete is not null)
        {
            // The model began again and did not finish: the earlier answer goes back on show.
            Result = _lastComplete;
            yield return new AnswerStartsOver();
            foreach (var (label, line) in _lastComplete.Lines) yield return new AnswerLine(label, line);
        }
    }

    private bool IsComplete => shape.IsCompleteWith(_written);

    private IEnumerable<EngineOutput> Guarded(IEnumerable<LinePiece> pieces)
    {
        foreach (var piece in pieces)
        {
            if (piece.First && _written.Contains(piece.Label))
            {
                // A label for the second time: the model is writing its answer again.
                if (IsComplete) _lastComplete = new LabelledAnswer([.. _answer]);
                _answer.Clear();
                _written.Clear();
                yield return new AnswerStartsOver();
            }
            _written.Add(piece.Label);

            var text = piece.Label switch
            {
                "HIGHLIGHT" => piece.Text.Replace("[[", "").Replace("]]", "").Trim(),
                "EQUIVALENTS" => WithoutLatinEquivalents(piece.Text),
                _ => piece.Text,
            };
            if (text.Length == 0) continue;

            var at = _answer.FindIndex(line => line.Label == piece.Label);
            if (at < 0) _answer.Add((piece.Label, text));
            else _answer[at] = (piece.Label, _answer[at].Text + text);
            yield return new AnswerLine(piece.Label, text);
        }
    }

    /// <summary>The equivalents, separated by the Persian comma, without those that hold a Latin letter.</summary>
    private static string WithoutLatinEquivalents(string equivalents) => string.Join("، ",
        equivalents.Split(['،', ','], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(equivalent => !equivalent.Any(IsLatinLetter)));

    /// <summary>Basic Latin up to Latin Extended-B: "a", "é", "ß".</summary>
    private static bool IsLatinLetter(char c) => c < '\u0250' && char.IsLetter(c);
}
