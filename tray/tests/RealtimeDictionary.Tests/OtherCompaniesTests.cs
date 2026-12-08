using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FakeOtherCompanies;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Models from other companies: connecting a company by its key, its list of models, the Trial
/// before a model is added, Lookups through an added model, their cost in the one
/// ledger and the one budget, and removing a model or a company. The companies are
/// <see cref="FakeOtherCompanies"/>, answering as the OpenAI-style API does.
/// </summary>
public class OtherCompaniesTests
{
    private const string OpenAiKey = "sk-proj-not-a-real-openai-key-7Qw2";
    internal const string Mini = "gpt-5.4-mini";
    private const string MiniChoice = "openai/gpt-5.4-mini";

    /// <summary>What gpt-5.4-mini's answer costs by the price list: 1000 input tokens at $0.75, 2000 cached at $0.075, 250 output at $4.50, per million.</summary>
    private const long MiniAnswerNanoUsd = 750_000 + 150_000 + 1_125_000;

    private static async Task<JsonElement> PostAsync(TrayUnderTest tray, string path, object body)
    {
        using var reply = await tray.Window.PostAsJsonAsync(path, body);
        reply.EnsureSuccessStatusCode();
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<JsonElement> ConnectAsync(TrayUnderTest tray, string kind, string key = OpenAiKey, string? name = null, string? address = null) =>
        PostAsync(tray, "/app/api/models/connect", new { kind, key, name, address });

    private static Task<JsonElement> TryAsync(
        TrayUnderTest tray, string companyId, string modelId, decimal? inputPrice = null, decimal? outputPrice = null) =>
        PostAsync(tray, "/app/api/models/try", new { companyId, modelId, inputPrice, outputPrice });

    private static async Task ChooseAsync(TrayUnderTest tray, string model)
    {
        using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", new { model });
        reply.EnsureSuccessStatusCode();
    }

    /// <summary>Connects OpenAI and adds gpt-5.4-mini through a trial that passes; and chooses it, unless asked not to.</summary>
    internal static async Task AddMiniAsync(TrayUnderTest tray, bool choose = true)
    {
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = Mini });
        Assert.True((await TryAsync(tray, "openai", Mini)).GetProperty("added").GetBoolean());
        if (choose) await ChooseAsync(tray, MiniChoice);
    }

    private static List<string> Ids(JsonElement models) => [.. models.EnumerateArray().Select(model => model.GetProperty("id").GetString()!)];

    private static string? ProblemOf(JsonElement reply) =>
        reply.TryGetProperty("problem", out var problem) && problem.ValueKind == JsonValueKind.String ? problem.GetString() : null;

    // Connecting a company

    [Fact]
    public async Task Connecting_a_company_lists_its_models_that_answer_in_words_with_the_prices_the_app_carries()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI,
            new { id = "gpt-5.4-nano", @object = "model" }, new { id = Mini }, new { id = "dall-e-3" },
            new { id = "text-embedding-3-small" }, new { id = "gpt-realtime" }, new { id = "gpt-brand-new" });

        var reply = await ConnectAsync(tray, "openai");

        Assert.Equal("openai", reply.GetProperty("companyId").GetString());
        var models = reply.GetProperty("models");
        Assert.Equal([Mini, "gpt-5.4-nano", "gpt-brand-new"], Ids(models));
        var mini = models[0].GetProperty("price");
        Assert.Equal((0.75m, 4.50m, 0.075m, "list"),
            (mini.GetProperty("input").GetDecimal(), mini.GetProperty("output").GetDecimal(), mini.GetProperty("cachedInput").GetDecimal(), mini.GetProperty("from").GetString()));
        Assert.Equal(JsonValueKind.Null, models[2].GetProperty("price").ValueKind);
        // The list was read with the key, and nothing else was asked.
        var asked = Assert.Single(tray.Others.Requests);
        Assert.Equal(("GET", "https://api.openai.com/v1/models"), (asked.Method, asked.Uri.AbsoluteUri));
        Assert.Equal($"Bearer {OpenAiKey}", asked.Headers["Authorization"]);
        var company = Assert.Single((await tray.WindowSettingsAsync()).GetProperty("companies").EnumerateArray());
        Assert.Equal(("openai", "OpenAI", true, "7Qw2"),
            (company.GetProperty("id").GetString(), company.GetProperty("name").GetString(),
             company.GetProperty("key").GetProperty("entered").GetBoolean(), company.GetProperty("key").GetProperty("endsWith").GetString()));
        Assert.Empty(company.GetProperty("models").EnumerateArray());
    }

    [Fact]
    public async Task Google_lists_its_models_by_path_and_OpenRouter_with_its_own_prices_once_its_key_is_checked()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(Google, new { id = "models/gemini-3.5-flash-lite" });
        tray.Others.ListModels(OpenRouter,
            new
            {
                id = "vendor/model-a", name = "Vendor: Model A",
                pricing = new { prompt = "0.0000002", completion = "0.0000008", input_cache_read = "0.00000005" },
            },
            new { id = "vendor/free", name = "Vendor: Free", pricing = new { prompt = "0", completion = "0" } });

        var google = await ConnectAsync(tray, "google");
        var openRouter = await ConnectAsync(tray, "openrouter");

        Assert.Equal(["gemini-3.5-flash-lite"], Ids(google.GetProperty("models")));
        Assert.Equal(0.30m, google.GetProperty("models")[0].GetProperty("price").GetProperty("input").GetDecimal());
        // By their names, as the list shows them.
        var listed = openRouter.GetProperty("models");
        Assert.Equal(["vendor/free", "vendor/model-a"], Ids(listed));
        Assert.Equal("Vendor: Model A", listed[1].GetProperty("name").GetString());
        var price = listed[1].GetProperty("price");
        Assert.Equal((0.2m, 0.8m, 0.05m, "company"),
            (price.GetProperty("input").GetDecimal(), price.GetProperty("output").GetDecimal(), price.GetProperty("cachedInput").GetDecimal(), price.GetProperty("from").GetString()));
        // A model listed as free has no price the budget can be kept with.
        Assert.Equal(JsonValueKind.Null, listed[0].GetProperty("price").ValueKind);
        Assert.Equal(
            ["https://generativelanguage.googleapis.com/v1beta/openai/models", "https://openrouter.ai/api/v1/key", "https://openrouter.ai/api/v1/models"],
            tray.Others.Requests.Select(request => request.Uri.AbsoluteUri));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"Incorrect API key provided: sk-proj-****7Qw2.","code":"invalid_api_key"}}""", "key-rejected")]
    [InlineData(HttpStatusCode.BadRequest, """[{"error":{"code":400,"message":"API key not valid. Please pass a valid API key.","status":"INVALID_ARGUMENT"}}]""", "key-rejected")]
    [InlineData(HttpStatusCode.NotFound, """<html>Not Found</html>""", "not-found")]
    [InlineData(HttpStatusCode.OK, """<html>A web page, not an API</html>""", "not-found")]
    public async Task A_company_that_refuses_the_key_or_has_no_list_is_not_connected(HttpStatusCode status, string said, string problem)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.Serve($"{OpenAI}/models", said, status);

        var reply = await ConnectAsync(tray, "openai");

        Assert.Equal(problem, ProblemOf(reply));
        Assert.Empty((await tray.WindowSettingsAsync()).GetProperty("companies").EnumerateArray());
        Assert.False(File.Exists(Path.Combine(tray.DataFolder, "api-key-openai.bin")));
    }

    [Fact]
    public async Task OpenRouter_refusing_the_key_is_found_before_its_list_which_needs_none()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.Serve($"{OpenRouter}/key", """{"error":{"message":"No auth credentials found","code":401}}""", HttpStatusCode.Unauthorized);

        var reply = await ConnectAsync(tray, "openrouter");

        Assert.Equal("key-rejected", ProblemOf(reply));
        Assert.Equal(["https://openrouter.ai/api/v1/key"], tray.Others.Requests.Select(request => request.Uri.AbsoluteUri));
    }

    [Fact]
    public async Task A_company_that_cannot_be_reached_is_said_to_be_so()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.NoInternet = true;

        Assert.Equal("unreachable", ProblemOf(await ConnectAsync(tray, "deepseek")));
    }

    [Fact]
    public async Task Another_company_is_connected_by_the_name_and_the_web_address_the_reader_gives()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels("http://localhost:8080/v1", new { id = "llama-local" });

        var reply = await ConnectAsync(tray, "other", "local-key-0001", name: " My server ", address: " http://localhost:8080/v1/ ");

        var companyId = reply.GetProperty("companyId").GetString()!;
        Assert.Matches("^other-[0-9a-f]{8}$", companyId);
        Assert.Equal(["llama-local"], Ids(reply.GetProperty("models")));
        var company = Assert.Single((await tray.WindowSettingsAsync()).GetProperty("companies").EnumerateArray());
        Assert.Equal((companyId, "other", "My server", "http://localhost:8080/v1"),
            (company.GetProperty("id").GetString(), company.GetProperty("kind").GetString(),
             company.GetProperty("name").GetString(), company.GetProperty("address").GetString()));
    }

    [Theory]
    [InlineData("My server", "ftp://example.com/v1")]
    [InlineData("My server", "not an address")]
    [InlineData("My server", "https://example.com/v1?key=1")]
    [InlineData("My server", "http://example.com/v1")]
    [InlineData("My server", "http://203.0.113.7:8080/v1")]
    [InlineData("", "https://example.com/v1")]
    [InlineData("My server", null)]
    public async Task Another_company_needs_a_name_and_a_web_address(string name, string? address)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/models/connect", new { kind = "other", key = "k-1", name, address });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Empty(tray.Others.Requests);
    }

    [Theory]
    [InlineData("http://192.168.1.20:8080/v1")]
    [InlineData("http://gpu-box:8000/v1")]
    [InlineData("http://[::1]:8080/v1")]
    public async Task Another_company_on_the_readers_own_network_may_have_a_plain_http_address(string address)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(address, new { id = "llama-local" });

        var reply = await ConnectAsync(tray, "other", "local-key-0001", name: "My server", address: address);

        Assert.Equal(["llama-local"], Ids(reply.GetProperty("models")));
    }

    [Theory]
    [InlineData("anthropic")]
    [InlineData("OpenAI")]
    [InlineData("deepseek")]
    public async Task Another_company_cannot_take_a_name_the_ledger_gives_another_companys_calls(string name)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        var reply = await ConnectAsync(tray, "other", name: name, address: "https://example.com/v1");

        Assert.Equal("name-taken", ProblemOf(reply));
        Assert.Empty(tray.Others.Requests);
    }

    [Fact]
    public async Task Another_company_cannot_take_the_name_of_one_connected_before_but_that_one_can_get_a_new_key()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels("https://example.com/v1", new { id = "llama-big" });
        var first = await ConnectAsync(tray, "other", "k-1", name: "My server", address: "https://example.com/v1");
        var companyId = first.GetProperty("companyId").GetString()!;

        var second = await ConnectAsync(tray, "other", "k-2", name: "my server", address: "https://example.org/v1");
        var newKey = await PostAsync(tray, "/app/api/models/connect", new { companyId, key = "k-3" });

        Assert.Equal("name-taken", ProblemOf(second));
        Assert.Equal(companyId, newKey.GetProperty("companyId").GetString());
        Assert.Single((await tray.WindowSettingsAsync()).GetProperty("companies").EnumerateArray());
    }

    [Fact]
    public async Task Keys_go_in_encrypted_beside_the_Notebook_and_never_come_out()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = Mini });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var everythingShown = string.Join("\n",
            await tray.Window.GetStringAsync("/app/api/settings"),
            await tray.Window.GetStringAsync("/app/api/overview"),
            await tray.Window.GetStringAsync("/app/api/models/list?company=openai"),
            (await tray.HealthAsync()).GetRawText());
        Assert.DoesNotContain(OpenAiKey, everythingShown);
        Assert.Contains("7Qw2", everythingShown);
        // Kept for this Windows user in a file of its own, not in the Notebook.
        var keyFile = Path.Combine(tray.DataFolder, "api-key-openai.bin");
        Assert.True(File.Exists(keyFile));
        Assert.DoesNotContain(OpenAiKey, Encoding.UTF8.GetString(await File.ReadAllBytesAsync(keyFile)));
        await tray.StopAsync();
        Assert.DoesNotContain(OpenAiKey, Encoding.UTF8.GetString(await File.ReadAllBytesAsync(tray.Notebook.Path)));
        await tray.StartAgainAsync();
        // Only the company's own address was given it.
        Assert.All(tray.Others.Requests, request => Assert.StartsWith(OpenAI + "/", request.Uri.AbsoluteUri));
        Assert.All(tray.Others.Requests, request => Assert.Equal($"Bearer {OpenAiKey}", request.Headers["Authorization"]));
    }

    // The trial

    [Fact]
    public async Task A_trial_that_passes_adds_the_model_and_shows_its_answer_its_time_and_its_cost()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = Mini });

        var trial = await TryAsync(tray, "openai", Mini);

        Assert.True(trial.GetProperty("added").GetBoolean());
        Assert.Equal(MiniChoice, trial.GetProperty("choice").GetString());
        Assert.Equal(JsonValueKind.Null, trial.GetProperty("problem").ValueKind);
        Assert.Equal("The match was called off because of the heavy rain.", trial.GetProperty("sentence").GetString());
        var lines = trial.GetProperty("lines").EnumerateArray().ToDictionary(line => line.GetProperty("label").GetString()!, line => line.GetProperty("text").GetString());
        Assert.Equal("لغو کردن کاری که قرار بود انجام شود، مثل مسابقه یا جلسه.", lines["MEANING"]);
        Assert.Equal("فعل عبارتی", trial.GetProperty("kind").GetString());
        Assert.True(trial.GetProperty("totalMs").GetInt64() >= 0);
        Assert.Equal(MiniAnswerNanoUsd, trial.GetProperty("costNanoUsd").GetInt64());
        // It is a choice of the Model row now, and of the Models section; Sonnet answers until it is chosen.
        var settings = trial.GetProperty("settings");
        Assert.Contains(settings.GetProperty("models").EnumerateArray(), model =>
            (model.GetProperty("id").GetString(), model.GetProperty("name").GetString(), model.GetProperty("company").GetString()) == (MiniChoice, Mini, "OpenAI"));
        Assert.Equal(MiniChoice, settings.GetProperty("companies")[0].GetProperty("models")[0].GetProperty("choice").GetString());
        Assert.Equal("claude-sonnet-5-5", settings.GetProperty("model").GetString());
        // The trial is paid for, as a trial: no Lookup is saved.
        var call = Assert.Single(tray.Notebook.Rows("model_call"));
        Assert.Equal(("trial", "OpenAI", Mini, "none"), ((string)call["operation"]!, (string)call["company"]!, (string)call["model"]!, (string)call["effort"]!));
        Assert.Equal((1000L, 2000L, 250L, MiniAnswerNanoUsd, "done"),
            ((long)call["input_tokens"]!, (long)call["cache_read_tokens"]!, (long)call["output_tokens"]!, (long)call["cost_nano_usd"]!, (string)call["outcome"]!));
        Assert.Empty(tray.Notebook.Rows("lookup"));
    }

    [Fact]
    public async Task The_request_carries_Claudes_instructions_and_readers_turn_and_asks_for_a_stream_at_the_lowest_reasoning()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);

        var body = tray.Others.Asked[0].Json;

        Assert.Equal(Mini, body.GetProperty("model").GetString());
        Assert.True(body.GetProperty("stream").GetBoolean());
        Assert.True(body.GetProperty("stream_options").GetProperty("include_usage").GetBoolean());
        Assert.Equal(8000, body.GetProperty("max_completion_tokens").GetInt32());
        Assert.Equal("none", body.GetProperty("reasoning_effort").GetString());
        var messages = body.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal(("system", "user"), (messages[0].GetProperty("role").GetString(), messages[1].GetProperty("role").GetString()));
        // The instructions themselves are compared with Claude's below.
        Assert.EndsWith("\n\nExplanation Language: Persian", messages[0].GetProperty("content").GetString());
        // The trial's sentence, with its pointed word marked in it.
        Assert.Contains("because of the heavy rain.", messages[1].GetProperty("content").GetString());
        // Anthropic's own features stay with Anthropic.
        Assert.DoesNotContain("cache_control", tray.Others.Asked[0].Body);
        Assert.Equal("text/event-stream", tray.Others.Asked[0].Headers["Accept"]);
    }

    [Theory]
    [InlineData("deepseek", DeepSeek, "deepseek-flash", "max_tokens", "reasoning_effort")]
    [InlineData("google", Google, "gemini-3.5-flash-lite", "max_tokens", "reasoning_effort")]
    [InlineData("openrouter", OpenRouter, "vendor/model-a", "max_completion_tokens", "reasoning")]
    public async Task Each_company_is_asked_with_the_names_it_takes(string kind, string address, string model, string maxTokens, string reasoning)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(address, new { id = model, pricing = new { prompt = "0.0000001", completion = "0.0000004" } });
        await ConnectAsync(tray, kind);
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = model });

        Assert.True((await TryAsync(tray, kind, model)).GetProperty("added").GetBoolean());

        var asked = Assert.Single(tray.Others.Asked);
        Assert.Equal($"{address}/chat/completions", asked.Uri.AbsoluteUri);
        Assert.Equal(8000, asked.Json.GetProperty(maxTokens).GetInt32());
        var setting = asked.Json.GetProperty(reasoning);
        Assert.Equal("none", setting.ValueKind == JsonValueKind.Object ? setting.GetProperty("effort").GetString() : setting.GetString());
    }

    [Fact]
    public async Task A_model_that_refuses_the_lowest_reasoning_is_tried_with_the_next_and_keeps_the_one_it_took()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = "gpt-6.2-sol" });
        await ConnectAsync(tray, "openai");
        foreach (var refused in new[] { "none", "minimal" })
        {
            tray.Others.FailWith(HttpStatusCode.BadRequest,
                $$$"""{"error":{"message":"Unsupported value: 'reasoning_effort' does not support '{{{refused}}}' with this model. Supported values are: 'low', 'medium', 'high', 'xhigh', and 'max'.","type":"invalid_request_error","param":"reasoning_effort","code":"unsupported_value"}}""");
        }
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = "gpt-6.2-sol" });

        var trial = await TryAsync(tray, "openai", "gpt-6.2-sol");
        await ChooseAsync(tray, "openai/gpt-6.2-sol");
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = "gpt-6.2-sol" });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.True(trial.GetProperty("added").GetBoolean());
        Assert.Equal(["none", "minimal", "low", "low"], tray.Others.Asked.Select(asked => asked.Json.GetProperty("reasoning_effort").GetString()));
        // The refused tries cost nothing and aren't in the ledger.
        Assert.Equal([("trial", "low"), ("explain", "low")],
            tray.Notebook.Rows("model_call").Select(call => ((string)call["operation"]!, (string)call["effort"]!)));
    }

    [Fact]
    public async Task A_model_that_refuses_a_reasoning_setting_without_naming_it_is_tried_with_the_next_too()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(Google, new { id = "models/gemini-4-hydrogen" });
        await ConnectAsync(tray, "google");
        tray.Others.FailWith(HttpStatusCode.BadRequest,
            """[{"error":{"code":400,"message":"Budget 0 is invalid. This model only works in thinking mode.","status":"INVALID_ARGUMENT"}}]""");
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = "gemini-4-hydrogen" });

        var trial = await TryAsync(tray, "google", "gemini-4-hydrogen");

        Assert.True(trial.GetProperty("added").GetBoolean());
        Assert.Equal(["none", "minimal"], tray.Others.Asked.Select(asked => asked.Json.GetProperty("reasoning_effort").GetString()));
    }

    [Fact]
    public async Task A_model_that_refuses_every_reasoning_setting_and_none_is_not_added()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");
        for (var i = 0; i < 4; i++)
            tray.Others.FailWith(HttpStatusCode.BadRequest, """{"error":{"message":"Unsupported parameter.","code":"unsupported_parameter"}}""");

        var trial = await TryAsync(tray, "openai", Mini);

        Assert.False(trial.GetProperty("added").GetBoolean());
        Assert.Equal("failed", ProblemOf(trial));
        Assert.Equal(4, tray.Others.Asked.Count);
        Assert.False(tray.Others.Asked[^1].Json.TryGetProperty("reasoning_effort", out _));
        Assert.Single(tray.Notebook.Rows("model_call"));
    }

    [Fact]
    public async Task A_trial_whose_answer_has_no_Explain_lines_does_not_add_the_model_but_its_cost_counts()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");
        tray.Others.PlayBack("The phrase 'called off' means cancelled.", new() { Model = Mini });

        var trial = await TryAsync(tray, "openai", Mini);

        Assert.False(trial.GetProperty("added").GetBoolean());
        Assert.Equal("no-answer", ProblemOf(trial));
        Assert.Empty(trial.GetProperty("lines").EnumerateArray());
        Assert.Equal(MiniAnswerNanoUsd, trial.GetProperty("costNanoUsd").GetInt64());
        Assert.Equal(MiniAnswerNanoUsd, (long)Assert.Single(tray.Notebook.Rows("model_call"))["cost_nano_usd"]!);
        Assert.Empty(trial.GetProperty("settings").GetProperty("companies")[0].GetProperty("models").EnumerateArray());
    }

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired, """{"error":{"message":"Insufficient Balance","type":"unknown_error"}}""", "no-credit")]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"message":"You exceeded your current quota, please check your plan and billing details.","type":"insufficient_quota","code":"insufficient_quota"}}""", "no-credit")]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"Incorrect API key provided.","code":"invalid_api_key"}}""", "key-rejected")]
    [InlineData(HttpStatusCode.NotFound, """{"error":{"message":"The model `gpt-5.4-mini` does not exist or you do not have access to it.","code":"model_not_found"}}""", "not-found")]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"message":"Rate limit reached for requests","code":"rate_limit_exceeded"}}""", "busy")]
    [InlineData(HttpStatusCode.InternalServerError, """{"error":{"message":"The server had an error"}}""", "failed")]
    // Google's: a day's quota of its free tier is a busy moment; billing that is off, or a balance owed, is no credit.
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"code":429,"message":"Quota exceeded for metric: generate_content_free_tier_requests, limit: 250","status":"RESOURCE_EXHAUSTED"}}""", "busy")]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"code":400,"message":"Billing is not enabled for this project.","status":"FAILED_PRECONDITION"}}""", "no-credit")]
    [InlineData(HttpStatusCode.Forbidden, """{"error":{"code":403,"message":"This project has an outstanding balance.","status":"PERMISSION_DENIED"}}""", "no-credit")]
    public async Task A_trial_the_company_refuses_says_why_in_the_words_the_window_knows(HttpStatusCode status, string said, string problem)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");
        tray.Others.FailWith(status, said);

        var trial = await TryAsync(tray, "openai", Mini);

        Assert.False(trial.GetProperty("added").GetBoolean());
        Assert.Equal(problem, ProblemOf(trial));
        var key = trial.GetProperty("settings").GetProperty("companies")[0].GetProperty("key");
        Assert.Equal(problem == "key-rejected", key.GetProperty("rejected").GetBoolean());
        Assert.Equal("error", (string)Assert.Single(tray.Notebook.Rows("model_call"))["outcome"]!);
    }

    [Fact]
    public async Task A_trial_the_company_breaks_off_in_its_stream_says_why()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenRouter, new { id = "vendor/model-a", pricing = new { prompt = "0.0000001", completion = "0.0000004" } });
        await ConnectAsync(tray, "openrouter");
        tray.Others.PlayBack(CalledOffAnswer, new() { BreakAfter = 40, BrokenOffWith = new { code = 502, message = "Provider disconnected" } });

        var trial = await TryAsync(tray, "openrouter", "vendor/model-a");

        Assert.False(trial.GetProperty("added").GetBoolean());
        Assert.Equal("busy", ProblemOf(trial));
    }

    [Fact]
    public async Task A_model_whose_price_the_app_does_not_know_needs_the_readers_two_prices()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = "gpt-brand-new" });
        await ConnectAsync(tray, "openai");

        var unpriced = await TryAsync(tray, "openai", "gpt-brand-new");
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = "gpt-brand-new" });
        var priced = await TryAsync(tray, "openai", "gpt-brand-new", inputPrice: 0.5m, outputPrice: 2m);

        Assert.Equal("no-price", ProblemOf(unpriced));
        Assert.True(priced.GetProperty("added").GetBoolean());
        Assert.Single(tray.Others.Asked);
        // Cached input is priced as any input: (1000 + 2000) × $0.50 + 250 × $2, per million.
        Assert.Equal(2_000_000, priced.GetProperty("costNanoUsd").GetInt64());
        var price = priced.GetProperty("settings").GetProperty("companies")[0].GetProperty("models")[0].GetProperty("price");
        Assert.Equal((0.5m, 2m, "reader"), (price.GetProperty("input").GetDecimal(), price.GetProperty("output").GetDecimal(), price.GetProperty("from").GetString()));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(0.5, -1)]
    [InlineData(0.5, 5000)]
    public async Task A_price_typed_must_be_a_price(double input, double output)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = "gpt-brand-new" });
        await ConnectAsync(tray, "openai");

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/models/try",
            new { companyId = "openai", modelId = "gpt-brand-new", inputPrice = (decimal)input, outputPrice = (decimal)output });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Empty(tray.Others.Asked);
    }

    [Fact]
    public async Task Only_a_model_added_can_be_chosen()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenAI, new { id = Mini });
        await ConnectAsync(tray, "openai");

        using var reply = await tray.Window.PostAsJsonAsync("/app/api/settings", new { model = MiniChoice });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
    }

    // Lookups through an added model

    [Fact]
    public async Task An_Explain_through_an_added_model_streams_to_the_panel_and_is_saved_with_its_company_and_model()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = "gpt-5.4-mini-2026-03-17" });

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Empty(tray.Claude.Requests);
        Assert.Contains(("MEANING", "پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع)."), LinesIn(events));
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        var answer = Assert.Single(tray.Notebook.Rows("answer"));
        Assert.Equal(("OpenAI", "gpt-5.4-mini-2026-03-17", "none"), ((string)answer["company"]!, (string)answer["model"]!, (string)answer["effort"]!));
        var call = tray.Notebook.Rows("model_call")[^1];
        Assert.Equal(("explain", "OpenAI", "gpt-5.4-mini-2026-03-17", MiniAnswerNanoUsd),
            ((string)call["operation"]!, (string)call["company"]!, (string)call["model"]!, (long)call["cost_nano_usd"]!));
        Assert.Equal(events[^1].GetProperty("lookupId").GetString(), (string?)call["lookup_id"]);
    }

    [Fact]
    public async Task An_added_model_is_sent_the_same_readers_turn_Claude_is()
    {
        await using var claudes = await TrayUnderTest.StartAsync();
        claudes.Claude.PlayBack(TurnedDownAnswer);
        await claudes.ExplainAsync(TurnedDown()).ToListAsync();
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = Mini });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var messages = tray.Others.Asked[^1].Json.GetProperty("messages");
        Assert.Equal(ReadersTurn(claudes, 0), messages[1].GetProperty("content").GetString());
        var system = claudes.Claude.Requests[0].Json.GetProperty("system");
        Assert.Equal($"{system[0].GetProperty("text").GetString()}\n\n{system[1].GetProperty("text").GetString()}", messages[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task More_and_another_meaning_go_through_the_added_model_and_are_saved_with_its_company()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = Mini });
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        tray.Others.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»", new() { Model = Mini });
        tray.Others.PlayBack(AnswerFor("down", "down", "down"), new() { Model = Mini });

        var more = await tray.MoreAsync(lookupId).ToListAsync();
        var another = await tray.AnotherMeaningAsync(lookupId).ToListAsync();

        Assert.True(more[^1].GetProperty("saved").GetBoolean());
        Assert.True(another[^1].GetProperty("saved").GetBoolean());
        Assert.Empty(tray.Claude.Requests);
        Assert.Equal(("OpenAI", Mini), ((string)Assert.Single(tray.Notebook.Rows("more"))["company"]!, (string)tray.Notebook.Rows("more")[0]["model"]!));
        Assert.All(tray.Notebook.Rows("answer"), answer => Assert.Equal("OpenAI", answer["company"]));
        Assert.Equal(["trial", "explain", "more", "another-meaning"], tray.Notebook.Rows("model_call").Select(call => (string)call["operation"]!));
        Assert.All(tray.Notebook.Rows("model_call"), call => Assert.Equal("OpenAI", call["company"]));
    }

    [Fact]
    public async Task An_answer_without_the_Explain_lines_cannot_be_explained_saves_nothing_and_still_costs()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack("Sure! 'Turned it down' means he refused the offer.", new() { Model = Mini });

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("failed", events[^1].GetProperty("kind").GetString());
        Assert.Empty(tray.Notebook.Rows("lookup"));
        var call = tray.Notebook.Rows("model_call")[^1];
        Assert.Equal(("explain", MiniAnswerNanoUsd), ((string)call["operation"]!, (long)call["cost_nano_usd"]!));
    }

    [Fact]
    public async Task A_refused_key_or_no_credit_is_couldnt_explain_this_for_another_companys_model_not_the_stop()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);
        tray.Others.FailWith(HttpStatusCode.Unauthorized, """{"error":{"message":"Incorrect API key provided.","code":"invalid_api_key"}}""");

        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("failed", Assert.Single(events).GetProperty("kind").GetString());
        Assert.Equal("none", (await tray.OverviewAsync()).GetProperty("notice").GetString());
        var settings = await tray.WindowSettingsAsync();
        Assert.True(settings.GetProperty("companies")[0].GetProperty("key").GetProperty("rejected").GetBoolean());
        Assert.False(settings.GetProperty("key").GetProperty("rejected").GetBoolean());
    }

    [Fact]
    public async Task The_cost_is_the_one_the_reply_reports_when_it_reports_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Others.ListModels(OpenRouter, new { id = "vendor/model-a", pricing = new { prompt = "0.0000002", completion = "0.0000008" } });
        await ConnectAsync(tray, "openrouter");
        tray.Others.PlayBack(CalledOffAnswer, new() { Model = "vendor/model-a", CostUsd = 0.0123m });
        await TryAsync(tray, "openrouter", "vendor/model-a");
        await ChooseAsync(tray, "openrouter/vendor/model-a");
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = "vendor/model-a" });

        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        var calls = tray.Notebook.Rows("model_call");
        Assert.Equal(12_300_000L, calls[0]["cost_nano_usd"]);
        // Without a report, the model's price from the company's list: (1000 + 2000) × $0.20 + 250 × $0.80, per million.
        Assert.Equal(800_000L, calls[1]["cost_nano_usd"]);
        Assert.Equal("OpenRouter", calls[1]["company"]);
    }

    [Fact]
    public async Task The_10_dollar_reminder_and_the_20_dollar_stop_count_every_company_together()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer, new FakeClaude.RecordedCall { OutputTokens = 1_000_000 });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await AddMiniAsync(tray);
        var beforeOthers = (await tray.OverviewAsync()).GetProperty("notice").GetString();
        tray.Others.PlayBack(AnswerFor("offered", "offer", "offered"), new() { Model = Mini, CostUsd = 10m });
        await tray.ExplainAsync(TurnedDown("offered")).ToListAsync();
        var asked = tray.Others.Asked.Count;

        var stopped = await tray.ExplainAsync(TurnedDown("job")).ToListAsync();
        var trial = await TryAsync(tray, "openai", "gpt-5.4-nano");
        await ChooseAsync(tray, "claude-sonnet-5-5");
        var claudeStopped = await tray.ExplainAsync(TurnedDown("him")).ToListAsync();

        Assert.Equal("none", beforeOthers);
        Assert.Equal("month-limit", Assert.Single(stopped).GetProperty("kind").GetString());
        Assert.Equal("month-limit", ProblemOf(trial));
        Assert.Equal("month-limit", Assert.Single(claudeStopped).GetProperty("kind").GetString());
        Assert.Equal(asked, tray.Others.Asked.Count);
        Assert.Single(tray.Claude.Requests);
    }

    [Fact]
    public async Task Anthropics_spend_limit_stops_only_Claudes_models_and_only_Anthropic_lifts_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray, choose: false);
        tray.Claude.FailWith(HttpStatusCode.BadRequest, "invalid_request_error", "You have reached your specified workspace API usage limits.");
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await ChooseAsync(tray, MiniChoice);
        var whileOthersAnswer = (await tray.OverviewAsync()).GetProperty("notice").GetString();

        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = Mini });
        var events = await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await ChooseAsync(tray, "claude-sonnet-5-5");

        Assert.Equal("none", whileOthersAnswer);
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        Assert.Equal("spend-limit", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    [Fact]
    public async Task The_Anthropic_key_matters_only_while_one_of_Claudes_models_answers()
    {
        await using var tray = await TrayUnderTest.StartAsync(apiKey: null);
        await AddMiniAsync(tray);
        var notice = (await tray.OverviewAsync()).GetProperty("notice").GetString();
        await ChooseAsync(tray, "claude-sonnet-5-5");

        Assert.Equal("none", notice);
        Assert.Equal("key-missing", (await tray.OverviewAsync()).GetProperty("notice").GetString());
    }

    // Keeping and removing

    [Fact]
    public async Task An_added_model_and_the_choice_of_it_stay_across_a_restart()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);

        await tray.RestartAsync();
        tray.Others.PlayBack(TurnedDownAnswer, new() { Model = Mini });
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal(MiniChoice, (await tray.WindowSettingsAsync()).GetProperty("model").GetString());
        Assert.Equal(2, tray.Others.Asked.Count);
    }

    [Fact]
    public async Task Removing_the_model_in_use_goes_back_to_Sonnet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);

        var settings = await PostAsync(tray, "/app/api/models/remove", new { model = MiniChoice });
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();

        Assert.Equal("claude-sonnet-5-5", settings.GetProperty("model").GetString());
        Assert.DoesNotContain(settings.GetProperty("models").EnumerateArray(), model => model.GetProperty("id").GetString() == MiniChoice);
        // The company and its key stay.
        Assert.Single(settings.GetProperty("companies").EnumerateArray());
        Assert.Single(tray.Claude.Requests);
    }

    [Fact]
    public async Task Removing_a_company_takes_its_key_and_its_models_and_goes_back_to_Sonnet()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);

        var settings = await PostAsync(tray, "/app/api/models/remove", new { companyId = "openai" });
        await tray.RestartAsync();

        Assert.Empty(settings.GetProperty("companies").EnumerateArray());
        Assert.Equal("claude-sonnet-5-5", settings.GetProperty("model").GetString());
        Assert.False(File.Exists(Path.Combine(tray.DataFolder, "api-key-openai.bin")));
        Assert.Equal(3, (await tray.WindowSettingsAsync()).GetProperty("models").GetArrayLength());
        // What it cost stays in the ledger.
        Assert.Equal("OpenAI", Assert.Single(tray.Notebook.Rows("model_call"))["company"]);
    }

    [Theory]
    [InlineData("""{"model":"openai/not-added"}""", HttpStatusCode.NotFound)]
    [InlineData("""{"companyId":"deepseek"}""", HttpStatusCode.NotFound)]
    [InlineData("""{"model":"openai/gpt-5.4-mini","companyId":"openai"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{}""", HttpStatusCode.BadRequest)]
    public async Task Removing_what_is_not_there_is_refused(string request, HttpStatusCode status)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await AddMiniAsync(tray);

        using var reply = await tray.Window.PostAsync("/app/api/models/remove", new StringContent(request, Encoding.UTF8, "application/json"));

        Assert.Equal(status, reply.StatusCode);
        Assert.Equal(MiniChoice, (await tray.WindowSettingsAsync()).GetProperty("model").GetString());
    }

    // The Notebook's file

    [Fact]
    public async Task A_Notebook_of_version_6_gets_the_company_of_every_answer_More_and_call_which_was_Anthropic()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        var lookupId = (await tray.ExplainAsync(TurnedDown()).ToListAsync())[^1].GetProperty("lookupId").GetString()!;
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(lookupId).ToListAsync();
        await tray.StopAsync();
        tray.Notebook.Change(NotebookFile.BackToVersion6);

        await tray.StartAgainAsync();

        Assert.Equal(8L, tray.Notebook.Version);   // brought up to the newest version, through 7
        Assert.Equal("Anthropic", Assert.Single(tray.Notebook.Rows("answer"))["company"]);
        Assert.Equal("Anthropic", Assert.Single(tray.Notebook.Rows("more"))["company"]);
        Assert.All(tray.Notebook.Rows("model_call"), call => Assert.Equal("Anthropic", call["company"]));
    }

    [Fact]
    public async Task The_full_backup_gives_each_answer_its_company()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Claude.PlayBack(TurnedDownAnswer);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();
        await AddMiniAsync(tray);
        tray.Others.PlayBack(AnswerFor("offered", "offer", "offered"), new() { Model = Mini });
        await tray.ExplainAsync(TurnedDown("offered")).ToListAsync();

        await tray.BackupAsync();

        var answers = new WorkbookFile(tray.ChooseFile(tray.FilesAsked.Last())!).Rows("جواب‌ها");
        Assert.Equal([("Anthropic", "claude-sonnet-5-5"), ("OpenAI", Mini)], answers.Select(row => (row["شرکت"], row["مدل"])));
    }
}
