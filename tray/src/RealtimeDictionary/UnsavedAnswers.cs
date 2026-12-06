using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// An answer the Notebook does not keep, remembered until the tray app closes.
/// </summary>
/// <param name="Id">What "Not this meaning?" asks by; null for the one line of a text not explained.</param>
/// <param name="Key">The sentence and the word first pointed at.</param>
/// <param name="Request">What Explain was asked; null for the one line of a text not explained.</param>
/// <param name="Lead">How many spaces the sentence of <paramref name="Request"/> has before its first word.</param>
/// <param name="Answer">The answer on show.</param>
/// <param name="Call">The model call that wrote it.</param>
/// <param name="Spans">Where its HIGHLIGHT words are in the sentence; null when it is about the whole sentence.</param>
/// <param name="Rejected">The answers the reader rejected before it, the first one first.</param>
public sealed record UnsavedAnswer(
    Guid? Id, LookupKey Key, ExplainRequest? Request, int Lead, LabelledAnswer Answer, ModelCall Call,
    IReadOnlyList<(int Start, int Length)>? Spans, IReadOnlyList<RejectedAnswer> Rejected)
{
    /// <summary>Every answer of this word so far, as the Notebook keeps a rejected one: those rejected, then this one.</summary>
    public IReadOnlyList<RejectedAnswer> AllRejected =>
        [.. Rejected, new RejectedAnswer(new Explanation(Answer.Lines), Call.Company, Call.Model, Call.Effort)];
}

/// <summary>
/// The answers that are not saved, because the Notebook is for Expressions to learn: the
/// short answer for a plain name, and the one line for a text that isn't English or is no
/// language at all. They are remembered until the tray app closes, so pointing at the same
/// thing again is free.
/// </summary>
public sealed class UnsavedAnswers
{
    private readonly Lock _oneAtATime = new();
    private readonly List<UnsavedAnswer> _remembered = [];

    /// <summary>
    /// The answer that pointing at this word shows: one about the whole sentence, or a
    /// name's whose words include this one. Null when there is none.
    /// </summary>
    public UnsavedAnswer? Find(LookupKey key)
    {
        lock (_oneAtATime)
        {
            return _remembered.LastOrDefault(answer =>
                answer.Key.SentenceKey == key.SentenceKey
                && answer.Key.ExplanationLanguage == key.ExplanationLanguage
                && (answer.Spans is null || SentenceText.Overlap(answer.Spans, [(key.WordStart, key.WordLength)])));
        }
    }

    /// <summary>The name remembered by this id, or null.</summary>
    public UnsavedAnswer? Find(Guid id)
    {
        lock (_oneAtATime) return _remembered.Find(answer => answer.Id == id);
    }

    /// <summary>Remembers the short answer for a plain name, and gives back what it is remembered as.</summary>
    /// <param name="lead">How many spaces the sentence of the request has before its first word.</param>
    public UnsavedAnswer RememberName(ExplainRequest request, LookupKey key, int lead, Explanation name, ModelCall call)
    {
        var answer = new UnsavedAnswer(Guid.CreateVersion7(), key, request, lead, name, call, SpansOf(name, key), []);
        lock (_oneAtATime) _remembered.Add(answer);
        return answer;
    }

    /// <summary>Remembers the one line for a text that isn't explained: any word of the sentence gets it.</summary>
    public void RememberNoExplanation(LookupKey key, LabelledAnswer line, ModelCall call)
    {
        lock (_oneAtATime) _remembered.Add(new UnsavedAnswer(null, key, null, 0, line, call, null, []));
    }

    /// <summary>
    /// Puts another name in place of a remembered one, which the reader rejected: from now
    /// on it is the one shown, under the same id.
    /// </summary>
    public void ReplaceName(UnsavedAnswer rejected, Explanation name, ModelCall call)
    {
        var spans = SpansOf(name, rejected.Key);
        lock (_oneAtATime)
        {
            var at = _remembered.FindIndex(answer => answer.Id == rejected.Id);
            if (at < 0) return;
            _remembered[at] = rejected with { Answer = name, Call = call, Spans = spans, Rejected = rejected.AllRejected };
        }
    }

    /// <summary>Where the HIGHLIGHT words of a name are in the sentence of the word pointed at.</summary>
    private static IReadOnlyList<(int Start, int Length)> SpansOf(Explanation name, LookupKey key) =>
        SentenceText.HighlightSpans(key.SentenceKey, name.Highlight, key.WordStart, key.WordLength);

    /// <summary>Forgets a remembered name: the Notebook has the Lookup of that word now.</summary>
    public void Forget(Guid id)
    {
        lock (_oneAtATime) _remembered.RemoveAll(answer => answer.Id == id);
    }
}
