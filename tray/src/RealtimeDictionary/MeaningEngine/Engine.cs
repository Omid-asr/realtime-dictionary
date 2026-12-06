using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// Asks Claude what an Expression means in its sentence and gives the answer back
/// line by line, as it is written. Every answer ends with what the call cost.
/// </summary>
public sealed class Engine(ApiKeyStore keys, HttpClient claudeHttp, TimeProvider clock)
{
    /// <summary>An answer takes about three seconds; one that takes this long is not coming.</summary>
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);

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
        ExplainRequest request, string explanationLanguage, ModelSetup model, CancellationToken cancel) =>
        AskAsync("explain", model, SentTextFor(request, explanationLanguage), explanationLanguage,
            AnswerShape.Explain(explanationLanguage), cancel);

    /// <summary>
    /// One Example for a Lookup that has its Explanation, and Details when they matter:
    /// its lines as they arrive, then one <see cref="AnswerEnded"/>.
    /// </summary>
    /// <param name="explainSentText">The text Explain was sent for this Lookup.</param>
    /// <param name="model">The model the reader has chosen now, whichever wrote the Explanation.</param>
    public IAsyncEnumerable<EngineOutput> MoreAsync(
        string explainSentText, string explanationLanguage, LabelledAnswer explanation, ModelSetup model, CancellationToken cancel) =>
        AskAsync("more", model, MoreTextFor(explainSentText, explanationLanguage, explanation), explanationLanguage,
            AnswerShape.More(explanationLanguage), cancel);

    /// <summary>
    /// The next most likely reading for a Lookup whose answers so far the reader rejected:
    /// the lines of a new Explanation as they arrive, or the one line saying the sentence
    /// allows no other reading; then one <see cref="AnswerEnded"/>.
    /// </summary>
    /// <param name="explainSentText">The text Explain was sent for this Lookup.</param>
    /// <param name="rejected">The rejected answers, the first one first.</param>
    /// <param name="model">The model the reader has chosen now, whichever wrote the rejected answers.</param>
    public IAsyncEnumerable<EngineOutput> AnotherMeaningAsync(
        string explainSentText, string explanationLanguage, IEnumerable<LabelledAnswer> rejected, ModelSetup model,
        CancellationToken cancel) =>
        AskAsync("another-meaning", model, AnotherMeaningTextFor(explainSentText, rejected), explanationLanguage,
            AnswerShape.AnotherMeaning(explanationLanguage), cancel);

    private async IAsyncEnumerable<EngineOutput> AskAsync(
        string operation, ModelSetup model, string readersTurn, string explanationLanguage, AnswerShape shape,
        [EnumeratorCancellation] CancellationToken cancel)
    {
        if (keys.Read() is not { Length: > 0 } apiKey)
        {
            yield return new AnswerEnded(Call: null, Answer: null, ExplainEvent.KeyMissing);
            yield break;
        }

        var client = new AnthropicClient { ApiKey = apiKey, HttpClient = claudeHttp, Timeout = AnswerTimeout };
        var reader = new AnswerReader(shape);
        var usage = new UsageReader();
        var sentAt = clock.GetTimestamp();
        long? firstWordsMs = null;
        var ended = false;
        string? problem = null;
        var outcome = ModelCall.Done;

        // Not cancelled through the stream itself: after a cancel, the last output must still come.
        await using var answer = client.Beta.Messages
            .CreateStreaming(RequestFor(model, readersTurn, explanationLanguage), cancel)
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
        var complete = problem is null ? reader.Result : null;
        // An answer without every line its shape requires is no answer.
        if (complete is null) problem ??= ExplainEvent.Failed;

        var (answeredBy, tokens, cost) = usage.Total(model.Id);
        var call = new ModelCall
        {
            Operation = operation,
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
    private static MessageCreateParams RequestFor(ModelSetup model, string readersTurn, string explanationLanguage)
    {
        var system = new List<BetaTextBlockParam>
        {
            // The instructions never change, so they are cached for an hour.
            new() { Text = MeaningEngineSetup.Instructions, CacheControl = new BetaCacheControlEphemeral { Ttl = Ttl.Ttl1h } },
            new() { Text = LanguageLine(explanationLanguage) },
        };
        List<BetaMessageParam> messages = [new BetaUserMessageParam { Content = readersTurn }];
        BetaThinkingConfigParam thinking = model.Thinking ? new BetaThinkingConfigAdaptive() : new BetaThinkingConfigDisabled();
        var effort = new BetaOutputConfig { Effort = model.Effort };

        // Without the fallback, the request says nothing of it.
        return model.RefusalFallback
            ? new()
            {
                Model = model.Id,
                MaxTokens = MeaningEngineSetup.MaxTokens,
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
                MaxTokens = MeaningEngineSetup.MaxTokens,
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
