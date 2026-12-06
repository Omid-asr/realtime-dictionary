using System.IO.Pipelines;
using System.Net;
using System.Text;
using System.Text.Json;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// Stands in for every other company's servers (OpenAI, Google, DeepSeek, OpenRouter, Other):
/// the second edge of the tray app the tests replace. It records every request the app sends,
/// serves each company's list of models (and OpenRouter's key check), and plays back a
/// recorded answer as the stream of events an OpenAI-style API sends.
/// </summary>
public sealed class FakeOtherCompanies : HttpMessageHandler
{
    public const string OpenAI = "https://api.openai.com/v1";
    public const string Google = "https://generativelanguage.googleapis.com/v1beta/openai";
    public const string DeepSeek = "https://api.deepseek.com";
    public const string OpenRouter = "https://openrouter.ai/api/v1";

    private readonly Queue<Func<HttpResponseMessage>> _answers = new();
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _pages = [];
    private readonly List<FakeClaude.SentRequest> _requests = [];

    /// <summary>Every request the app sent, in order.</summary>
    public IReadOnlyList<FakeClaude.SentRequest> Requests
    {
        get { lock (_requests) return _requests.ToList(); }
    }

    /// <summary>The requests for an answer, in order.</summary>
    public IReadOnlyList<FakeClaude.SentRequest> Asked =>
        [.. Requests.Where(request => request.Uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.Ordinal))];

    /// <summary>What a GET at this address answers: a company's list of models ("…/models"), or OpenRouter's key ("…/key").</summary>
    public void Serve(string address, string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        lock (_requests) _pages[address] = (status, body);
    }

    /// <summary>The company's list of models, each as the company writes an entry: at least an id.</summary>
    public void ListModels(string companyAddress, params object[] models) =>
        Serve($"{companyAddress}/models", JsonSerializer.Serialize(new { @object = "list", data = models }));

    /// <summary>Plays back a recorded answer in small pieces, as the company streams it.</summary>
    public void PlayBack(string recordedAnswer, StreamedCall? call = null)
    {
        call ??= new StreamedCall();
        var answer = recordedAnswer.ReplaceLineEndings("\n").Trim();
        lock (_requests) _answers.Enqueue(() =>
        {
            var pipe = new Pipe();
            _ = Task.Run(async () =>
            {
                var output = pipe.Writer.AsStream();
                async Task Send(string line)
                {
                    await output.WriteAsync(Encoding.UTF8.GetBytes(line + "\n\n"));
                    await output.FlushAsync();
                }
                Task Chunk(object? choice, object? usage = null, object? error = null) =>
                    Send("data: " + JsonSerializer.Serialize(new
                    {
                        id = "chatcmpl-test", @object = "chat.completion.chunk", created = 1, model = call.Model,
                        choices = choice is null ? [] : new[] { choice },
                        usage, error,
                    }));

                // A line that only keeps the connection open, as OpenRouter and DeepSeek send.
                await Send(": OPENROUTER PROCESSING");
                await Chunk(new { index = 0, delta = new { role = "assistant", content = "" }, finish_reason = (string?)null });
                const int Piece = 5;
                for (var at = 0; at < answer.Length; at += Piece)
                {
                    if (at >= call.BreakAfter)
                    {
                        if (call.BrokenOffWith is { } said)
                            await Chunk(new { index = 0, delta = new { content = "" }, finish_reason = "error" }, error: said);
                        await pipe.Writer.CompleteAsync();
                        return;
                    }
                    await Chunk(new { index = 0, delta = new { content = answer.Substring(at, Math.Min(Piece, answer.Length - at)) }, finish_reason = (string?)null });
                }
                await Chunk(new { index = 0, delta = new { }, finish_reason = call.FinishReason });
                await Chunk(null, usage: new
                {
                    prompt_tokens = call.PromptTokens,
                    completion_tokens = call.CompletionTokens,
                    total_tokens = call.PromptTokens + call.CompletionTokens,
                    prompt_tokens_details = new { cached_tokens = call.CachedTokens },
                    cost = call.CostUsd,
                });
                await Send("data: [DONE]");
                await pipe.Writer.CompleteAsync();
            });
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(pipe.Reader.AsStream()) };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return response;
        });
    }

    /// <summary>Answers the next request for an answer with an error, as the company would.</summary>
    public void FailWith(HttpStatusCode status, string body)
    {
        lock (_requests) _answers.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
    }

    /// <summary>While true, no company can be reached: every request fails before it is sent.</summary>
    public bool NoInternet { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
        Func<HttpResponseMessage>? respond = null;
        (HttpStatusCode Status, string Body) page = (HttpStatusCode.OK, "");
        lock (_requests)
        {
            _requests.Add(new FakeClaude.SentRequest(request.Method.Method, request.RequestUri!, headers, body));
            if (NoInternet)
                throw new HttpRequestException(HttpRequestError.NameResolutionError, $"No such host is known. ({request.RequestUri!.Host}:443)",
                    new System.Net.Sockets.SocketException(11001));
            if (request.Method == HttpMethod.Post)
            {
                if (!_answers.TryDequeue(out respond))
                    throw new InvalidOperationException("The app asked another company for an answer, but the test has no answer ready.");
            }
            else if (!_pages.TryGetValue(request.RequestUri!.AbsoluteUri, out page))
            {
                // OpenRouter's key check passes unless a test says otherwise; any other page is not there.
                page = request.RequestUri!.AbsolutePath.EndsWith("/key", StringComparison.Ordinal)
                    ? (HttpStatusCode.OK, """{"data":{"label":"test"}}""")
                    : (HttpStatusCode.NotFound, """{"error":{"message":"Not found"}}""");
            }
        }
        return respond is not null ? respond() : new HttpResponseMessage(page.Status)
        {
            Content = new StringContent(page.Body, Encoding.UTF8, "application/json"),
        };
    }

    /// <summary>What the company reports about one answer, beside its text.</summary>
    public sealed record StreamedCall
    {
        public string Model { get; init; } = "gpt-test";

        /// <summary>All the input tokens, those read from the cache among them.</summary>
        public int PromptTokens { get; init; } = 3000;

        public int CachedTokens { get; init; } = 2000;
        public int CompletionTokens { get; init; } = 250;

        /// <summary>The cost the company reports, in US dollars, as OpenRouter does; null for none.</summary>
        public decimal? CostUsd { get; init; }

        public string FinishReason { get; init; } = "stop";

        /// <summary>The stream ends after this many characters of the answer, without its end.</summary>
        public int BreakAfter { get; init; } = int.MaxValue;

        /// <summary>When the stream breaks, the error the company sends first, as OpenRouter does; null sends none.</summary>
        public object? BrokenOffWith { get; init; }
    }
}
