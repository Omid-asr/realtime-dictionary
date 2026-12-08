using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// Answers Explain, More and Another meaning. A Lookup that repeats a saved one is
/// answered from the Notebook, at once and free, and so is a More that was opened before.
/// Anything else is asked of the Meaning Engine, and what it answers is saved, with the
/// cost of the call; Another meaning is always asked of it. Only a real Explanation is
/// saved: the short answer for a plain name and the one line for a text that isn't
/// explained are remembered until the tray app closes, and pointing at them again is free
/// too. A saved Lookup whose answer on show is a name, because the reader rejected the
/// reading before it, is shown as a name: not saved, and with no More. The work runs to its
/// end whoever is listening: closing the panel in the middle of an answer doesn't lose what
/// was paid for, and a second request for an answer that is still being written listens to
/// the same answer. It answers Translate too, which is not a Lookup: a Translation is never
/// saved, but its work runs to its end in the same way.
/// </summary>
/// <remarks>
/// A Lookup is asked and saved in the Explanation Language chosen when it starts, and is a
/// repeat only of one saved in the same language. Every call to the Meaning Engine uses the
/// model chosen when it starts, whichever model wrote the answers before it. Before every
/// call, the month's cost is checked against the stop; what is answered from the Notebook
/// is never stopped.
/// </remarks>
public sealed class LookupRunner(Engine engine, Notebook notebook, AppChoices choices, ModelAccess access) : IAsyncDisposable
{
    /// <summary>The names and the one-line answers that are not saved, remembered until the tray app closes.</summary>
    private readonly UnsavedAnswers _unsaved = new();

    /// <summary>
    /// The replies being written, by what was asked: a <see cref="LookupKey"/> for Explain,
    /// an <see cref="AskedByLink"/> for More and for Another meaning.
    /// </summary>
    private readonly Dictionary<object, Reply> _beingAnswered = [];
    private readonly CancellationTokenSource _closing = new();

    /// <summary>The reply's events, from its first, as they come.</summary>
    /// <param name="readerGone">Stops this reader only; the Lookup itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent> ExplainAsync(ExplainRequest request, CancellationToken readerGone)
    {
        var lead = request.Sentence.Length - request.Sentence.TrimStart().Length;
        var key = new LookupKey(
            SentenceText.KeyOf(request.Sentence), choices.Now.ExplanationLanguage,
            request.WordStart - lead, request.Word.Length);

        return ReplyTo(key, reply => WriteExplainReplyAsync(request, key, lead, reply), readerGone);
    }

    /// <summary>
    /// The events of More for a saved Lookup, from the first, as they come. Null when
    /// there is no such Lookup, or its answer on show is a name: More is not asked of a name.
    /// </summary>
    /// <param name="readerGone">Stops this reader only; the call itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent>? MoreAsync(Guid lookupId, CancellationToken readerGone)
    {
        if (notebook.FindForMore(lookupId) is not { } lookup || lookup.Explanation.IsName) return null;
        // By the answer: a More still being written for an answer the reader has rejected
        // since is not the More of the answer that took its place.
        return ReplyTo(new AskedByLink("more", lookup.AnswerId), reply => WriteMoreReplyAsync(lookup, reply), readerGone);
    }

    /// <summary>
    /// The events of Another meaning for a saved Lookup or a remembered name, from the
    /// first, as they come: the answer on show is marked rejected, and the next most likely
    /// reading is asked for. Null when there is no such Lookup or name.
    /// </summary>
    /// <param name="readerGone">Stops this reader only; the call itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent>? AnotherMeaningAsync(Guid lookupId, CancellationToken readerGone)
    {
        var asked = new AskedByLink("another-meaning", lookupId);
        if (notebook.FindForAnotherMeaning(lookupId) is { } lookup)
            return ReplyTo(asked, reply => WriteAnotherMeaningReplyAsync(lookup, reply), readerGone);
        if (_unsaved.Find(lookupId) is { } name)
            return ReplyTo(asked, reply => WriteAnotherMeaningOfNameAsync(name, reply), readerGone);
        return null;
    }

    /// <summary>
    /// The events of a Translation, from the first, as they come. No two readers share one.
    /// Like a Lookup's, its work runs to its end when the reader goes (the panel closed, or
    /// another answer took its place), though nothing of it is kept: a call stopped half way
    /// is still billed for what it wrote, and only a whole one says what that was, so the
    /// month's cost stays true.
    /// </summary>
    /// <param name="readerGone">Stops this reader only; the call itself goes on.</param>
    public IAsyncEnumerable<ExplainEvent> TranslateAsync(TranslateRequest request, CancellationToken readerGone) =>
        ReplyTo(new object(), reply => WriteTranslationAsync(request, reply), readerGone);

    /// <summary>
    /// The reply to what was asked: the one already being written, or a new one whose
    /// writing starts now.
    /// </summary>
    /// <param name="write">Writes a new reply to its end.</param>
    private IAsyncEnumerable<ExplainEvent> ReplyTo(object asked, Func<Reply, Task> write, CancellationToken readerGone)
    {
        Reply reply;
        lock (_beingAnswered)
        {
            if (!_beingAnswered.TryGetValue(asked, out reply!))
            {
                _beingAnswered[asked] = reply = new Reply();
                reply.Work = Task.Run(() => RunToItsEndAsync(asked, reply, () => write(reply)));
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

    /// <summary>
    /// Writes the reply to Explain: the answer saved or remembered that this repeats, or a
    /// new answer, which is saved when it is a real Explanation.
    /// </summary>
    /// <param name="lead">How many spaces the sentence as sent has before its first word.</param>
    private async Task WriteExplainReplyAsync(ExplainRequest request, LookupKey key, int lead, Reply reply)
    {
        // A saved Lookup first: a one-line answer remembered for its sentence since is about
        // the other words of that sentence.
        if (notebook.FindSaved(key) is { } saved)
        {
            reply.Add(ExplainEvent.Start(repeat: true, key.ExplanationLanguage));
            foreach (var (label, text) in saved.Explanation.Lines) reply.Add(ExplanationLine(key, lead, label, text, saved.Spans));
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
            reply.Add(saved.Explanation.IsName ? ExplainEvent.EndNotSaved(saved.LookupId) : ExplainEvent.End(savedAs: saved.LookupId));
            return;
        }

        if (_unsaved.Find(key) is { } remembered)
        {
            reply.Add(ExplainEvent.Start(repeat: true, key.ExplanationLanguage));
            foreach (var (label, text) in remembered.Answer.Lines) reply.Add(ExplanationLine(key, lead, label, text, remembered.Spans));
            reply.Add(ExplainEvent.EndNotSaved(remembered.Id));
            return;
        }

        await RelayAsync(
            engine.ExplainAsync(request, key.ExplanationLanguage, choices.Model, _closing.Token), reply,
            key.ExplanationLanguage, (label, text) => ExplanationLine(key, lead, label, text),
            keep: (answer, call) =>
            {
                if (answer.Line(AnswerShape.NoExplanation) is { Length: > 0 } why)
                {
                    notebook.RecordModelCall(call);
                    // Only the line: whatever the model wrote after it is not an Explanation of this text.
                    _unsaved.RememberNoExplanation(key, new LabelledAnswer([(AnswerShape.NoExplanation, why)]), call);
                    return ExplainEvent.EndNotSaved(rememberedAs: null);
                }
                var explanation = new Explanation(answer.Lines);
                if (explanation.IsName)
                {
                    notebook.RecordModelCall(call);
                    return ExplainEvent.EndNotSaved(_unsaved.RememberName(request, key, lead, explanation, call).Id);
                }
                return ExplainEvent.End(savedAs: notebook.Save(NewLookupFrom(request, key, explanation), call));
            },
            madeFor: null);
    }

    /// <summary>Writes the reply to More: the More saved under the answer on show, or a new one, which is saved.</summary>
    private async Task WriteMoreReplyAsync(LookupForMore lookup, Reply reply)
    {
        if (lookup.More is { } saved)
        {
            reply.Add(ExplainEvent.Start(repeat: true, lookup.ExplanationLanguage));
            foreach (var (label, text) in saved.Lines) reply.Add(MoreLine(label, text));
            reply.Add(ExplainEvent.End(savedAs: lookup.LookupId));
            return;
        }

        await RelayAsync(
            engine.MoreAsync(lookup.SentText, lookup.ExplanationLanguage, lookup.Explanation, choices.Model, _closing.Token),
            reply, lookup.ExplanationLanguage, MoreLine,
            keep: (more, call) =>
            {
                notebook.SaveMore(lookup.LookupId, lookup.AnswerId, more, call);
                return ExplainEvent.End(savedAs: lookup.LookupId);
            },
            madeFor: lookup.LookupId);
    }

    /// <summary>
    /// Writes the reply to Another meaning: marks the answer on show rejected, and asks for
    /// the next most likely Sense; at the stop, it does neither. A new Explanation is saved as the Lookup's answer, and a
    /// name too, so that the Lookup keeps every answer it got; but a name is shown as a name,
    /// not saved. The one line saying the sentence allows no other reading saves nothing
    /// but its call.
    /// </summary>
    private async Task WriteAnotherMeaningReplyAsync(LookupForAnotherMeaning lookup, Reply reply)
    {
        await RelayAsync(
            engine.AnotherMeaningAsync(
                lookup.SentText, lookup.Key.ExplanationLanguage, lookup.Answers, choices.Model, _closing.Token), reply,
            lookup.Key.ExplanationLanguage,
            // The saved sentence has no spaces before its first word.
            (label, text) => ExplanationLine(lookup.Key, lead: 0, label, text),
            keep: (answer, call) =>
            {
                if (answer.Line(AnswerShape.NoOtherReading).Length > 0)
                {
                    notebook.RecordModelCall(call, lookup.LookupId);
                    return ExplainEvent.End(savedAs: lookup.LookupId);
                }
                var explanation = new Explanation(answer.Lines);
                notebook.SaveAnotherAnswer(lookup.LookupId, lookup.Key, explanation, call);
                return explanation.IsName ? ExplainEvent.EndNotSaved(lookup.LookupId) : ExplainEvent.End(savedAs: lookup.LookupId);
            },
            madeFor: lookup.LookupId,
            // The click is the reader's judgement of the answer, whatever comes of asking for another;
            // but at the stop nothing is asked, and the answer stays as it was, to be asked about next month.
            beforeAsking: () => notebook.RejectAnswerOnShow(lookup.LookupId));
    }

    /// <summary>
    /// Writes the reply to Another meaning of a remembered name: the next most likely
    /// reading is asked for, with the name and any answer rejected before it. When that
    /// reading is a real Explanation, the Lookup is saved now, with the answers it replaces
    /// marked rejected before it. Another name is remembered in place of the first; the one
    /// line saying the sentence allows no other reading leaves the name as it was.
    /// </summary>
    private async Task WriteAnotherMeaningOfNameAsync(UnsavedAnswer name, Reply reply)
    {
        var request = name.Request!;
        var rejected = name.AllRejected;

        await RelayAsync(
            engine.AnotherMeaningAsync(
                Engine.SentTextFor(request, name.Key.ExplanationLanguage), name.Key.ExplanationLanguage,
                rejected.Select(answer => answer.Explanation), choices.Model, _closing.Token),
            reply, name.Key.ExplanationLanguage, (label, text) => ExplanationLine(name.Key, name.Lead, label, text),
            keep: (answer, call) =>
            {
                var explanation = new Explanation(answer.Lines);
                if (answer.Line(AnswerShape.NoOtherReading).Length > 0 || explanation.IsName)
                {
                    notebook.RecordModelCall(call);
                    if (explanation.IsName) _unsaved.ReplaceName(name, explanation, call);
                    return ExplainEvent.EndNotSaved(name.Id);
                }
                var savedAs = notebook.Save(NewLookupFrom(request, name.Key, explanation) with { RejectedBefore = rejected }, call);
                _unsaved.Forget(name.Id!.Value);
                return ExplainEvent.End(savedAs);
            },
            madeFor: null);
    }

    /// <summary>
    /// Writes the reply to Translate: one notice, and no call, for a text longer than one
    /// Translation takes; otherwise the Translation, which is not saved, though its call is.
    /// The panel's own words are in the Explanation Language; the Translation is in Persian.
    /// </summary>
    private async Task WriteTranslationAsync(TranslateRequest request, Reply reply)
    {
        if (request.IsTooLong)
        {
            reply.Add(ExplainEvent.Notice(ExplainEvent.TooLong));
            return;
        }

        await RelayAsync(
            engine.TranslateAsync(request, choices.Model, _closing.Token), reply, choices.Now.ExplanationLanguage, ExplainEvent.Line,
            keep: (_, call) =>
            {
                notebook.RecordModelCall(call);
                return ExplainEvent.EndNotSaved(rememberedAs: null);
            },
            madeFor: null);
    }

    /// <summary>
    /// Passes the Meaning Engine's answer on as the reply's events, keeps a complete answer,
    /// and writes the call down in the ledger either way. When the month's cost has reached
    /// the stop, nothing is asked, and the reply is the one notice that says so.
    /// </summary>
    /// <param name="language">
    /// The Explanation Language, which the reply's start says: the language of an Explanation,
    /// and of the panel's own words beside a Translation, which is Persian in either.
    /// </param>
    /// <param name="asEvent">A line of the answer as the panel gets it.</param>
    /// <param name="keep">
    /// Saves or remembers the complete answer, writes its call down, and gives back the
    /// reply's end, which says what became of the answer.
    /// </param>
    /// <param name="madeFor">The saved Lookup the call is for, when there is one already.</param>
    /// <param name="beforeAsking">What is done only once the call will be made, before it is.</param>
    private async Task RelayAsync(
        IAsyncEnumerable<EngineOutput> answer, Reply reply, string language, Func<string, string, ExplainEvent> asEvent,
        Func<LabelledAnswer, ModelCall, ExplainEvent> keep, Guid? madeFor, Action? beforeAsking = null)
    {
        if (access.WhyNoCall() is { } stopped)
        {
            reply.Add(ExplainEvent.Notice(stopped));
            return;
        }
        beforeAsking?.Invoke();

        var started = false;
        await foreach (var output in answer)
        {
            switch (output)
            {
                case AnswerLine line:
                    if (!started) reply.Add(ExplainEvent.Start(repeat: false, language));
                    started = true;
                    reply.Add(asEvent(line.Label, line.Text));
                    break;
                case AnswerStartsOver:
                    reply.Add(ExplainEvent.Restart());
                    break;
                case AnswerEnded { Answer: null } ended:
                    var problem = ended.Problem ?? ExplainEvent.Failed;
                    if (ended.Call is not null) notebook.RecordModelCall(ended.Call, madeFor);
                    reply.Add(ExplainEvent.Notice(problem));
                    // No call was made without a key: then nothing was learned of the company.
                    if (ended.Call is not null) access.CallEnded(ended.Call.Company, problem);
                    break;
                case AnswerEnded { Answer: { } complete, Call: { } call }:
                    reply.Add(keep(complete, call));
                    access.CallEnded(call.Company, problem: null);
                    break;
            }
        }
    }

    /// <summary>
    /// A line of an Explanation as the panel gets it. Two of them carry more than the
    /// model's words: HIGHLIGHT says where its words are in the sentence, and KIND has the
    /// kind in the Explanation Language.
    /// </summary>
    /// <param name="lead">How many spaces the sentence the panel has carries before its first word.</param>
    /// <param name="savedSpans">Where the HIGHLIGHT words are, when the Notebook already says so.</param>
    private static ExplainEvent ExplanationLine(
        LookupKey key, int lead, string label, string text, IReadOnlyList<(int Start, int Length)>? savedSpans = null) => label switch
    {
        "HIGHLIGHT" => ExplainEvent.Line(label, text) with
        {
            Spans = [.. (savedSpans ?? SentenceText.HighlightSpans(key.SentenceKey, text, key.WordStart, key.WordLength))
                .Select(span => new[] { span.Start + lead, span.Length })],
        },
        "KIND" => ExplainEvent.Line(label, text) with { Shown = KindLabels.In(key.ExplanationLanguage, text) },
        _ => ExplainEvent.Line(label, text),
    };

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
        var lookup = new NewLookup
        {
            Key = key,
            PointedWord = request.Word,
            Sentence = request.Sentence.Trim(),
            SentText = Engine.SentTextFor(request, key.ExplanationLanguage),
            Explanation = explanation,
            PageAddress = null,
            PageTitle = "",
            Website = "",
            ReadingApp = request.ReadingApp?.Name ?? request.Browser,
            StartedBy = request.Trigger,
        };
        // A reading app's Lookup goes to its book's Reading Source, or to General when the app gave no title.
        if (request.ReadingApp is { } app)
            return lookup with { BookTitle = app.Title?.Trim() is { Length: > 0 } title ? Shortened(title, Notebook.SourceNameLength) : null };

        var address = ReadingSourceAddress.Of(request.PageUrl)!;
        return lookup with
        {
            PageAddress = address,
            PageTitle = Shortened(request.PageTitle.Trim(), 300),
            Website = Shortened(request.Site.Trim() is { Length: > 0 } site ? site : new Uri(address).Host, 255),
        };

        static string Shortened(string text, int length) => text.Length > length ? text[..length] : text;
    }

    /// <summary>
    /// What one of the two links under an answer asks for: "more", of which answer; or
    /// "another-meaning", of which Lookup or remembered name.
    /// </summary>
    private sealed record AskedByLink(string Operation, Guid Id);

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
