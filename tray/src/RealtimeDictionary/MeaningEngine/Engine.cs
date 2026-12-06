using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>What the trial of a model being added came to.</summary>
/// <param name="Added">The model, ready to be added, with the reasoning setting its company took; null when the trial failed.</param>
/// <param name="Answer">The trial's answer; null when there is none.</param>
/// <param name="Call">The call for the cost ledger; null when none was made.</param>
/// <param name="Why">What went wrong, as <see cref="OtherCompanyProblem"/> names it; null when nothing did.</param>
public sealed record Trial(AddedModel? Added, LabelledAnswer? Answer, ModelCall? Call, string? Why);

/// <summary>
/// Asks the model the reader chose what an Expression means in its sentence, or for the
/// Persian of a text the reader selected, and gives the answer back as it is written. Every
/// answer ends with what the call cost. Claude's models are asked through Anthropic's own API,
/// with the setup they were tested with; another company's through the OpenAI-style API
/// (<see cref="OpenAiStyle"/>), with the same instructions and the same reader's turn, and
/// without what only Anthropic has (the cache marks, the refusal fallback).
/// </summary>
/// <param name="keys">Anthropic's key.</param>
/// <param name="others">The other companies' keys.</param>
/// <param name="othersHttp">How the other companies are reached.</param>
public sealed class Engine(ApiKeyStore keys, OtherModels others, HttpClient claudeHttp, HttpClient othersHttp, TimeProvider clock)
{
    /// <summary>An answer takes about three seconds; one that takes this long is not coming.</summary>
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The Translation of a few pages takes a minute or two.</summary>
    private static readonly TimeSpan TranslationTimeout = TimeSpan.FromMinutes(5);

    private const string ExplainOperation = "Operation: Explain\n";

    /// <summary>The Explanation Language, as it goes into the request.</summary>
    private static string LanguageLine(string explanationLanguage) => $"Explanation Language: {explanationLanguage}";

    /// <summary>The exact text sent to the model as the reader's turn. Saved with the Lookup.</summary>
    public static string SentTextFor(ExplainRequest request, string explanationLanguage) =>
        $"{ExplainOperation}{LanguageLine(explanationLanguage)}\n<sentence>{request.MarkedSentence}</sentence>";

    /// <summary>
    /// The reader's turn for More: what Explain was sent for this Lookup, the Explanation
    /// it got, and the one-line reminder More was tested with.
    /// </summary>
    private static string MoreTextFor(string explainSentText, string explanationLanguage, LabelledAnswer explanation) =>
        $"Operation: More\n{WithoutOperation(explainSentText)}\n<explanation>\n{explanation.AsText()}\n</explanation>\n{MeaningEngineSetup.MoreReminder(explanationLanguage)}";

    /// <summary>
    /// The reader's turn for Another meaning: what Explain was sent for this Lookup, and
    /// every answer the reader has rejected for it, the first one first.
    /// </summary>
    private static string AnotherMeaningTextFor(string explainSentText, IEnumerable<LabelledAnswer> rejected) =>
        $"Operation: Another meaning\n{WithoutOperation(explainSentText)}\n<rejected>\n{string.Join("\n\n", rejected.Select(answer => answer.AsText()))}\n</rejected>";

    /// <summary>What Explain was sent, from its second line on: the Explanation Language and the sentence.</summary>
    private static string WithoutOperation(string explainSentText) =>
        explainSentText.StartsWith(ExplainOperation, StringComparison.Ordinal)
            ? explainSentText[ExplainOperation.Length..]
            : explainSentText;

    /// <summary>
    /// The Explanation's lines as they arrive, then one <see cref="AnswerEnded"/>. Cancelling
    /// ends the call early; the answer still ends with what the call had used by then.
    /// </summary>
    /// <param name="model">The model the reader has chosen, asked with its own setup.</param>
    public IAsyncEnumerable<EngineOutput> ExplainAsync(
        ExplainRequest request, string explanationLanguage, AnsweringModel model, CancellationToken cancel) =>
        AskAsync(Asked.Meaning("explain", explanationLanguage, AnswerShape.Explain(explanationLanguage)), model,
            SentTextFor(request, explanationLanguage), cancel);

    /// <summary>
    /// One Example for a Lookup that has its Explanation, and Details when they matter:
    /// its lines as they arrive, then one <see cref="AnswerEnded"/>.
    /// </summary>
    /// <param name="explainSentText">The text Explain was sent for this Lookup.</param>
    /// <param name="model">The model the reader has chosen now, whichever wrote the Explanation.</param>
    public IAsyncEnumerable<EngineOutput> MoreAsync(
        string explainSentText, string explanationLanguage, LabelledAnswer explanation, AnsweringModel model, CancellationToken cancel) =>
        AskAsync(Asked.Meaning("more", explanationLanguage, AnswerShape.More(explanationLanguage)), model,
            MoreTextFor(explainSentText, explanationLanguage, explanation), cancel);

    /// <summary>
    /// The next most likely reading for a Lookup whose answers so far the reader rejected:
    /// the lines of a new Explanation as they arrive, or the one line saying the sentence
    /// allows no other reading; then one <see cref="AnswerEnded"/>.
    /// </summary>
    /// <param name="explainSentText">The text Explain was sent for this Lookup.</param>
    /// <param name="rejected">The rejected answers, the first one first.</param>
    /// <param name="model">The model the reader has chosen now, whichever wrote the rejected answers.</param>
    public IAsyncEnumerable<EngineOutput> AnotherMeaningAsync(
        string explainSentText, string explanationLanguage, IEnumerable<LabelledAnswer> rejected, AnsweringModel model,
        CancellationToken cancel) =>
        AskAsync(Asked.Meaning("another-meaning", explanationLanguage, AnswerShape.AnotherMeaning(explanationLanguage)), model,
            AnotherMeaningTextFor(explainSentText, rejected), cancel);

    /// <summary>
    /// The Persian of a stretch of text the reader selected: the Translation's pieces as they
    /// arrive, then one <see cref="AnswerEnded"/>. Whatever the Explanation Language, a
    /// Translation is into Persian. One that the length limit cut short has lost its end: it
    /// ends as too long, like a text too long to ask about.
    /// </summary>
    /// <param name="model">The model the reader chose for Lookups, asked with its own setup.</param>
    public IAsyncEnumerable<EngineOutput> TranslateAsync(TranslateRequest request, AnsweringModel model, CancellationToken cancel) =>
        AskAsync(Asked.Translation, model, TranslateTextFor(request), cancel);

    /// <summary>The reader's turn for a Translation: the page's title, which tells what the text is about, then the text.</summary>
    private static string TranslateTextFor(TranslateRequest request) =>
        (request.ShortTitle is { Length: > 0 } title ? $"<page_title>{title}</page_title>\n" : "")
        + $"<text>\n{request.TextToTranslate}\n</text>";

    /// <summary>
    /// The trial of another company's model before it is added: an Explain of one sentence
    /// (<see cref="MeaningEngineSetup.TrialRequest"/>). Its company is asked with the lowest
    /// reasoning setting it takes for the model, tried from the lowest up; the setting it took
    /// is the model's from now on. Only the last try is the trial's call: the company refused
    /// the others before doing anything, and charged nothing.
    /// </summary>
    public async Task<Trial> TrialAsync(
        OtherCompany company, string modelId, string name, ModelPrice price, string explanationLanguage, CancellationToken cancel)
    {
        var readersTurn = SentTextFor(MeaningEngineSetup.TrialRequest, explanationLanguage);
        AnswerEnded? ended = null;
        AddedModel? added = null;
        foreach (var reasoning in OpenAiStyle.ReasoningToTry)
        {
            added = new AddedModel(company.Id, modelId, name, price, reasoning);
            await foreach (var output in AskOtherAsync(
                Asked.Meaning("trial", explanationLanguage, AnswerShape.Explain(explanationLanguage)), new OtherModel(company, added),
                readersTurn, cancel))
            {
                if (output is AnswerEnded last) ended = last;
            }
            if (ended?.Why != OtherCompanyProblem.RequestRefused) break;
        }
        var why = ended?.Why == OtherCompanyProblem.RequestRefused ? OtherCompanyProblem.Failed : ended?.Why;
        // The sentence is plain English: an answer that says it can't explain it is no answer either.
        if (ended?.Answer is { } answer && answer.Line("MEANING").Length == 0) return new Trial(null, answer, ended.Call, OtherCompanyProblem.NoAnswer);
        return new Trial(ended?.Answer is null ? null : added, ended?.Answer, ended?.Call, why);
    }

    /// <summary>
    /// How one operation is asked, of any model: the instructions, what goes beside them, how
    /// long the answer may be and take, and what reads it.
    /// </summary>
    /// <param name="Operation">The operation as the cost ledger writes it.</param>
    /// <param name="LanguageLine">A second block after the instructions; null for none.</param>
    /// <param name="Cached">
    /// Whether Claude keeps the instructions in its cache: only the Meaning Engine's, which are
    /// long and the same in every call.
    /// </param>
    /// <param name="ClaudeMaxTokens">
    /// The most Claude's answer may use, thinking included. Another company's model is always
    /// given <see cref="OpenAiStyle.MaxTokens"/>, which its trial passed with.
    /// </param>
    /// <param name="Timeout">How long the answer may take, from the call to its last word.</param>
    /// <param name="NewReader">Makes what reads one answer.</param>
    /// <param name="ProblemIfCutShort">
    /// What an answer the length limit cut short is: null when its lines say whether enough
    /// came, as the Meaning Engine's do; for a Translation, too long, since its end is missing.
    /// </param>
    private sealed record Asked(
        string Operation, string Instructions, string? LanguageLine, bool Cached, long ClaudeMaxTokens, TimeSpan Timeout,
        Func<IAnswerReader> NewReader, string? ProblemIfCutShort = null)
    {
        /// <summary>Explain, More, Another meaning and the trial: the Meaning Engine's instructions, and the Explanation Language.</summary>
        public static Asked Meaning(string operation, string explanationLanguage, AnswerShape shape) => new(
            operation, MeaningEngineSetup.Instructions, Engine.LanguageLine(explanationLanguage), Cached: true,
            MeaningEngineSetup.MaxTokens, AnswerTimeout, () => new AnswerReader(shape));

        /// <summary>A Translation: its own short instructions, and nothing beside them, since it is always into Persian.</summary>
        public static Asked Translation => new(
            "translate", MeaningEngineSetup.TranslateInstructions, LanguageLine: null, Cached: false,
            MeaningEngineSetup.TranslateMaxTokens, TranslationTimeout, () => new TranslationReader(), ExplainEvent.TooLong);

        /// <summary>The instructions and what goes beside them in one text, for a company that takes them as one message.</summary>
        public string AllInstructions => LanguageLine is null ? Instructions : $"{Instructions}\n\n{LanguageLine}";
    }

    private IAsyncEnumerable<EngineOutput> AskAsync(Asked asked, AnsweringModel model, string readersTurn, CancellationToken cancel) =>
        model switch
        {
            ModelSetup claude => AskClaudeAsync(asked, claude, readersTurn, cancel),
            OtherModel other => AskOtherAsync(asked, other, readersTurn, cancel),
            _ => throw new ArgumentException("No such kind of model.", nameof(model)),
        };

    private async IAsyncEnumerable<EngineOutput> AskClaudeAsync(
        Asked asked, ModelSetup model, string readersTurn, [EnumeratorCancellation] CancellationToken cancel)
    {
        if (keys.Read() is not { Length: > 0 } apiKey)
        {
            yield return new AnswerEnded(Call: null, Answer: null, ExplainEvent.KeyMissing);
            yield break;
        }

        var client = new AnthropicClient { ApiKey = apiKey, HttpClient = claudeHttp, Timeout = asked.Timeout };
        var reader = asked.NewReader();
        var usage = new UsageReader();
        var sentAt = clock.GetTimestamp();
        long? firstWordsMs = null;
        var ended = false;
        string? problem = null;
        var outcome = ModelCall.Done;

        // Not cancelled through the stream itself: after a cancel, the last output must still come.
        await using var answer = client.Beta.Messages
            .CreateStreaming(RequestFor(asked, model, readersTurn), cancel)
            .GetAsyncEnumerator(CancellationToken.None);
        while (!ended && problem is null)
        {
            IEnumerable<EngineOutput> ready = [];
            try
            {
                if (!await answer.MoveNextAsync())
                {
                    ready = reader.Finish();
                    ended = true;
                }
                else
                {
                    usage.Read(answer.Current);
                    if (answer.Current.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var piece))
                        ready = reader.Read(piece.Text);
                }
            }
            catch (AnthropicUnauthorizedException)
            {
                keys.MarkRejected(apiKey);
                (problem, outcome) = (ExplainEvent.KeyRejected, ModelCall.Error);
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                (problem, outcome) = (ExplainEvent.Failed, ModelCall.Cancelled);
            }
            catch (AnthropicServiceException e) when (IsSpendLimit(e))
            {
                (problem, outcome) = (ExplainEvent.SpendLimit, ModelCall.Error);
            }
            catch (Exception e) when (!usage.Started && IsUnreachable(e))
            {
                (problem, outcome) = (ExplainEvent.Offline, ModelCall.Error);
            }
            catch (Exception)
            {
                // Whatever went wrong, the call was made and may be billed: it goes in the ledger.
                (problem, outcome) = (ExplainEvent.Failed, ModelCall.Error);
            }

            foreach (var output in ready)
            {
                firstWordsMs ??= ElapsedMs(sentAt);
                yield return output;
            }
        }

        if (usage.Refused) outcome = ModelCall.Refused;
        if (usage.CutShort) problem ??= asked.ProblemIfCutShort;
        var complete = problem is null ? reader.Result : null;
        // An answer without every line its shape requires is no answer.
        if (complete is null) problem ??= ExplainEvent.Failed;

        var (answeredBy, tokens, cost) = usage.Total(model.Id);
        var call = new ModelCall
        {
            Operation = asked.Operation,
            Company = model.Company,
            Model = answeredBy,
            Effort = model.EffortName,
            Tokens = tokens,
            CostNanoUsd = cost,
            FirstWordsMs = firstWordsMs,
            TotalMs = ElapsedMs(sentAt),
            Outcome = outcome,
        };
        yield return new AnswerEnded(call, complete, problem);
    }

    /// <summary>
    /// Asks another company's model, with the reasoning setting its trial found. A refused key
    /// is marked on that company's key; the panel says only that this couldn't be explained,
    /// and the main window says why. The cost is the one the company reported, when it did;
    /// otherwise the model's price times its tokens.
    /// </summary>
    private async IAsyncEnumerable<EngineOutput> AskOtherAsync(
        Asked asked, OtherModel model, string readersTurn, [EnumeratorCancellation] CancellationToken cancel)
    {
        var companyKeys = others.KeyOf(model.Connection.Id);
        if (companyKeys.Read() is not { Length: > 0 } apiKey)
        {
            yield return new AnswerEnded(Call: null, Answer: null, ExplainEvent.Failed, OtherCompanyProblem.KeyMissing);
            yield break;
        }

        var reader = asked.NewReader();
        var sentAt = clock.GetTimestamp();
        long? firstWordsMs = null;
        var ended = false;
        string? problem = null, why = null;
        var outcome = ModelCall.Done;
        OpenAiStyleAnswer? answer = null;
        // One time limit for the whole answer: a company may hold a request a long time before it begins.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(asked.Timeout);
        try
        {
            while (!ended && problem is null)
            {
                IEnumerable<EngineOutput> ready = [];
                try
                {
                    if (answer is null)
                    {
                        using var request = OpenAiStyle.AnswerRequest(model.Connection, apiKey, model.Id, model.Added.Reasoning,
                            asked.AllInstructions, readersTurn);
                        answer = await OpenAiStyleAnswer.AskAsync(othersHttp, request, timeout.Token);
                    }
                    else if (await answer.NextAsync(timeout.Token) is { } piece)
                    {
                        ready = reader.Read(piece);
                    }
                    else
                    {
                        ready = reader.Finish();
                        ended = true;
                    }
                }
                catch (OtherCompanyException e)
                {
                    if (e.Problem == OtherCompanyProblem.KeyRejected) companyKeys.MarkRejected(apiKey);
                    (problem, why, outcome) = (ExplainEvent.Failed, e.Problem, ModelCall.Error);
                }
                catch (OperationCanceledException) when (cancel.IsCancellationRequested)
                {
                    (problem, why, outcome) = (ExplainEvent.Failed, OtherCompanyProblem.Failed, ModelCall.Cancelled);
                }
                catch (Exception e) when (answer is null && OpenAiStyle.IsUnreachable(e))
                {
                    (problem, why, outcome) = (ExplainEvent.Offline, OtherCompanyProblem.Unreachable, ModelCall.Error);
                }
                catch (Exception)
                {
                    // The time limit, a stream that isn't JSON, a connection cut: the call was made and may be billed.
                    (problem, why, outcome) = (ExplainEvent.Failed, OtherCompanyProblem.Failed, ModelCall.Error);
                }

                foreach (var output in ready)
                {
                    firstWordsMs ??= ElapsedMs(sentAt);
                    yield return output;
                }
            }
        }
        finally
        {
            answer?.Dispose();
        }

        if (answer?.FinishReason == "content_filter") outcome = ModelCall.Refused;
        if (answer?.FinishReason == "length") problem ??= asked.ProblemIfCutShort;
        var complete = problem is null ? reader.Result : null;
        // An answer without every line its shape requires is no answer.
        if (complete is null && problem is null) (problem, why) = (ExplainEvent.Failed, OtherCompanyProblem.NoAnswer);

        var cached = Math.Min(answer?.CachedTokens ?? 0, answer?.InputTokens ?? 0);
        var tokens = new TokenCounts(
            Input: (answer?.InputTokens ?? 0) - cached, CacheWrite5m: 0, CacheWrite1h: 0, CacheRead: cached, Output: answer?.OutputTokens ?? 0);
        var call = new ModelCall
        {
            Operation = asked.Operation,
            Company = model.Company,
            Model = answer?.Model is { Length: > 0 } answeredBy ? answeredBy : model.Id,
            Effort = OpenAiStyle.EffortName(model.Added.Reasoning),
            Tokens = tokens,
            CostNanoUsd = answer?.ReportedCostUsd is { } usd
                ? (long)Math.Round(usd * 1_000_000_000m)
                : Prices.CostNanoUsd(model.Added.Price, tokens),
            FirstWordsMs = firstWordsMs,
            TotalMs = ElapsedMs(sentAt),
            Outcome = outcome,
        };
        yield return new AnswerEnded(call, complete, problem, why);
    }

    private long ElapsedMs(long since) => (long)clock.GetElapsedTime(since).TotalMilliseconds;

    /// <summary>
    /// Whether Anthropic refused the call because a monthly spend limit is reached: a limit
    /// set in the Console says so in its message ("You have reached your specified workspace
    /// API usage limits"), the account's own cap with its code.
    /// </summary>
    private static bool IsSpendLimit(AnthropicServiceException refusal) =>
        refusal.ErrorCode == "enforced_spend_limit_reached"
        || refusal.ApiMessage?.Contains("API usage limits", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>
    /// Whether the call never reached Anthropic: no name lookup, no connection. A call that
    /// got any answer from Anthropic's servers, even an error, is not one.
    /// </summary>
    private static bool IsUnreachable(Exception e)
    {
        for (Exception? cause = e; cause is not null; cause = cause.InnerException)
        {
            if (cause is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError }
                or System.Net.Sockets.SocketException)
                return true;
        }
        return false;
    }

    /// <summary>The request in the shape the Meaning quality test ran this model with.</summary>
    private static MessageCreateParams RequestFor(Asked asked, ModelSetup model, string readersTurn)
    {
        var system = new List<BetaTextBlockParam>
        {
            // The Meaning Engine's instructions never change, so they are cached for an hour.
            asked.Cached
                ? new() { Text = asked.Instructions, CacheControl = new BetaCacheControlEphemeral { Ttl = Ttl.Ttl1h } }
                : new() { Text = asked.Instructions },
        };
        if (asked.LanguageLine is { } languageLine) system.Add(new() { Text = languageLine });
        List<BetaMessageParam> messages = [new BetaUserMessageParam { Content = readersTurn }];
        BetaThinkingConfigParam thinking = model.Thinking ? new BetaThinkingConfigAdaptive() : new BetaThinkingConfigDisabled();
        var effort = new BetaOutputConfig { Effort = model.Effort };

        // Without the fallback, the request says nothing of it.
        return model.RefusalFallback
            ? new()
            {
                Model = model.Id,
                MaxTokens = asked.ClaudeMaxTokens,
                Thinking = thinking,
                OutputConfig = effort,
                Betas = [MeaningEngineSetup.FallbackBeta],
                Fallbacks = new Default(),
                System = system,
                Messages = messages,
            }
            : new()
            {
                Model = model.Id,
                MaxTokens = asked.ClaudeMaxTokens,
                Thinking = thinking,
                OutputConfig = effort,
                System = system,
                Messages = messages,
            };
    }

    /// <summary>
    /// Collects, from the events of one streamed answer, which model answered and the
    /// tokens it used. The first event carries the input side; the last "delta" event
    /// carries the final counts.
    /// </summary>
    private sealed class UsageReader
    {
        private string? _model;
        private TokenCounts _tokens;
        private readonly List<(string? Model, TokenCounts Tokens)> _attempts = [];

        /// <summary>Whether the answer ended because the model declined to give one.</summary>
        public bool Refused { get; private set; }

        /// <summary>Whether the answer ended because it reached the most tokens it may use.</summary>
        public bool CutShort { get; private set; }

        /// <summary>Whether the answer began: Anthropic was reached, whatever happens to the connection after.</summary>
        public bool Started { get; private set; }

        public void Read(BetaRawMessageStreamEvent streamEvent)
        {
            if (streamEvent.TryPickStart(out var start))
            {
                Started = true;
                var used = start.Message.Usage;
                _model = start.Message.Model.Raw();
                _tokens = Counts(used.InputTokens, used.CacheCreationInputTokens, used.CacheCreation, used.CacheReadInputTokens, used.OutputTokens);
            }
            else if (streamEvent.TryPickDelta(out var delta))
            {
                var used = delta.Usage;
                Refused = delta.Delta.StopReason?.Raw() == "refusal";
                CutShort = delta.Delta.StopReason?.Raw() == "max_tokens";
                _tokens = _tokens with
                {
                    Input = used.InputTokens ?? _tokens.Input,
                    CacheRead = used.CacheReadInputTokens ?? _tokens.CacheRead,
                    Output = used.OutputTokens,
                };

                // When the refusal fallback ran, each attempt is listed with its own model.
                _attempts.Clear();
                foreach (var iteration in used.Iterations ?? [])
                {
                    if (iteration.TryPickBetaMessageIterationUsage(out var first))
                        _attempts.Add((first.Model?.Raw(), Counts(first.InputTokens, first.CacheCreationInputTokens, first.CacheCreation, first.CacheReadInputTokens, first.OutputTokens)));
                    else if (iteration.TryPickBetaFallbackMessageIterationUsage(out var fallback))
                        _attempts.Add((fallback.Model.Raw(), Counts(fallback.InputTokens, fallback.CacheCreationInputTokens, fallback.CacheCreation, fallback.CacheReadInputTokens, fallback.OutputTokens)));
                }
            }
        }

        /// <summary>
        /// The model that answered, the tokens of all attempts together, and their cost with
        /// each attempt priced at its own model's rate.
        /// </summary>
        public (string Model, TokenCounts Tokens, long CostNanoUsd) Total(string modelAsked)
        {
            // An attempt that names no model was made by the model that began the answer.
            var first = _model ?? modelAsked;
            List<(string Model, TokenCounts Tokens)> attempts = _attempts.Count > 0
                ? [.. _attempts.Select(attempt => (attempt.Model ?? first, attempt.Tokens))]
                : [(first, _tokens)];
            return (
                attempts[^1].Model,
                attempts.Aggregate(new TokenCounts(), (sum, attempt) => sum + attempt.Tokens),
                attempts.Sum(attempt => Prices.CostNanoUsd(attempt.Model, attempt.Tokens)));
        }

        private static TokenCounts Counts(long input, long? cacheWrite, BetaCacheCreation? cacheWriteByLifetime, long? cacheRead, long output)
        {
            // Without the split by lifetime, a cache write is the instructions block, kept for an hour.
            var write5m = cacheWriteByLifetime?.Ephemeral5mInputTokens ?? 0;
            var write1h = cacheWriteByLifetime?.Ephemeral1hInputTokens ?? (cacheWrite ?? 0);
            return new TokenCounts(input, write5m, write1h, cacheRead ?? 0, output);
        }
    }
}
