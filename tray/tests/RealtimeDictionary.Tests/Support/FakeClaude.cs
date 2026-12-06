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
    public void PlayBack(string recordedAnswer, RecordedCall? call = null) =>
        PlayBack(recordedAnswer, out _, pauseBeforeLabel: null, call);

    /// <summary>
    /// Plays back a recorded answer, but stops just before the line with the given label
    /// until the returned gate is opened.
    /// </summary>
    public void PlayBack(string recordedAnswer, out TaskCompletionSource gate, string? pauseBeforeLabel, RecordedCall? call = null)
    {
        call ??= new RecordedCall();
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
                        id = "msg_test", type = "message", role = "assistant", model = call.Model,
                        content = Array.Empty<object>(), stop_reason = (string?)null, stop_sequence = (string?)null,
                        usage = new
                        {
                            input_tokens = call.InputTokens,
                            cache_creation_input_tokens = call.CacheWrite1hTokens,
                            cache_read_input_tokens = call.CacheReadTokens,
                            cache_creation = new { ephemeral_5m_input_tokens = 0, ephemeral_1h_input_tokens = call.CacheWrite1hTokens },
                            output_tokens = 1,
                        },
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
                    if (at >= call.BreakAfter)
                    {
                        // The connection is lost in the middle of the answer: what was sent still arrives.
                        await pipe.Writer.CompleteAsync();
                        return;
                    }
                    var length = Math.Min(Piece, answer.Length - at);
                    if (at < pauseAt && at + length > pauseAt) length = pauseAt - at;
                    await Send("content_block_delta", new { type = "content_block_delta", index = 1, delta = new { type = "text_delta", text = answer.Substring(at, length) } });
                    at += length;
                }

                await Send("content_block_stop", new { type = "content_block_stop", index = 1 });
                await Send("message_delta", new
                {
                    type = "message_delta",
                    delta = new { stop_reason = call.StopReason, stop_sequence = (string?)null },
                    usage = call.Attempts is null
                        ? (object)new { output_tokens = call.OutputTokens }
                        : new { output_tokens = call.OutputTokens, iterations = call.Attempts },
                });
                await Send("message_stop", new { type = "message_stop" });
                await pipe.Writer.CompleteAsync();
            });

            var body = call.BreakAfter == int.MaxValue ? pipe.Reader.AsStream() : new LostConnection(pipe.Reader.AsStream());
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(body) };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return response;
        });
    }

    /// <summary>
    /// Answers the next request with an API error, as Anthropic's servers would; with its
    /// <c>details.error_code</c> when one is given.
    /// </summary>
    public void FailWith(HttpStatusCode status, string errorType, string message, string? errorCode = null)
    {
        object error = errorCode is null
            ? new { type = errorType, message }
            : new { type = errorType, message, details = new { error_code = errorCode } };
        _responses.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { type = "error", error, request_id = "req_test" }),
                Encoding.UTF8, "application/json"),
        });
    }

    /// <summary>
    /// While true, nothing reaches Anthropic's servers: every request fails before it is sent,
    /// as it does on a PC that is not on the internet.
    /// </summary>
    public bool NoInternet { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
        Func<HttpResponseMessage> respond;
        lock (_requests)
        {
            _requests.Add(new SentRequest(request.Method.Method, request.RequestUri!, headers, body));
            if (NoInternet)
                throw new HttpRequestException(HttpRequestError.NameResolutionError, "No such host is known. (api.anthropic.com:443)",
                    new System.Net.Sockets.SocketException(11001));
            // A look at whether the servers can be reached asks nothing: any answer will do.
            if (request.Method == HttpMethod.Head) return new HttpResponseMessage(HttpStatusCode.NotFound);
            if (!_responses.TryDequeue(out respond!))
                throw new InvalidOperationException("The app called Claude, but the test has no answer ready.");
        }
        return respond();
    }

    /// <summary>
    /// What Anthropic's servers report about one call, beside the answer's text. The
    /// numbers left as they are here come from a real answer to the recorded Lookup.
    /// </summary>
    public sealed record RecordedCall
    {
        public string Model { get; init; } = "claude-sonnet-5-5";
        public int InputTokens { get; init; } = 62;

        /// <summary>The instructions written to the one-hour cache, when they were not in it yet.</summary>
        public int CacheWrite1hTokens { get; init; }

        public int CacheReadTokens { get; init; } = 5675;
        public int OutputTokens { get; init; } = 203;
        public string StopReason { get; init; } = "end_turn";

        /// <summary>
        /// When the refusal fallback ran: each attempt with its own model and tokens, as the
        /// API lists them under usage.iterations.
        /// </summary>
        public object[]? Attempts { get; init; }

        /// <summary>The connection breaks after this many characters of the answer.</summary>
        public int BreakAfter { get; init; } = int.MaxValue;
    }

    /// <summary>A response body that ends with a network error where the real one would go on.</summary>
    private sealed class LostConnection(Stream sent) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await sent.ReadAsync(buffer, cancellationToken);
            return read > 0 ? read : throw new IOException("The connection was reset.");
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) =>
            ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    public sealed record SentRequest(string Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string Body)
    {
        public JsonElement Json => JsonDocument.Parse(Body).RootElement;
    }
}
