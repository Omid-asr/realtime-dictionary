using System.Text;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// Reads a Translation. The model writes nothing but the Persian text, without labels, so
/// every piece is the next piece of the answer's one line, given out as it comes, line ends
/// and all: they part its paragraphs. The spaces and line ends before its first word and after
/// its last are left out.
/// </summary>
public sealed class TranslationReader : IAnswerReader
{
    /// <summary>The label the Translation's one line carries, in the reply and in the panel.</summary>
    public const string Label = "IN PERSIAN";

    private readonly StringBuilder _text = new();   // what has been given out
    private readonly StringBuilder _held = new();   // spaces that may turn out to be the last characters

    public LabelledAnswer? Result { get; private set; }

    public IEnumerable<EngineOutput> Read(string text)
    {
        _held.Append(text);
        var ready = _held.ToString();
        if (_text.Length == 0) ready = ready.TrimStart();
        var shown = ready.TrimEnd();
        _held.Clear().Append(ready, shown.Length, ready.Length - shown.Length);
        if (shown.Length == 0) yield break;
        _text.Append(shown);
        yield return new AnswerLine(Label, shown);
    }

    public IEnumerable<EngineOutput> Finish()
    {
        Result = _text.Length > 0 ? new LabelledAnswer([(Label, _text.ToString())]) : null;
        return [];
    }
}
