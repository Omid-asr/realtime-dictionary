using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RealtimeDictionary.MeaningEngine;

/// <summary>What went wrong with another company's model, as the main window says it to the reader.</summary>
public static class OtherCompanyProblem
{
    /// <summary>The company refused the key: wrong, revoked, or of another account.</summary>
    public const string KeyRejected = "key-rejected";

    /// <summary>The app has no key for the company (its file was lost, or is another Windows user's).</summary>
    public const string KeyMissing = "key-missing";

    /// <summary>The account has no money or credit left, or its billing is off.</summary>
    public const string NoCredit = "no-credit";

    /// <summary>The company has no such model, or nothing answers at that address.</summary>
    public const string NotFound = "not-found";

    /// <summary>The company couldn't be reached at all.</summary>
    public const string Unreachable = "unreachable";

    /// <summary>The company is busy, or the account sent too many requests: later may work.</summary>
    public const string Busy = "busy";

    /// <summary>The model answered, but not in the labelled lines the app needs.</summary>
    public const string NoAnswer = "no-answer";

    /// <summary>
    /// The company refused the request as it was made (400 or 422) and named neither the key, the
    /// money nor the model: most likely a reasoning setting the model doesn't take, which each
    /// company words its own way. A trial tries the next setting; anywhere else it is <see cref="Failed"/>.
    /// </summary>
    internal const string RequestRefused = "request-refused";

    /// <summary>Anything else.</summary>
    public const string Failed = "failed";
}

/// <summary>A model in a company's list, with its price when the app knows it.</summary>
public sealed record OfferedModel(string Id, string Name, ModelPrice? Price);

/// <summary>What a company's list of models gave: the models, or what went wrong (<see cref="OtherCompanyProblem"/>).</summary>
public sealed record ModelList(IReadOnlyList<OfferedModel> Models, string? Problem);

/// <summary>A company refused a request, or broke off its answer: what went wrong, as <see cref="OtherCompanyProblem"/> names it.</summary>
public sealed class OtherCompanyException(string problem, string message) : Exception(message)
{
    public string Problem { get; } = problem;
}

/// <summary>
/// The one connection every model of another company uses: the "OpenAI-style" chat API that
/// OpenAI, Google's Gemini, DeepSeek and gateways such as OpenRouter all offer. A base address,
/// a key sent with every request, a list of models at "/models", and answers that come a few
/// words at a time from "/chat/completions".
/// </summary>
public static class OpenAiStyle
{
    /// <summary>
    /// The most an answer may use, its reasoning included. Higher than Claude's: these models
    /// reason in ways the app didn't test, and an answer cut off is no answer.
    /// </summary>
    public const int MaxTokens = 8000;

    /// <summary>
    /// The reasoning settings a trial tries, the lowest first; null sends none, and leaves the
    /// model to its own. A model takes the first one its company accepts: which is lowest
    /// differs from model to model, even within one company ("none" turns reasoning off where
    /// it can be; some models refuse it, and take "low" at the least).
    /// </summary>
    public static readonly IReadOnlyList<string?> ReasoningToTry = ["none", "minimal", "low", null];

    /// <summary>How the ledger writes a reasoning setting: as sent, or "default" when none was.</summary>
    public static string EffortName(string? reasoning) => reasoning ?? "default";

    /// <summary>The request for a streamed answer, as a company of this kind takes it.</summary>
    public static HttpRequestMessage AnswerRequest(
        OtherCompany company, string apiKey, string modelId, string? reasoning, string instructions, string readersTurn)
    {
        var body = new JsonObject
        {
            ["model"] = modelId,
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = instructions },
                new JsonObject { ["role"] = "user", ["content"] = readersTurn }),
            ["stream"] = true,
            // Without it OpenAI sends no token counts. Only ever with "stream": DeepSeek refuses it alone.
            ["stream_options"] = new JsonObject { ["include_usage"] = true },
            [KindOf(company).MaxTokensField] = MaxTokens,
        };
        if (reasoning is not null)
        {
            if (KindOf(company).ReasoningAsObject) body["reasoning"] = new JsonObject { ["effort"] = reasoning };
            else body["reasoning_effort"] = reasoning;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, $"{company.Address}/chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return request;
    }

    /// <summary>
    /// The company's models, read with this key: which also tells whether the key works. A model
    /// that can't answer in words (one for pictures or speech, say) is left out where its name says so.
    /// </summary>
    public static async Task<ModelList> ListModelsAsync(HttpClient http, OtherCompany company, string apiKey, CancellationToken cancel)
    {
        try
        {
            if (KindOf(company).ChecksKeyApart)
            {
                using var check = Get($"{company.Address}/key", apiKey);
                using var checkedKey = await http.SendAsync(check, cancel);
                if (!checkedKey.IsSuccessStatusCode)
                    return new([], ProblemOf(checkedKey.StatusCode, await checkedKey.Content.ReadAsStringAsync(cancel)));
            }

            using var request = Get($"{company.Address}/models", apiKey);
            using var reply = await http.SendAsync(request, cancel);
            var text = await reply.Content.ReadAsStringAsync(cancel);
            if (!reply.IsSuccessStatusCode) return new([], ProblemOf(reply.StatusCode, text));

            using var list = JsonDocument.Parse(text);
            if (!list.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return new([], OtherCompanyProblem.NotFound);
            var models = new List<OfferedModel>();
            foreach (var entry in data.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object || Text(entry, "id") is not { Length: > 0 } listed) continue;
                var id = KindOf(company).ListsModelsByPath && listed.StartsWith("models/", StringComparison.Ordinal) ? listed["models/".Length..] : listed;
                if (!AnswersInWords(id)) continue;
                var name = Text(entry, "name") is { Length: > 0 } given ? given : id;
                models.Add(new OfferedModel(id, name, PriceListed(entry) ?? PriceList.Find(company.Kind, id)));
            }
            return new([.. models.DistinctBy(model => model.Id).OrderBy(model => model.Name, StringComparer.OrdinalIgnoreCase)], null);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e) when (IsUnreachable(e))
        {
            return new([], OtherCompanyProblem.Unreachable);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or OperationCanceledException or InvalidOperationException)
        {
            // Not JSON, or not this style of API; or the company didn't answer in time.
            return new([], OtherCompanyProblem.NotFound);
        }
    }

    /// <summary>
    /// What a company's refusal means for the reader, from its status and what it said. A wrong
    /// key is 401 everywhere (Google's native API says 400 "API key not valid"). No money left is
    /// 402, except at OpenAI, whose 429 then names it in its code, and at Google, whose 400 or 403
    /// says the billing is off or a balance is owed; any other 429 is a busy moment, a day's
    /// quota at Google's free tier included.
    /// </summary>
    public static string ProblemOf(HttpStatusCode status, string said)
    {
        var words = said.ToLowerInvariant();
        bool Says(params string[] any) => any.Any(words.Contains);

        if (status == HttpStatusCode.Unauthorized
            || Says("api key not valid", "invalid api key", "incorrect api key", "invalid_api_key", "api_key_invalid"))
            return OtherCompanyProblem.KeyRejected;
        if (status == HttpStatusCode.PaymentRequired
            || Says("insufficient_quota", "credit_balance_exhausted", "spend_limit_exceeded", "usage_limit_exceeded",
                "insufficient balance", "insufficient credits", "prepay credit",
                "billing to be enabled", "billing is not enabled", "billing is disabled", "enable billing", "outstanding balance"))
            return OtherCompanyProblem.NoCredit;
        if (status == HttpStatusCode.NotFound
            || Says("model_not_found", "invalid model", "does not exist", "no such model", "not a valid model", "model not found",
                "is not found", "v1/responses", "not supported in the v1/chat/completions", "not a chat model"))
            return OtherCompanyProblem.NotFound;
        if (status is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
            return OtherCompanyProblem.RequestRefused;
        if (status is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway
            or HttpStatusCode.GatewayTimeout or HttpStatusCode.RequestTimeout || (int)status == 529)
            return OtherCompanyProblem.Busy;
        return OtherCompanyProblem.Failed;
    }

    /// <summary>
    /// Whether the request never reached the company: no name lookup, no connection. A call that
    /// got any answer from its servers, even an error, is not one.
    /// </summary>
    public static bool IsUnreachable(Exception e)
    {
        for (Exception? cause = e; cause is not null; cause = cause.InnerException)
        {
            if (cause is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError }
                or System.Net.Sockets.SocketException)
                return true;
        }
        return false;
    }

    /// <summary>The kind of a company, which says how its API differs from the others'.</summary>
    private static CompanyKind KindOf(OtherCompany company) => CompanyKind.Of(company.Kind) ?? CompanyKind.Other;

    /// <summary>Whether a model, by its name, answers in words: not one that makes pictures, sound or video, or only sorts or checks texts.</summary>
    private static bool AnswersInWords(string id)
    {
        string[] notWords =
        [
            "embed", "tts", "whisper", "transcribe", "dall-e", "image", "imagen", "veo", "sora", "audio", "realtime",
            "moderation", "speech", "aqa", "babbage", "davinci", "native-audio", "-live",
        ];
        var name = id.ToLowerInvariant();
        return !notWords.Any(name.Contains);
    }

    /// <summary>A price a company's own list gives (OpenRouter's: dollars per token, as text); null when it gives none.</summary>
    private static ModelPrice? PriceListed(JsonElement entry)
    {
        if (!entry.TryGetProperty("pricing", out var pricing) || pricing.ValueKind != JsonValueKind.Object) return null;
        var input = PerMillion(pricing, "prompt");
        var output = PerMillion(pricing, "completion");
        var price = new ModelPrice(input ?? 0, output ?? 0, PerMillion(pricing, "input_cache_read"), ModelPrice.FromCompany);
        // A model listed as free has no price the app can keep the budget with.
        return price.IsPrice ? price : null;
    }

    private static decimal? PerMillion(JsonElement pricing, string name) =>
        Text(pricing, name) is { } perToken && decimal.TryParse(perToken, NumberStyles.Float, CultureInfo.InvariantCulture, out var usd)
            ? usd * 1_000_000m
            : null;

    private static string? Text(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static HttpRequestMessage Get(string address, string apiKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return request;
    }
}

/// <summary>
/// One answer streamed in the OpenAI style: its text piece by piece, and at the end the tokens
/// it used, the model that wrote it and why it stopped.
/// </summary>
public sealed class OpenAiStyleAnswer : IDisposable
{
    private readonly HttpResponseMessage _reply;
    private readonly StreamReader _events;

    private OpenAiStyleAnswer(HttpResponseMessage reply, StreamReader events)
    {
        _reply = reply;
        _events = events;
    }

    /// <summary>The model that wrote the answer, as the company named it; null until it did.</summary>
    public string? Model { get; private set; }

    /// <summary>All the input tokens, those read from the company's cache among them.</summary>
    public long InputTokens { get; private set; }

    public long CachedTokens { get; private set; }

    /// <summary>The output tokens, its reasoning among them.</summary>
    public long OutputTokens { get; private set; }

    /// <summary>The cost the company reported, in US dollars; null when it reported none.</summary>
    public decimal? ReportedCostUsd { get; private set; }

    /// <summary>Why the answer stopped, as the company said it: "stop", "length", "content_filter"…</summary>
    public string? FinishReason { get; private set; }

    /// <summary>Sends the request; throws <see cref="OtherCompanyException"/> when the company refuses it.</summary>
    public static async Task<OpenAiStyleAnswer> AskAsync(HttpClient http, HttpRequestMessage request, CancellationToken cancel)
    {
        var reply = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
        try
        {
            if (!reply.IsSuccessStatusCode)
            {
                var said = await reply.Content.ReadAsStringAsync(cancel);
                throw new OtherCompanyException(OpenAiStyle.ProblemOf(reply.StatusCode, said), $"{(int)reply.StatusCode}: {said}");
            }
            return new OpenAiStyleAnswer(reply, new StreamReader(await reply.Content.ReadAsStreamAsync(cancel), Encoding.UTF8));
        }
        catch
        {
            reply.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The next piece of the answer's text; null once it has ended. Throws
    /// <see cref="OtherCompanyException"/> when the company breaks the answer off: with an error
    /// in the stream, a stop that isn't the answer's own end, or a stream cut before its end.
    /// </summary>
    /// <remarks>
    /// The token counts come on a late event, a different one at each company (on the last
    /// piece of text, or on one of their own after it), so the events are read to "[DONE]".
    /// The reasoning some companies send beside the answer is not read.
    /// </remarks>
    public async Task<string?> NextAsync(CancellationToken cancel)
    {
        while (await _events.ReadLineAsync(cancel) is { } line)
        {
            // Only "data:" lines carry the answer; lines starting ":" keep the connection open.
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var data = line["data:".Length..].Trim();
            if (data == "[DONE]") return Ended();
            if (data.Length == 0) continue;

            using var chunk = JsonDocument.Parse(data);
            var root = chunk.RootElement;
            BrokenOffBy(root);
            if (root.TryGetProperty("model", out var model) && model.ValueKind == JsonValueKind.String) Model = model.GetString();
            if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object) ReadUsage(usage);

            if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array) continue;
            foreach (var choice in choices.EnumerateArray())
            {
                if (choice.ValueKind != JsonValueKind.Object) continue;
                BrokenOffBy(choice);
                if (choice.TryGetProperty("finish_reason", out var finish) && finish.ValueKind == JsonValueKind.String)
                    FinishReason = finish.GetString();
                if (choice.TryGetProperty("delta", out var delta) && delta.ValueKind == JsonValueKind.Object
                    && delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String
                    && content.GetString() is { Length: > 0 } piece)
                    return piece;
            }
        }
        // Without "[DONE]": an answer that stopped as answers do, or one whose connection was cut.
        return FinishReason is null
            ? throw new OtherCompanyException(OtherCompanyProblem.Failed, "The answer was cut off before its end.")
            : Ended();
    }

    /// <summary>The end of the stream: null, unless the company stopped the answer for a reason of its own.</summary>
    private string? Ended() => FinishReason switch
    {
        // DeepSeek's servers were too busy to finish it.
        "insufficient_system_resource" => throw new OtherCompanyException(OtherCompanyProblem.Busy, FinishReason),
        "error" or "aborted" => throw new OtherCompanyException(OtherCompanyProblem.Failed, FinishReason),
        // "stop", "length" (the lines so far may be enough), "content_filter" (the model declined): the answer ended.
        _ => null,
    };

    /// <summary>Throws when an event says the answer broke off: OpenRouter's, at the top or on the choice, keeping the status 200.</summary>
    private static void BrokenOffBy(JsonElement element)
    {
        if (element.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
        {
            var said = error.GetRawText();
            var status = error.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var number)
                ? (HttpStatusCode)number
                : HttpStatusCode.OK;
            throw new OtherCompanyException(OpenAiStyle.ProblemOf(status, said), said);
        }
    }

    private void ReadUsage(JsonElement usage)
    {
        InputTokens = Number(usage, "prompt_tokens") ?? InputTokens;
        OutputTokens = Number(usage, "completion_tokens") ?? OutputTokens;
        // OpenAI, Google and OpenRouter say what was cached in the details; DeepSeek in its own count.
        var cached = usage.TryGetProperty("prompt_tokens_details", out var details) && details.ValueKind == JsonValueKind.Object
            ? Number(details, "cached_tokens")
            : null;
        CachedTokens = cached ?? Number(usage, "prompt_cache_hit_tokens") ?? CachedTokens;
        if (usage.TryGetProperty("cost", out var cost) && cost.ValueKind == JsonValueKind.Number) ReportedCostUsd = cost.GetDecimal();
    }

    private static long? Number(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
            ? number
            : null;

    public void Dispose()
    {
        _events.Dispose();
        _reply.Dispose();
    }
}
