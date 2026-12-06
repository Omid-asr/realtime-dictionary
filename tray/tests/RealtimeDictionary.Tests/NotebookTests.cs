using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The Notebook section of the main window («دفترچه‌ی کلمه‌ها»): every saved Lookup, to
/// review. The list comes in pages, newest first, by Reading Source or by Expression A–Z,
/// narrowed by one search box and a filter; a row opens to the full Explanation the panel
/// showed. Nothing in it leads back to the page it was read on.
/// </summary>
public class NotebookTests
{
    private const string PutUpWithSentence = "She puts up with the long commute because she loves the job.";
    private const string JumpTheGunSentence = "Buying a house now would be jumping the gun.";
    private const string CouncilSentence = "The council turned down the plan for a new road.";

    private const string PutUpWith =
        "EXPRESSION: puts up with — put up with\n" +
        "HIGHLIGHT: puts up with\n" +
        "PRONUNCIATION: /pʊt ʌp wɪð/\n" +
        "KIND: phrasal verb\n" +
        "MEANING: چیزِ ناخوشایندی را بی‌شکایت تحمل کردن.\n" +
        "EQUIVALENTS: «تحمل کردن»، «ساختن با چیزی»";

    private const string JumpTheGun =
        "EXPRESSION: jumping the gun — jump the gun\n" +
        "HIGHLIGHT: jumping the gun\n" +
        "PRONUNCIATION: /dʒʌmp ðə ɡʌn/\n" +
        "KIND: idiom, informal\n" +
        "MEANING: زودتر از موقع دست به کاری زدن.\n" +
        "EQUIVALENTS: «عجله کردن»، «پیش‌دستی کردن»";

    private const string CouncilTurnedDown =
        "EXPRESSION: turned down — turn (something) down\n" +
        "HIGHLIGHT: turned | down\n" +
        "PRONUNCIATION: /ˌtɜːn ˈdaʊn/\n" +
        "KIND: phrasal verb\n" +
        "MEANING: پیشنهاد یا درخواستی را نپذیرفتن.\n" +
        "EQUIVALENTS: «رد کردن»";

    private const string Offered =
        "EXPRESSION: offered — offer\n" +
        "HIGHLIGHT: offered\n" +
        "PRONUNCIATION: /ˈɒfə/\n" +
        "KIND: word\n" +
        "MEANING: چیزی را به کسی پیشنهاد دادن.\n" +
        "EQUIVALENTS: «پیشنهاد دادن»";

    /// <summary>Looks a word up at this time and gives back the saved Lookup's id.</summary>
    private static async Task<string> LookUpAsync(TrayUnderTest tray, int minute, string answer, object click)
    {
        tray.Clock.Now = new DateTimeOffset(2026, 12, 6, 10, minute, 0, TimeSpan.Zero);
        tray.Claude.PlayBack(answer);
        var events = await tray.ExplainAsync(click).ToListAsync();
        Assert.True(events[^1].GetProperty("saved").GetBoolean());
        return events[^1].GetProperty("lookupId").GetString()!;
    }

    internal static Task<string> JobOfferAsync(TrayUnderTest tray, int minute) =>
        LookUpAsync(tray, minute, TurnedDownAnswer, TurnedDown());

    private static Task<string> CommuteAsync(TrayUnderTest tray, int minute) =>
        LookUpAsync(tray, minute, PutUpWith, TurnedDown("puts", PutUpWithSentence, "The commuter's diary", "https://news.example.org/diary"));

    private static Task<string> HouseAsync(TrayUnderTest tray, int minute) =>
        LookUpAsync(tray, minute, JumpTheGun, TurnedDown("jumping", JumpTheGunSentence, "Is now the time to buy?", "https://example.com/buy"));

    private static Task<string> CouncilAsync(TrayUnderTest tray, int minute) =>
        LookUpAsync(tray, minute, CouncilTurnedDown, TurnedDown("turned", CouncilSentence, "Road plan rejected", "https://news.example.org/council"));

    private static Task<string> OfferedAsync(TrayUnderTest tray, int minute) =>
        LookUpAsync(tray, minute, Offered, TurnedDown("offered"));

    internal static List<string> IdsIn(JsonElement page) =>
        [.. page.GetProperty("lookups").EnumerateArray().Select(row => row.GetProperty("id").GetString()!)];

    private static List<int[]> Spans(JsonElement spans) =>
        [.. spans.EnumerateArray().Select(span => span.EnumerateArray().Select(n => n.GetInt32()).ToArray())];

    // The list

    [Fact]
    public async Task The_list_shows_every_Lookup_newest_first_with_its_Expression_its_sentence_in_bold_and_its_Persian()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        var house = await HouseAsync(tray, 3);

        var page = await tray.NotebookAsync();

        Assert.Equal([house, commute, jobOffer], IdsIn(page));
        Assert.Equal(3, page.GetProperty("total").GetInt32());
        var row = page.GetProperty("lookups")[2];
        Assert.Equal("turn (something) down", row.GetProperty("expression").GetString());
        Assert.Equal(TurnedDownSentence, row.GetProperty("sentence").GetString());
        // "turned" and "down" of "They offered him the job, but he turned it down."
        Assert.Equal([[33, 6], [43, 4]], Spans(row.GetProperty("bold")));
        Assert.Equal("«رد کردن»، «قبول نکردن»", row.GetProperty("short").GetString());
        Assert.Equal("A job offer", row.GetProperty("source").GetProperty("name").GetString());
        Assert.Equal("example.com", row.GetProperty("source").GetProperty("website").GetString());
        Assert.Equal("2026-12-06T10:01:00.000Z", row.GetProperty("createdAt").GetString());
        Assert.Equal(1, row.GetProperty("seen").GetInt32());
    }

    [Fact]
    public async Task A_long_sentence_shows_its_part_around_the_Expression_with_the_Expression_in_bold()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        const string rainSentence =
            "After three weeks of heavy rain, with the river rising every night and the fields along the valley already " +
            "under water, the organisers finally called off the summer fair, although many of the stallholders had " +
            "already paid for their pitches and some had travelled from as far away as Scotland.";
        await LookUpAsync(tray, 1, AnswerFor("called off", "call (something) off", "called off"), TurnedDown("off", rainSentence));

        var row = (await tray.NotebookAsync()).GetProperty("lookups")[0];

        var shown = row.GetProperty("sentence").GetString()!;
        Assert.Equal(
            "After three weeks of heavy rain, with the river rising every night and the fields along the valley already " +
            "under water, the organisers finally called off the summer fair…",
            shown);
        var bold = Assert.Single(Spans(row.GetProperty("bold")));
        Assert.Equal("called off", shown.Substring(bold[0], bold[1]));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("Name, informal")]
    [InlineData("name , informal")]
    public async Task A_Lookup_whose_answer_on_show_is_a_name_is_left_out(string kind)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        // "Not this meaning?" brought a name: the Lookup keeps the answer, but shows it as a name.
        tray.Claude.PlayBack($"EXPRESSION: down — Down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: {kind}\nMEANING: نامِ یک شهرستان.\nEQUIVALENTS: «داون»");
        await tray.AnotherMeaningAsync(jobOffer).ToListAsync();

        Assert.Equal(0, (await tray.NotebookAsync()).GetProperty("total").GetInt32());
        using var inFull = await tray.Window.GetAsync($"/app/api/notebook/{jobOffer}");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, inFull.StatusCode);
    }

    [Fact]
    public async Task Nothing_in_the_Notebook_leads_back_to_the_page_it_was_read_on()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(jobOffer).ToListAsync();

        var list = await tray.Window.GetStringAsync("/app/api/notebook?order=source");
        var inFull = await tray.Window.GetStringAsync($"/app/api/notebook/{jobOffer}");
        foreach (var reply in new[] { list, inFull })
        {
            Assert.DoesNotContain("job-offer", reply);
            Assert.DoesNotContain("https://", reply);
        }
        // The page makes no link: no <a>, and nothing it shows becomes an address.
        Assert.DoesNotContain("<a ", await tray.Window.GetStringAsync("/app/"));
        foreach (var script in new[] { "main-window.js", "notebook.js" })
        {
            var page = await tray.Window.GetStringAsync($"/app/{script}");
            Assert.DoesNotContain("createElement(\"a\")", page);
            Assert.DoesNotContain("href", page);
        }
    }

    // Pages

    /// <summary>
    /// A Notebook of 3,000 Lookups: one looked up now, and 2,999 more like it made straight
    /// in the file, one a minute from 1 November, each with its own answer. Gives back the
    /// newest Lookup's id.
    /// </summary>
    internal static async Task<string> WithThreeThousandLookupsAsync(TrayUnderTest tray)
    {
        var newest = await JobOfferAsync(tray, 1);
        tray.Notebook.Change("""
            WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 2999)
            INSERT INTO lookup (id, created_at, changed_at, device_id, reading_source_id, reading_app, started_by,
                                explanation_language, pointed_word, pointed_word_start, expression, dictionary_form,
                                highlight, highlight_spans, sentence, sentence_key, sent_text)
            SELECT printf('00000000-0000-7000-8000-%012d', i),
                   strftime('%Y-%m-%dT%H:%M:%S.000Z', '2026-11-01', '+' || i || ' minutes'), created_at, device_id,
                   reading_source_id, reading_app, started_by, explanation_language, pointed_word, pointed_word_start,
                   expression, dictionary_form, highlight, highlight_spans, sentence, sentence_key || i, sent_text
              FROM n, lookup;
            INSERT INTO answer (id, created_at, changed_at, device_id, lookup_id, position, lines, prompt_version, model, effort)
            SELECT printf('00000000-0000-7000-9000-%012d', CAST(substr(l.id, 25) AS INTEGER)), l.created_at, l.created_at,
                   a.device_id, l.id, 1, a.lines, a.prompt_version, a.model, a.effort
              FROM lookup l, answer a WHERE l.id LIKE '00000000-0000-7000-8000-%';
            """);
        return newest;
    }

    /// <summary>The id of the Lookup made i minutes into November by <see cref="WithThreeThousandLookupsAsync"/>.</summary>
    private static string Made(int i) => $"00000000-0000-7000-8000-{i:D12}";

    [Fact]
    public async Task The_list_comes_in_pages()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var newest = await WithThreeThousandLookupsAsync(tray);

        var first = await tray.NotebookAsync();
        var second = await tray.NotebookAsync("?from=50");
        var last = await tray.NotebookAsync("?from=2950");
        var bySource = await tray.NotebookAsync("?order=source&from=1500");
        var beyond = await tray.NotebookAsync("?from=3000");

        Assert.Equal(3000, first.GetProperty("total").GetInt32());
        Assert.Equal(50, first.GetProperty("lookups").GetArrayLength());
        Assert.Equal(newest, IdsIn(first)[0]);
        Assert.Equal(Made(2999), IdsIn(first)[1]);
        Assert.Equal(Made(2950), IdsIn(second)[0]);
        Assert.Equal([.. Enumerable.Range(1, 50).Reverse().Select(Made)], IdsIn(last));
        Assert.Equal(Made(1500), IdsIn(bySource)[0]);
        Assert.Empty(IdsIn(beyond));
        Assert.Equal(3000, beyond.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("?order=oldest")]
    [InlineData("?filter=deleted")]
    [InlineData("?from=-1")]
    [InlineData("?from=many")]
    public async Task A_list_the_page_does_not_ask_for_is_refused(string query)
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.Window.GetAsync($"/app/api/notebook{query}");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, reply.StatusCode);
    }

    // Other orders

    [Fact]
    public async Task By_Reading_Source_the_pages_of_one_website_come_together_the_latest_read_first()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // example.com, "A job offer"
        var commute = await CommuteAsync(tray, 2);     // news.example.org, "The commuter's diary"
        var house = await HouseAsync(tray, 3);         // example.com, "Is now the time to buy?"
        var council = await CouncilAsync(tray, 4);     // news.example.org, "Road plan rejected"
        var offered = await OfferedAsync(tray, 5);     // example.com, "A job offer" again

        var page = await tray.NotebookAsync("?order=source");

        // example.com was read last, and on it "A job offer"; within a page, the newest first.
        Assert.Equal([offered, jobOffer, house, council, commute], IdsIn(page));
        var rows = page.GetProperty("lookups").EnumerateArray().ToList();
        Assert.Equal(
            ["example.com", "example.com", "example.com", "news.example.org", "news.example.org"],
            rows.Select(row => row.GetProperty("source").GetProperty("website").GetString()));
        // Each row says which group it heads or belongs to: its Reading Source.
        var groups = rows.Select(row => row.GetProperty("group").GetString()).ToList();
        Assert.Equal(groups[0], groups[1]);
        Assert.Equal(4, groups.Distinct().Count());
    }

    [Fact]
    public async Task A_to_Z_orders_by_the_Expressions_dictionary_form_and_groups_its_sentences_under_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // turn (something) down
        var commute = await CommuteAsync(tray, 2);     // put up with
        var house = await HouseAsync(tray, 3);         // jump the gun
        var council = await CouncilAsync(tray, 4);     // turn (something) down, in another sentence

        var page = await tray.NotebookAsync("?order=az");

        Assert.Equal([house, commute, council, jobOffer], IdsIn(page));
        var groups = page.GetProperty("lookups").EnumerateArray().Select(row => row.GetProperty("group").GetString()).ToList();
        Assert.Equal(groups[2], groups[3]);
        Assert.Equal(3, groups.Distinct().Count());
    }

    [Fact]
    public async Task A_to_Z_puts_a_word_with_accents_among_its_letters()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var eatOut = await LookUpAsync(tray, 1, AnswerFor("eat out", "eat out", "eat out"), TurnedDown("eat", "Let's eat out tonight."));
        var dwell = await LookUpAsync(tray, 2, AnswerFor("dwell on", "dwell on", "dwell on"), TurnedDown("dwell", "Don't dwell on the past."));
        var dejaVu = await LookUpAsync(tray, 3, AnswerFor("déjà vu", "Déjà vu", "déjà vu"), TurnedDown("déjà", "I had a strong sense of déjà vu."));
        var deal = await LookUpAsync(tray, 4, AnswerFor("deal with", "deal with", "deal with"), TurnedDown("deal", "She had to deal with it alone."));

        Assert.Equal([deal, dejaVu, dwell, eatOut], IdsIn(await tray.NotebookAsync("?order=az")));
    }

    [Fact]
    public async Task Newest_first_has_no_groups()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await JobOfferAsync(tray, 1);

        var row = (await tray.NotebookAsync("?order=newest")).GetProperty("lookups")[0];

        Assert.Equal(JsonValueKind.Null, row.GetProperty("group").ValueKind);
    }

    // Search

    [Theory]
    [InlineData("JUMP the", "house")]                  // the Expression, whatever the case
    [InlineData("jumping", "house")]                   // the Expression as in the sentence
    [InlineData("turn down", "jobOffer council")]      // its words, wherever they stand
    [InlineData("commute", "commute")]                 // the sentence
    [InlineData("تحمل", "commute")]                    // the Persian
    [InlineData("پیش دستي", "house")]                  // typed with a space for the half-space, and an Arabic ye
    [InlineData("بی شکایت", "commute")]                // the half-space of «بی‌شکایت»
    [InlineData("example.com", "")]                    // not the website: only the Expression, the sentence and the Persian
    [InlineData("roof", "")]
    public async Task One_search_box_finds_the_English_Expression_the_sentence_and_the_Persian(string search, string found)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var ids = new Dictionary<string, string>
        {
            ["jobOffer"] = await JobOfferAsync(tray, 1),
            ["commute"] = await CommuteAsync(tray, 2),
            ["house"] = await HouseAsync(tray, 3),
            ["council"] = await CouncilAsync(tray, 4),
        };

        var page = await tray.NotebookAsync($"?search={Uri.EscapeDataString(search)}");

        var expected = found.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(name => ids[name]).ToList();
        Assert.Equal(expected.Order(), IdsIn(page).Order());
        Assert.Equal(expected.Count, page.GetProperty("total").GetInt32());
    }

    // Filters, on the marks as they are stored (ticket 10 sets them from the Notebook)

    private const string GeneralId = "00000000-0000-7000-8000-000000000001";

    /// <summary>Marks an Expression Known, as the Notebook stores it: by its dictionary form, compared in lower case.</summary>
    private static void MarkKnown(TrayUnderTest tray, string dictionaryForm, bool deleted = false)
    {
        var device = Assert.Single(tray.Notebook.Rows("this_device"))["id"];
        tray.Notebook.Change("""
            INSERT INTO known (id, created_at, changed_at, device_id, deleted, dictionary_form)
            VALUES ($id, '2026-12-06T11:00:00.000Z', '2026-12-06T11:00:00.000Z', $device, $deleted, $form)
            """, ("$id", Guid.CreateVersion7().ToString()), ("$device", device), ("$deleted", deleted ? 1 : 0), ("$form", dictionaryForm));
    }

    [Fact]
    public async Task Filters_show_only_the_Flagged_the_rejected_the_General_or_the_Known_Lookups()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        var house = await HouseAsync(tray, 3);
        var council = await CouncilAsync(tray, 4);
        var offered = await OfferedAsync(tray, 5);
        tray.Notebook.Change("UPDATE lookup SET flagged = 1, flag_note = 'خشک است' WHERE id = $id", ("$id", commute));
        tray.Claude.PlayBack(AnswerFor("jumping", "jump", "jumping"));
        await tray.AnotherMeaningAsync(house).ToListAsync();
        tray.Notebook.Change("UPDATE lookup SET reading_source_id = $general WHERE id = $id", ("$general", GeneralId), ("$id", council));
        MarkKnown(tray, "offer");

        Assert.Equal([council, house, commute, jobOffer], IdsIn(await tray.NotebookAsync()));
        Assert.Equal([commute], IdsIn(await tray.NotebookAsync("?filter=flagged")));
        Assert.Equal([house], IdsIn(await tray.NotebookAsync("?filter=rejected")));
        Assert.Equal([council], IdsIn(await tray.NotebookAsync("?filter=general")));
        Assert.Equal([offered], IdsIn(await tray.NotebookAsync("?filter=known")));
        var general = (await tray.NotebookAsync("?filter=general")).GetProperty("lookups")[0].GetProperty("source");
        Assert.True(general.GetProperty("general").GetBoolean());
    }

    [Fact]
    public async Task A_Known_Expression_leaves_the_main_list_with_all_its_Lookups_and_comes_back_with_the_Known_filter()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        var council = await CouncilAsync(tray, 3);
        MarkKnown(tray, "turn (something) down");
        // A mark taken off is kept with a deleted mark, and counts for nothing.
        MarkKnown(tray, "put up with", deleted: true);

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        Assert.Equal([commute], IdsIn(await tray.NotebookAsync("?order=az")));
        Assert.Empty(IdsIn(await tray.NotebookAsync("?search=council")));
        Assert.Equal([council, jobOffer], IdsIn(await tray.NotebookAsync("?filter=known")));
        Assert.Equal([council], IdsIn(await tray.NotebookAsync("?filter=known&search=council")));
        Assert.Equal(1, (await tray.NotebookAsync()).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task The_other_filters_show_a_Known_Expressions_Lookups_too()
    {
        // A poor answer stays easy to find for the next quality check, Known or not.
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var council = await CouncilAsync(tray, 2);
        tray.Notebook.Change("UPDATE lookup SET flagged = 1 WHERE id = $id", ("$id", jobOffer));
        tray.Notebook.Change("UPDATE lookup SET reading_source_id = $general WHERE id = $id", ("$general", GeneralId), ("$id", council));
        MarkKnown(tray, "turn (something) down");

        Assert.Empty(IdsIn(await tray.NotebookAsync()));
        Assert.Equal([jobOffer], IdsIn(await tray.NotebookAsync("?filter=flagged")));
        Assert.Equal([council], IdsIn(await tray.NotebookAsync("?filter=general")));
    }

    [Fact]
    public async Task The_Known_marks_table_is_ready_for_syncing_like_every_record()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        Assert.Contains("known", tray.Notebook.Tables());
        Assert.Equal(5L, tray.Notebook.Version);
        MarkKnown(tray, "offer");
        var known = Assert.Single(tray.Notebook.Rows("known"));
        Assert.Equal(
            ["id", "created_at", "changed_at", "device_id", "owner_id", "deleted", "dictionary_form"],
            known.Keys);
    }

    // A row opened

    [Fact]
    public async Task A_row_opens_to_the_Explanation_the_panel_showed_with_its_More_and_how_many_times_it_was_seen()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.ExplainAsync(TurnedDown()).ToListAsync();   // a repeat
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(jobOffer).ToListAsync();

        var lookup = await tray.LookupInFullAsync(jobOffer);

        Assert.Equal("turn (something) down", lookup.GetProperty("expression").GetString());
        Assert.Equal(2, lookup.GetProperty("seen").GetInt32());
        Assert.Equal("Persian", lookup.GetProperty("language").GetString());
        var answer = lookup.GetProperty("answer");
        Assert.Equal("/ˌtɜːn ˈdaʊn/", answer.GetProperty("PRONUNCIATION").GetString());
        Assert.Equal("turned it down — turn (something) down", answer.GetProperty("EXPRESSION").GetString());
        Assert.Equal("phrasal verb", answer.GetProperty("KIND").GetString());
        Assert.Equal("پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).", answer.GetProperty("MEANING").GetString());
        Assert.Equal("«رد کردن»، «قبول نکردن»", answer.GetProperty("EQUIVALENTS").GetString());
        // The kind as the panel shows it, in the Explanation Language.
        Assert.Equal("فعل عبارتی", lookup.GetProperty("kind").GetString());
        var more = lookup.GetProperty("more");
        Assert.Equal("The bank turned her down.", more.GetProperty("lines").GetProperty("EXAMPLE").GetString());
        Assert.Equal([[9, 6], [20, 4]], Spans(more.GetProperty("exampleMarks")));
        Assert.Equal("«بانک درخواستش را رد کرد.»", more.GetProperty("lines").GetProperty("TRANSLATION").GetString());
    }

    [Fact]
    public async Task A_row_whose_More_was_never_opened_has_none()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);

        var lookup = await tray.LookupInFullAsync(jobOffer);

        Assert.Equal(JsonValueKind.Null, lookup.GetProperty("more").ValueKind);
        Assert.Equal(1, lookup.GetProperty("seen").GetInt32());
    }

    [Fact]
    public async Task After_Not_this_meaning_the_row_shows_the_new_answer()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        tray.Claude.PlayBack(
            "EXPRESSION: down — down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: word\nMEANING: به سمتِ پایین.\nEQUIVALENTS: «پایین»");
        await tray.AnotherMeaningAsync(jobOffer).ToListAsync();

        var row = (await tray.NotebookAsync()).GetProperty("lookups")[0];
        var lookup = await tray.LookupInFullAsync(jobOffer);

        Assert.Equal(("down", "«پایین»"), (row.GetProperty("expression").GetString(), row.GetProperty("short").GetString()));
        Assert.Equal([[43, 4]], Spans(row.GetProperty("bold")));
        Assert.Equal("به سمتِ پایین.", lookup.GetProperty("answer").GetProperty("MEANING").GetString());
    }

    [Fact]
    public async Task When_every_answer_was_rejected_the_row_shows_the_last_one()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        // The sentence allows no other reading: the only answer is marked rejected, and stays.
        tray.Claude.PlayBack("NO OTHER READING: در این جمله فقط همین معنی ممکن است.");
        await tray.AnotherMeaningAsync(jobOffer).ToListAsync();

        var lookup = await tray.LookupInFullAsync(jobOffer);

        Assert.Equal("«رد کردن»، «قبول نکردن»", lookup.GetProperty("answer").GetProperty("EQUIVALENTS").GetString());
    }

    [Fact]
    public async Task A_Lookup_that_is_not_in_the_Notebook_is_not_found()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var unknown = await tray.Window.GetAsync($"/app/api/notebook/{Guid.CreateVersion7()}");
        using var notAnId = await tray.Window.GetAsync("/app/api/notebook/turned-down");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, notAnId.StatusCode);
    }
}

/// <summary>Tests that time the app, so they run alone: beside other tests the time says nothing.</summary>
[CollectionDefinition(nameof(Timed), DisableParallelization = true)]
public sealed class Timed;

/// <summary>The Notebook's list stays quick when it holds thousands of Lookups.</summary>
[Collection(nameof(Timed))]
public sealed class NotebookSpeedTests
{
    [Fact]
    public async Task Pages_of_a_Notebook_of_3000_Lookups_come_quickly_in_every_order_and_with_a_search()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await NotebookTests.WithThreeThousandLookupsAsync(tray);
        await tray.NotebookAsync("?from=2950");   // the first request of an app is slower: its code is still being prepared

        var clock = System.Diagnostics.Stopwatch.StartNew();
        await tray.NotebookAsync("?from=1500");
        await tray.NotebookAsync("?order=source&from=1500");
        await tray.NotebookAsync("?order=az&from=1500");
        var searched = await tray.NotebookAsync("?order=az&search=" + Uri.EscapeDataString("رد کردن") + "&from=1500");
        clock.Stop();

        Assert.Equal(3000, searched.GetProperty("total").GetInt32());
        // Four pages, each over all 3,000 Lookups: a reader waits for none of them.
        Assert.True(clock.ElapsedMilliseconds < 1000, $"{clock.ElapsedMilliseconds} ms");
    }
}
