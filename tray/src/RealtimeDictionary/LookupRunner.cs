using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// Answers Explain. A Lookup that repeats a saved one is answered from the Notebook, at
/// once and free. Any other is answered by the Meaning Engine and saved, with the cost of
/// the call. The work runs to its end whoever is listening: closing the panel in the
/// middle of an answer doesn't lose a Lookup that was paid for, and a second request for
/// a Lookup that is still being answered listens to the same answer.
/// </summary>
public sealed class LookupRunner(Engine engine, Notebook notebook) : IAsyncDisposable
{
    private readonly Dictionary<LookupKey, Reply> _beingAnswered = [];
    private readonly CancellationTokenSource _closing = new();

    /// <summary>The reply's events, from its first, as they come.</summary>
    /// <param name="readerGone">Stops this reader only; the Lookup itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent> ExplainAsync(ExplainRequest request, CancellationToken readerGone)
    {
        var lead = request.Sentence.Length - request.Sentence.TrimStart().Length;
        var key = new LookupKey(
            SentenceText.KeyOf(request.Sentence), MeaningEngineSetup.ExplanationLanguage,
            request.WordStart - lead, request.Word.Length);

        Reply reply;
        lock (_beingAnswered)
        {
            if (!_beingAnswered.TryGetValue(key, out reply!))
            {
                _beingAnswered[key] = reply = new Reply();
                reply.Work = Task.Run(() => AnswerAsync(request, key, lead, reply));
            }
        }
        return reply.ReadAsync(readerGone);
    }

    /// <summary>Ends the calls still running and waits until their cost is written down.</summary>
    public async ValueTask DisposeAsync()
    {
        _closing.Cancel();
        Task[] running;
        lock (_beingAnswered) running = [.. _beingAnswered.Values.Select(reply => reply.Work)];
        await Task.WhenAll(running);   // none of them throws: see AnswerAsync
        _closing.Dispose();
    }

    /// <param name="lead">How many spaces the sentence as sent has before its first word.</param>
    private async Task AnswerAsync(ExplainRequest request, LookupKey key, int lead, Reply reply)
    {
        // A line as the panel gets it: two of them carry more than the model's words.
        ExplainEvent Line(string label, string text, IReadOnlyList<(int Start, int Length)>? savedSpans = null) => label switch
        {
            "HIGHLIGHT" => ExplainEvent.Line(label, text) with
            {
                Spans = [.. (savedSpans ?? SentenceText.HighlightSpans(key.SentenceKey, text, key.WordStart, key.WordLength))
                    .Select(span => new[] { span.Start + lead, span.Length })],
            },
            "KIND" => ExplainEvent.Line(label, text) with { Shown = KindLabels.In(key.ExplanationLanguage, text) },
            _ => ExplainEvent.Line(label, text),
        };

        try
        {
            if (notebook.FindSaved(key) is var (lookupId, saved, spans))
            {
                reply.Add(ExplainEvent.Start(repeat: true));
                foreach (var (label, text) in saved.Lines) reply.Add(Line(label, text, spans));
                try
                {
                    notebook.RecordRepeat(lookupId, request.Word, key.WordStart);
                }
                catch (SqliteException)
                {
                    // The answer is on show and the Lookup is saved; only the count of this look is lost.
                }
                reply.Add(ExplainEvent.End(savedAs: lookupId));
                return;
            }

            var started = false;
            await foreach (var output in engine.ExplainAsync(request, _closing.Token))
            {
                switch (output)
                {
                    case AnswerLine line:
                        if (!started) reply.Add(ExplainEvent.Start(repeat: false));
                        started = true;
                        reply.Add(Line(line.Label, line.Text));
                        break;
                    case AnswerStartsOver:
                        reply.Add(ExplainEvent.Restart());
                        break;
                    case AnswerEnded { Explanation: null } ended:
                        if (ended.Call is not null) notebook.RecordModelCall(ended.Call);
                        reply.Add(ExplainEvent.Notice(ended.Problem ?? ExplainEvent.Failed));
                        break;
                    case AnswerEnded { Explanation: { } explanation, Call: { } call }:
                        reply.Add(ExplainEvent.End(savedAs: notebook.Save(NewLookupFrom(request, key, explanation), call)));
                        break;
                }
            }
        }
        catch (Exception)
        {
            // Most likely the Notebook can't be read or written (a full disk, a locked file).
            // Nobody waits for this work, so whatever went wrong ends here, with a reply that
            // says so: an answer already on show stays, it just isn't saved.
            reply.Add(reply.HasLines ? ExplainEvent.End(savedAs: null) : ExplainEvent.Notice(ExplainEvent.Failed));
        }
        finally
        {
            lock (_beingAnswered) _beingAnswered.Remove(key);
            reply.Complete();
        }
    }

    private static NewLookup NewLookupFrom(ExplainRequest request, LookupKey key, Explanation explanation)
    {
        var address = ReadingSourceAddress.Of(request.PageUrl)!;
        return new NewLookup
        {
            Key = key,
            PointedWord = request.Word,
            Sentence = request.Sentence.Trim(),
            SentText = Engine.SentTextFor(request),
            Explanation = explanation,
            PageAddress = address,
            PageTitle = Shortened(request.PageTitle.Trim(), 300),
            Website = Shortened(request.Site.Trim() is { Length: > 0 } site ? site : new Uri(address).Host, 255),
            ReadingApp = request.Browser,
            StartedBy = request.Trigger,
        };

        static string Shortened(string text, int length) => text.Length > length ? text[..length] : text;
    }

    /// <summary>
    /// One reply while it is being written. Any number of readers can follow it; each gets
    /// every event from the first, also when it starts reading late.
    /// </summary>
    private sealed class Reply
    {
        private readonly List<ExplainEvent> _events = [];
        private TaskCompletionSource _more = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _complete;

        /// <summary>The work that writes this reply.</summary>
        public Task Work { get; set; } = Task.CompletedTask;

        public bool HasLines
        {
            get { lock (_events) return _events.Exists(e => e.Type == "line"); }
        }

        public void Add(ExplainEvent e)
        {
            lock (_events) _events.Add(e);
            Wake();
        }

        public void Complete()
        {
            lock (_events) _complete = true;
            Wake();
        }

        public async IAsyncEnumerable<ExplainEvent> ReadAsync([EnumeratorCancellation] CancellationToken cancel)
        {
            for (var read = 0; ;)
            {
                ExplainEvent[] ready;
                bool complete;
                Task more;
                lock (_events)
                {
                    ready = [.. _events.Skip(read)];
                    complete = _complete;
                    more = _more.Task;
                }
                foreach (var e in ready) yield return e;
                read += ready.Length;
                if (ready.Length > 0) continue;
                if (complete) yield break;
                await more.WaitAsync(cancel);
            }
        }

        private void Wake()
        {
            TaskCompletionSource waiting;
            lock (_events) (waiting, _more) = (_more, new(TaskCreationOptions.RunContinuationsAsynchronously));
            waiting.SetResult();
        }
    }
}
