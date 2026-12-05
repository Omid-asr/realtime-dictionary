using System.IO.Pipelines;
using System.Net;
using System.Text;
using System.Text.Json;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// Stands in for Anthropic's servers: the one edge of the tray app the tests replace.
/// It records every request the app sends and plays back a recorded answer as the
/// stream of events the Messages API sends.
/// </summary>
public sealed class FakeClaude : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    private readonly List<SentRequest> _requests = [];

    /// <summary>Every request the app sent, in order.</summary>
    public IReadOnlyList<SentRequest> Requests
    {
        get { lock (_requests) return _requests.ToList(); }
    }

    /// <summary>Plays back a recorded answer in small pieces, as Claude streams it.</summary>
    public void PlayBack(string recordedAnswer) => PlayBack(recordedAnswer, out _, pauseBeforeLabel: null);

    /// <summary>
    /// Plays back a recorded answer, but stops just before the line with the given label
    /// until the returned gate is opened.
    /// </summary>
    public void PlayBack(string recordedAnswer, out TaskCompletionSource gate, string? pauseBeforeLabel)
    {
        var release = gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (pauseBeforeLabel is null) release.SetResult();
        var answer = recordedAnswer.ReplaceLineEndings("\n").Trim();
        var pauseAt = pauseBeforeLabel is null ? -1 : answer.IndexOf(pauseBeforeLabel + ":", StringComparison.Ordinal);
        if (pauseBeforeLabel is not null && pauseAt < 0) throw new ArgumentException("No such line in the recording.");

        _responses.Enqueue(() =>
        {
            var pipe = new Pipe();
            _ = Task.Run(async () =>
            {
                var output = pipe.Writer.AsStream();
                async Task Send(string eventName, object data)
                {
                    var bytes = Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {JsonSerializer.Serialize(data)}\n\n");
                    await output.WriteAsync(bytes);
                    await output.FlushAsync();
                }

                await Send("message_start", new
                {
                    type = "message_start",
                    message = new
                    {
                        id = "msg_test", type = "message", role = "assistant", model = "claude-sonnet-5-5",
                        content = Array.Empty<object>(), stop_reason = (string?)null, stop_sequence = (string?)null,
                        usage = new { input_tokens = 62, cache_creation_input_tokens = 0, cache_read_input_tokens = 5675, output_tokens = 1 },
                    },
                });
                await Send("content_block_start", new { type = "content_block_start", index = 0, content_block = new { type = "thinking", thinking = "", signature = "" } });
                await Send("content_block_delta", new { type = "content_block_delta", index = 0, delta = new { type = "signature_delta", signature = "c2ln" } });
                await Send("content_block_stop", new { type = "content_block_stop", index = 0 });
                await Send("content_block_start", new { type = "content_block_start", index = 1, content_block = new { type = "text", text = "" } });
                await Send("ping", new { type = "ping" });

                // Pieces of five characters: label and text, and line ends, fall anywhere inside a piece.
                const int Piece = 5;
                for (var at = 0; at < answer.Length;)
                {
                    if (at == pauseAt) await release.Task;
                    var length = Math.Min(Piece, answer.Length - at);
                    if (at < pauseAt && at + length > pauseAt) length = pauseAt - at;
                    await Send("content_block_delta", new { type = "content_block_delta", index = 1, delta = new { type = "text_delta", text = answer.Substring(at, length) } });
                    at += length;
                }

                await Send("content_block_stop", new { type = "content_block_stop", index = 1 });
                await Send("message_delta", new { type = "message_delta", delta = new { stop_reason = "end_turn", stop_sequence = (string?)null }, usage = new { output_tokens = 203 } });
                await Send("message_stop", new { type = "message_stop" });
                await pipe.Writer.CompleteAsync();
            });

            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(pipe.Reader.AsStream()) };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return response;
        });
    }

    /// <summary>Answers the next request with an API error, as Anthropic's servers would.</summary>
    public void FailWith(HttpStatusCode status, string errorType, string message)
    {
        _responses.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { type = "error", error = new { type = errorType, message } }),
                Encoding.UTF8, "application/json"),
        });
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
        Func<HttpResponseMessage> respond;
        lock (_requests)
        {
            _requests.Add(new SentRequest(request.Method.Method, request.RequestUri!, headers, body));
            if (!_responses.TryDequeue(out respond!))
                throw new InvalidOperationException("The app called Claude, but the test has no answer ready.");
        }
        return respond();
    }

    public sealed record SentRequest(string Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string Body)
    {
        public JsonElement Json => JsonDocument.Parse(Body).RootElement;
    }
}
