using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// Asks Claude what an Expression means in its sentence and gives the answer back
/// line by line, as it is written.
/// </summary>
public sealed class Engine(ApiKeyStore keys, HttpClient claudeHttp)
{
    /// <summary>An answer takes about three seconds; one that takes this long is not coming.</summary>
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);

    public async IAsyncEnumerable<ExplainEvent> ExplainAsync(
        ExplainRequest request, [EnumeratorCancellation] CancellationToken cancel)
    {
        if (keys.Read() is not { Length: > 0 } apiKey)
        {
            yield return ExplainEvent.Notice(ExplainEvent.KeyMissing);
            yield break;
        }

        var client = new AnthropicClient { ApiKey = apiKey, HttpClient = claudeHttp, Timeout = AnswerTimeout };
        var lines = new LabelledLineReader();
        var started = false;
        string? problem = null;

        await using var answer = client.Beta.Messages
            .CreateStreaming(RequestFor(request), cancel)
            .GetAsyncEnumerator(cancel);
        while (true)
        {
            string? text = null;
            try
            {
                if (!await answer.MoveNextAsync()) break;
                if (answer.Current.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var piece))
                    text = piece.Text;
            }
            catch (AnthropicUnauthorizedException)
            {
                problem = ExplainEvent.KeyRejected;
                break;
            }
            catch (Exception e) when (e is AnthropicException or HttpRequestException or IOException
                || (e is OperationCanceledException && !cancel.IsCancellationRequested))
            {
                problem = ExplainEvent.Failed;
                break;
            }

            if (text is null) continue;
            foreach (var line in lines.Read(text))
            {
                if (!started) yield return ExplainEvent.Start();
                started = true;
                yield return ExplainEvent.Line(line.Label, line.Text);
            }
        }

        if (problem is null)
        {
            foreach (var line in lines.Finish())
            {
                if (!started) yield return ExplainEvent.Start();
                started = true;
                yield return ExplainEvent.Line(line.Label, line.Text);
            }
        }

        // An answer without a single labelled line is no Explanation.
        yield return problem is not null ? ExplainEvent.Notice(problem)
            : started ? ExplainEvent.End()
            : ExplainEvent.Notice(ExplainEvent.Failed);
    }

    /// <summary>The request in the shape the Meaning quality test approved.</summary>
    private static MessageCreateParams RequestFor(ExplainRequest request)
    {
        var language = $"Explanation Language: {MeaningEngineSetup.ExplanationLanguage}";
        return new MessageCreateParams
        {
            Model = MeaningEngineSetup.Model,
            MaxTokens = MeaningEngineSetup.MaxTokens,
            Thinking = new BetaThinkingConfigAdaptive(),
            OutputConfig = new BetaOutputConfig { Effort = MeaningEngineSetup.Effort },
            Betas = [MeaningEngineSetup.FallbackBeta],
            Fallbacks = new Default(),
            System = new List<BetaTextBlockParam>
            {
                // The instructions never change, so they are cached for an hour.
                new() { Text = MeaningEngineSetup.Instructions, CacheControl = new BetaCacheControlEphemeral { Ttl = Ttl.Ttl1h } },
                new() { Text = language },
            },
            Messages =
            [
                new BetaUserMessageParam
                {
                    Content = $"Operation: Explain\n{language}\n<sentence>{request.MarkedSentence}</sentence>",
                },
            ],
        };
    }
}
