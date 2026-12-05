using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// Answers Explain and More. A Lookup that repeats a saved one is answered from the
/// Notebook, at once and free, and so is a More that was opened before. Anything else is
/// answered by the Meaning Engine and saved, with the cost of the call. The work runs to
/// its end whoever is listening: closing the panel in the middle of an answer doesn't
/// lose what was paid for, and a second request for an answer that is still being
/// written listens to the same answer.
/// </summary>
public sealed class LookupRunner(Engine engine, Notebook notebook) : IAsyncDisposable
{
    /// <summary>The replies being written, by what was asked: a <see cref="LookupKey"/> for Explain, a Lookup's id for More.</summary>
    private readonly Dictionary<object, Reply> _beingAnswered = [];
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
                reply.Work = Task.Run(() => RunToItsEndAsync(key, reply, () => WriteExplainReplyAsync(request, key, lead, reply)));
            }
        }
        return reply.ReadAsync(readerGone);
    }

    /// <summary>
    /// The events of More for a saved Lookup, from the first, as they come. Null when
    /// there is no such Lookup.
    /// </summary>
    /// <param name="readerGone">Stops this reader only; the call itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent>? MoreAsync(Guid lookupId, CancellationToken readerGone)
    {
        Reply reply;
        lock (_beingAnswered)
        {
            if (!_beingAnswered.TryGetValue(lookupId, out reply!))
            {
                if (notebook.FindForMore(lookupId) is not { } lookup) return null;
                _beingAnswered[lookupId] = reply = new Reply();
                reply.Work = Task.Run(() => RunToItsEndAsync(lookupId, reply, () => WriteMoreReplyAsync(lookup, reply)));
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
        await Task.WhenAll(running);   // none of them throws: see RunToItsEndAsync
        _closing.Dispose();
    }

    /// <summary>Runs the work that writes a reply, and ends the reply whatever happens to that work.</summary>
    private async Task RunToItsEndAsync(object asked, Reply reply, Func<Task> work)
    {
        try
        {
            await work();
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
            lock (_beingAnswered) _beingAnswered.Remove(asked);
            reply.Complete();
        }
    }

    /// <param name="lead">How many spaces the sentence as sent has before its first word.</param>
    private async Task WriteExplainReplyAsync(ExplainRequest request, LookupKey key, int lead, Reply reply)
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

        if (notebook.FindSaved(key) is { } saved)
        {
            reply.Add(ExplainEvent.Start(repeat: true));
            foreach (var (label, text) in saved.Explanation.Lines) reply.Add(Line(label, text, saved.Spans));
            // A More the reader opened before comes back with the Explanation.
            foreach (var (label, text) in saved.More?.Lines ?? []) reply.Add(MoreLine(label, text));
            try
            {
                notebook.RecordRepeat(saved.LookupId, request.Word, key.WordStart);
            }
            catch (SqliteException)
            {
                // The answer is on show and the Lookup is saved; only the count of this look is lost.
            }
            reply.Add(ExplainEvent.End(savedAs: saved.LookupId));
            return;
        }

        await RelayAsync(
            engine.ExplainAsync(request, _closing.Token), reply, (label, text) => Line(label, text),
            save: (answer, call) => notebook.Save(NewLookupFrom(request, key, new Explanation(answer.Lines)), call),
            madeFor: null);
    }

    private async Task WriteMoreReplyAsync(LookupForMore lookup, Reply reply)
    {
        if (lookup.More is { } saved)
        {
            reply.Add(ExplainEvent.Start(repeat: true));
            foreach (var (label, text) in saved.Lines) reply.Add(MoreLine(label, text));
            reply.Add(ExplainEvent.End(savedAs: lookup.LookupId));
            return;
        }

        await RelayAsync(
            engine.MoreAsync(lookup.SentText, lookup.ExplanationLanguage, lookup.Explanation, _closing.Token), reply, MoreLine,
            save: (more, call) =>
            {
                notebook.SaveMore(lookup.LookupId, lookup.AnswerId, more, call);
                return lookup.LookupId;
            },
            madeFor: lookup.LookupId);
    }

    /// <summary>
    /// Passes the Meaning Engine's answer on as the reply's events, saves a complete
    /// answer, and writes the call down in the ledger either way.
    /// </summary>
    /// <param name="asEvent">A line of the answer as the panel gets it.</param>
    /// <param name="save">Saves the complete answer with its call, and gives back the Lookup's id.</param>
    /// <param name="madeFor">The saved Lookup the call is for, when there is one already.</param>
    private async Task RelayAsync(
        IAsyncEnumerable<EngineOutput> answer, Reply reply, Func<string, string, ExplainEvent> asEvent,
        Func<LabelledAnswer, ModelCall, Guid> save, Guid? madeFor)
    {
        var started = false;
        await foreach (var output in answer)
        {
            switch (output)
            {
                case AnswerLine line:
                    if (!started) reply.Add(ExplainEvent.Start(repeat: false));
                    started = true;
                    reply.Add(asEvent(line.Label, line.Text));
                    break;
                case AnswerStartsOver:
                    reply.Add(ExplainEvent.Restart());
                    break;
                case AnswerEnded { Answer: null } ended:
                    if (ended.Call is not null) notebook.RecordModelCall(ended.Call, madeFor);
                    reply.Add(ExplainEvent.Notice(ended.Problem ?? ExplainEvent.Failed));
                    break;
                case AnswerEnded { Answer: { } complete, Call: { } call }:
                    reply.Add(ExplainEvent.End(savedAs: save(complete, call)));
                    break;
            }
        }
    }

    /// <summary>
    /// A line of More as the panel gets it. The Example comes without the model's [[ ]]
    /// marks, and says where the marked words are.
    /// </summary>
    private static ExplainEvent MoreLine(string label, string text)
    {
        if (label != "EXAMPLE") return ExplainEvent.Line(label, text);
        var (example, spans) = MarkedText.Read(text);
        return ExplainEvent.Line(label, example) with { Spans = [.. spans.Select(span => new[] { span.Start, span.Length })] };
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
