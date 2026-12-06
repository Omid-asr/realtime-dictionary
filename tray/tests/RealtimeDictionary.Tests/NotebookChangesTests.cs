using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.NotebookTests;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// What the reader does with saved Lookups in the Notebook: marks an Expression Known
/// («بلدم»), Flags a poor answer («جواب خوب نبود») with a short note, renames a Reading
/// Source, moves Lookups to another, and deletes what isn't wanted. Nothing leaves the
/// file: what is deleted or taken off keeps its row with the deleted mark, and the cost of
/// a deleted Lookup stays in the month's total.
/// </summary>
public class NotebookChangesTests
{
    private static JsonElement Row(JsonElement page, string lookupId) =>
        page.GetProperty("lookups").EnumerateArray().Single(row => row.GetProperty("id").GetString() == lookupId);

    private static string SourceOf(JsonElement row) => row.GetProperty("source").GetProperty("id").GetString()!;

    private static async Task<JsonElement> RowAsync(TrayUnderTest tray, string lookupId, string query = "") =>
        Row(await tray.NotebookAsync(query), lookupId);

    private static IReadOnlyDictionary<string, object?> LookupInFile(TrayUnderTest tray, string lookupId) =>
        tray.Notebook.Rows("lookup").Single(row => (string?)row["id"] == lookupId);

    // Known

    [Fact]
    public async Task One_click_marks_the_Expression_Known_and_every_Lookup_of_it_leaves_the_main_list()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // turn (something) down
        var commute = await CommuteAsync(tray, 2);     // put up with
        var council = await CouncilAsync(tray, 3);     // turn (something) down, in another sentence

        await tray.MarkKnownAsync(council);

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        var known = await tray.NotebookAsync("?filter=known");
        Assert.Equal([council, jobOffer], IdsIn(known));
        Assert.All(known.GetProperty("lookups").EnumerateArray(), row => Assert.True(row.GetProperty("known").GetBoolean()));
        Assert.False((await RowAsync(tray, commute)).GetProperty("known").GetBoolean());
        // One mark, for the Expression, not one for each Lookup.
        var mark = Assert.Single(tray.Notebook.Rows("known"));
        Assert.Equal("turn (something) down", mark["dictionary_form"]);
    }

    [Fact]
    public async Task The_mark_belongs_to_the_dictionary_form_whatever_its_case_or_kind_of_quote()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var first = await LookUpAsync(tray, 1, AnswerFor("Don't", "Don’t Panic", "Don't"), TurnedDown("Don't", "Don't panic, said the guide."));
        var second = await LookUpAsync(tray, 2, AnswerFor("don't", "don't panic", "don't"), TurnedDown("don't", "Whatever happens, don't panic."));

        await tray.MarkKnownAsync(second);

        Assert.Empty(IdsIn(await tray.NotebookAsync()));
        Assert.Equal([second, first], IdsIn(await tray.NotebookAsync("?filter=known")));
    }

    [Fact]
    public async Task Taking_the_mark_off_brings_the_Lookups_back_and_the_mark_is_kept_with_the_deleted_mark()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var council = await CouncilAsync(tray, 2);
        await tray.MarkKnownAsync(jobOffer);
        tray.Clock.Now = tray.Clock.Now.AddMinutes(5);

        await tray.MarkKnownAsync(council, known: false);

        Assert.Equal([council, jobOffer], IdsIn(await tray.NotebookAsync()));
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=known")));
        var mark = Assert.Single(tray.Notebook.Rows("known"));
        Assert.Equal(1L, mark["deleted"]);
        Assert.NotEqual(mark["created_at"], mark["changed_at"]);
    }

    [Fact]
    public async Task Marking_an_Expression_Known_twice_keeps_one_mark()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var council = await CouncilAsync(tray, 2);

        await tray.MarkKnownAsync(jobOffer);
        await tray.MarkKnownAsync(council);

        Assert.Single(tray.Notebook.Rows("known"));
    }

    [Fact]
    public async Task An_Expression_marked_Known_again_gets_its_one_mark_back()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.MarkKnownAsync(jobOffer);
        await tray.MarkKnownAsync(jobOffer, known: false);
        await tray.MarkKnownAsync(jobOffer);
        var council = await CouncilAsync(tray, 2);   // looked up again: the mark goes
        await tray.MarkKnownAsync(council);

        var mark = Assert.Single(tray.Notebook.Rows("known"));
        Assert.Equal(0L, mark["deleted"]);
        Assert.Equal([council, jobOffer], IdsIn(await tray.NotebookAsync("?filter=known")));
    }

    [Fact]
    public async Task A_new_Lookup_of_a_Known_Expression_clears_the_mark()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.MarkKnownAsync(jobOffer);

        var council = await CouncilAsync(tray, 2);   // the same Expression, in another sentence

        Assert.Equal([council, jobOffer], IdsIn(await tray.NotebookAsync()));
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=known")));
        Assert.Equal(1L, Assert.Single(tray.Notebook.Rows("known"))["deleted"]);
    }

    [Fact]
    public async Task Looking_a_Known_Expression_up_again_in_its_own_sentence_clears_the_mark_too()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.MarkKnownAsync(jobOffer);

        // A repeat: the saved answer, free. Looking it up again means it isn't learned.
        var events = await tray.ExplainAsync(TurnedDown("turned")).ToListAsync();

        Assert.True(events[0].GetProperty("repeat").GetBoolean());
        Assert.Equal([jobOffer], IdsIn(await tray.NotebookAsync()));
    }

    [Fact]
    public async Task Another_meaning_that_brings_a_Known_Expression_clears_the_mark()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var council = await CouncilAsync(tray, 1);   // turn (something) down
        var house = await HouseAsync(tray, 2);       // jump the gun
        await tray.MarkKnownAsync(council);

        // "Not this meaning?" on another Lookup brings the Known Expression: it was just looked up.
        tray.Claude.PlayBack(AnswerFor("jumping", "turn (something) down", "jumping"));
        await tray.AnotherMeaningAsync(house).ToListAsync();

        Assert.Equal([house, council], IdsIn(await tray.NotebookAsync()));
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=known")));
    }

    [Fact]
    public async Task A_Lookup_of_another_Expression_leaves_the_mark_alone()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.MarkKnownAsync(jobOffer);

        var commute = await CommuteAsync(tray, 2);

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        Assert.Equal([jobOffer], IdsIn(await tray.NotebookAsync("?filter=known")));
    }

    // The Flag

    [Fact]
    public async Task A_Flagged_Lookup_shows_under_the_Flagged_filter_with_its_note()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);

        await tray.FlagAsync(commute, "  معادل‌ها خشک‌اند  ");

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync("?filter=flagged")));
        var row = await RowAsync(tray, commute);
        Assert.True(row.GetProperty("flagged").GetBoolean());
        Assert.Equal("معادل‌ها خشک‌اند", row.GetProperty("flagNote").GetString());
        Assert.False((await RowAsync(tray, jobOffer)).GetProperty("flagged").GetBoolean());
        // Flagged, it stays on the main list.
        Assert.Equal([commute, jobOffer], IdsIn(await tray.NotebookAsync()));
        var saved = LookupInFile(tray, commute);
        Assert.Equal((1L, "معادل‌ها خشک‌اند"), (saved["flagged"], saved["flag_note"]));
    }

    [Fact]
    public async Task The_Flag_can_be_set_without_a_note_and_taken_off_with_its_note()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);

        await tray.FlagAsync(jobOffer, note: "   ");
        var withoutNote = await RowAsync(tray, jobOffer);
        await tray.FlagAsync(jobOffer, note: "بی‌روح");
        await tray.FlagAsync(jobOffer, flagged: false);

        Assert.True(withoutNote.GetProperty("flagged").GetBoolean());
        Assert.Equal(JsonValueKind.Null, withoutNote.GetProperty("flagNote").ValueKind);
        var row = await RowAsync(tray, jobOffer);
        Assert.False(row.GetProperty("flagged").GetBoolean());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("flagNote").ValueKind);
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=flagged")));
        Assert.Null(LookupInFile(tray, jobOffer)["flag_note"]);
    }

    [Fact]
    public async Task A_Flag_counts_in_Overview_and_in_its_share_of_bad_answers()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await CommuteAsync(tray, 2);

        await tray.FlagAsync(jobOffer, "بی‌روح");
        var flagged = await tray.OverviewAsync();
        await tray.FlagAsync(jobOffer, flagged: false);
        var unflagged = await tray.OverviewAsync();

        Assert.Equal(1, flagged.GetProperty("flagged").GetInt32());
        Assert.Equal(2, flagged.GetProperty("badAnswersOneIn").GetInt32());   // 1 in 2 Lookups
        Assert.Equal(0, unflagged.GetProperty("flagged").GetInt32());
        Assert.Equal(JsonValueKind.Null, unflagged.GetProperty("badAnswersOneIn").ValueKind);
    }

    [Fact]
    public async Task A_note_longer_than_a_short_note_is_refused()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);

        using var reply = await tray.NotebookChangeAsync("flag", new { lookupId = jobOffer, flagged = true, note = new string('ب', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.False((await RowAsync(tray, jobOffer)).GetProperty("flagged").GetBoolean());
    }

    // Rename and move

    [Fact]
    public async Task A_Reading_Source_can_be_renamed_and_a_later_Lookup_on_its_page_keeps_the_new_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var source = SourceOf(await RowAsync(tray, jobOffer));

        using var renamed = await tray.NotebookChangeAsync("rename-source", new { sourceId = source, name = "  Daniel's job  " });
        var offered = await OfferedAsync(tray, 2);   // the same page

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        foreach (var id in new[] { jobOffer, offered })
        {
            var row = await RowAsync(tray, id);
            Assert.Equal(source, SourceOf(row));
            Assert.Equal("Daniel's job", row.GetProperty("source").GetProperty("name").GetString());
            Assert.Equal("example.com", row.GetProperty("source").GetProperty("website").GetString());
        }
    }

    [Fact]
    public async Task General_keeps_its_name()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        using var reply = await tray.NotebookChangeAsync("rename-source", new { sourceId = GeneralId, name = "My books" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
    }

    [Fact]
    public async Task Lookups_can_be_moved_to_another_Reading_Source()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // example.com, "A job offer"
        var commute = await CommuteAsync(tray, 2);     // news.example.org, "The commuter's diary"
        var house = await HouseAsync(tray, 3);         // example.com, "Is now the time to buy?"
        var diary = SourceOf(await RowAsync(tray, commute));

        await tray.MoveAsync([jobOffer, house], diary);

        var page = await tray.NotebookAsync("?order=source");
        Assert.Equal([house, commute, jobOffer], IdsIn(page));
        Assert.All(page.GetProperty("lookups").EnumerateArray(), row => Assert.Equal(diary, SourceOf(row)));
        // The Reading Sources now empty are offered no more; General always is, last.
        var sources = await tray.SourcesAsync();
        Assert.Equal([diary, GeneralId], sources.Select(source => source.GetProperty("id").GetString()));
        Assert.Equal(3, sources[0].GetProperty("lookups").GetInt32());
        Assert.Equal("The commuter's diary", sources[0].GetProperty("name").GetString());
        Assert.True(sources[1].GetProperty("general").GetBoolean());
        Assert.Equal(0, sources[1].GetProperty("lookups").GetInt32());
    }

    [Fact]
    public async Task Lookups_can_be_moved_to_a_new_Reading_Source_named_by_the_reader()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.MoveAsync([jobOffer], GeneralId);

        using var moved = await tray.NotebookChangeAsync("move", new { lookupIds = new[] { jobOffer }, newSourceName = "The Remains of the Day" });

        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var reply = await moved.Content.ReadFromJsonAsync<JsonElement>();
        var source = (await RowAsync(tray, jobOffer)).GetProperty("source");
        Assert.Equal(reply.GetProperty("sourceId").GetString(), source.GetProperty("id").GetString());
        Assert.Equal("The Remains of the Day", source.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, source.GetProperty("website").ValueKind);
        Assert.False(source.GetProperty("general").GetBoolean());
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=general")));
        // Made on this device like every Reading Source, and without an address: it is no web page.
        var made = tray.Notebook.Rows("reading_source").Single(row => (string?)row["name"] == "The Remains of the Day");
        Assert.Equal(7, Guid.Parse((string)made["id"]!).Version);
        Assert.Null(made["address"]);
    }

    [Fact]
    public async Task The_Reading_Sources_offered_count_only_the_Lookups_the_Notebook_lists()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // example.com, "A job offer"
        await OfferedAsync(tray, 2);                   // the same page
        var commute = await CommuteAsync(tray, 3);     // the only Lookup on its page
        // "Not this meaning?" brought names: the list leaves such Lookups out, and so do the counts.
        foreach (var named in new[] { jobOffer, commute })
        {
            tray.Claude.PlayBack("EXPRESSION: down — Down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: name\nMEANING: نامِ یک شهرستان.\nEQUIVALENTS: «داون»");
            await tray.AnotherMeaningAsync(named).ToListAsync();
        }

        var sources = await tray.SourcesAsync();

        Assert.Equal(["A job offer", "General"], sources.Select(source => source.GetProperty("name").GetString()));
        Assert.Equal(1, sources[0].GetProperty("lookups").GetInt32());
    }

    [Fact]
    public async Task Moving_to_a_Reading_Source_that_is_not_there_is_refused_and_the_Lookup_stays()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var before = SourceOf(await RowAsync(tray, jobOffer));

        using var reply = await tray.NotebookChangeAsync("move", new { lookupIds = new[] { jobOffer }, sourceId = Guid.CreateVersion7() });

        Assert.Equal(HttpStatusCode.NotFound, reply.StatusCode);
        Assert.Equal(before, SourceOf(await RowAsync(tray, jobOffer)));
    }

    // Delete

    [Fact]
    public async Task A_deleted_Lookup_disappears_from_every_list_and_opens_no_more()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        await tray.FlagAsync(jobOffer);
        tray.Claude.PlayBack(AnswerFor("turned", "turn", "turned"));
        await tray.AnotherMeaningAsync(jobOffer).ToListAsync();

        Assert.Equal(1, await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } }));

        foreach (var query in new[] { "", "?order=source", "?order=az", "?filter=flagged", "?filter=rejected", "?search=offered" })
            Assert.DoesNotContain(jobOffer, IdsIn(await tray.NotebookAsync(query)));
        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        using var inFull = await tray.Window.GetAsync($"/app/api/notebook/{jobOffer}");
        Assert.Equal(HttpStatusCode.NotFound, inFull.StatusCode);
        // Nor can the panel still open on it ask for its Example or another meaning.
        using var more = await tray.Extension.PostAsJsonAsync("/more", new { lookupId = jobOffer });
        using var another = await tray.Extension.PostAsJsonAsync("/another-meaning", new { lookupId = jobOffer });
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (more.StatusCode, another.StatusCode));
    }

    [Fact]
    public async Task A_deleted_Lookup_leaves_the_General_and_Known_filters_too()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        await tray.MoveAsync([jobOffer, commute], GeneralId);
        await tray.MarkKnownAsync(jobOffer);
        Assert.Equal([jobOffer], IdsIn(await tray.NotebookAsync("?filter=known")));

        await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } });

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync("?filter=general")));
        Assert.Empty(IdsIn(await tray.NotebookAsync("?filter=known")));
    }

    [Fact]
    public async Task Several_selected_Lookups_are_deleted_at_once()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        var house = await HouseAsync(tray, 3);
        var council = await CouncilAsync(tray, 4);

        Assert.Equal(2, await tray.DeleteAsync(new { lookupIds = new[] { jobOffer, house } }));

        Assert.Equal([council, commute], IdsIn(await tray.NotebookAsync()));
        Assert.Equal(2, (await tray.NotebookAsync()).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_whole_Reading_Source_is_deleted_with_its_Lookups()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // "A job offer"
        var commute = await CommuteAsync(tray, 2);
        var offered = await OfferedAsync(tray, 3);     // "A job offer" too
        var source = SourceOf(await RowAsync(tray, jobOffer));

        Assert.Equal(2, await tray.DeleteAsync(new { sourceId = source }));

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        Assert.DoesNotContain(source, (await tray.SourcesAsync()).Select(s => s.GetProperty("id").GetString()));
        Assert.Equal(1L, tray.Notebook.Rows("reading_source").Single(row => (string?)row["id"] == source)["deleted"]);
        Assert.Equal((1L, 1L), (LookupInFile(tray, jobOffer)["deleted"], LookupInFile(tray, offered)["deleted"]));
    }

    [Fact]
    public async Task Deleting_General_deletes_its_Lookups_and_General_stays()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        await tray.MoveAsync([jobOffer], GeneralId);

        Assert.Equal(1, await tray.DeleteAsync(new { sourceId = GeneralId }));

        Assert.Equal([commute], IdsIn(await tray.NotebookAsync()));
        Assert.Equal(0L, tray.Notebook.Rows("reading_source").Single(row => (string?)row["id"] == GeneralId)["deleted"]);
        Assert.Contains(GeneralId, (await tray.SourcesAsync()).Select(s => s.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task A_deleted_Lookup_is_never_used_as_a_repeat()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } });

        var again = await JobOfferAsync(tray, 2);

        Assert.Equal(2, tray.Claude.Requests.Count);   // a new call: the deleted answer was not served
        Assert.NotEqual(jobOffer, again);
        Assert.Equal([again], IdsIn(await tray.NotebookAsync()));
    }

    [Fact]
    public async Task A_deleted_Lookup_is_kept_in_the_file_with_the_deleted_mark_and_its_cost_stays_in_the_months_total()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        await CommuteAsync(tray, 2);
        var before = await tray.OverviewAsync();

        await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } });

        var after = await tray.OverviewAsync();
        Assert.Equal(before.GetProperty("costNanoUsd").GetInt64(), after.GetProperty("costNanoUsd").GetInt64());
        Assert.True(after.GetProperty("costNanoUsd").GetInt64() > 0);
        Assert.Equal(2, after.GetProperty("lookups").GetInt32());   // the month's Lookups, deleted ones too
        var saved = LookupInFile(tray, jobOffer);
        Assert.Equal(1L, saved["deleted"]);
        Assert.NotEqual(saved["created_at"], saved["changed_at"]);
        Assert.Single(tray.Notebook.Rows("answer"), answer => (string?)answer["lookup_id"] == jobOffer);
        Assert.Single(tray.Notebook.Rows("model_call"), call => (string?)call["lookup_id"] == jobOffer);
    }

    [Fact]
    public async Task The_cost_stays_whichever_way_Lookups_are_deleted()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);   // example.com
        var commute = await CommuteAsync(tray, 2);     // news.example.org
        var council = await CouncilAsync(tray, 3);     // news.example.org
        var house = await HouseAsync(tray, 4);         // example.com
        var cost = (await tray.OverviewAsync()).GetProperty("costNanoUsd").GetInt64();

        await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } });                     // one
        await tray.DeleteAsync(new { lookupIds = new[] { commute, council } });             // several
        await tray.DeleteAsync(new { sourceId = SourceOf(await RowAsync(tray, house)) });   // a whole Reading Source

        Assert.Equal(0, (await tray.NotebookAsync()).GetProperty("total").GetInt32());
        Assert.Equal(cost, (await tray.OverviewAsync()).GetProperty("costNanoUsd").GetInt64());
        Assert.Equal(4, tray.Notebook.Rows("model_call").Count);
    }

    [Fact]
    public async Task A_page_whose_Reading_Source_was_deleted_gets_it_back_with_only_its_new_Lookups()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var source = SourceOf(await RowAsync(tray, jobOffer));
        using (var renamed = await tray.NotebookChangeAsync("rename-source", new { sourceId = source, name = "Old name" }))
            Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        await tray.DeleteAsync(new { sourceId = source });

        var offered = await OfferedAsync(tray, 2);   // the same page

        Assert.Equal([offered], IdsIn(await tray.NotebookAsync()));
        var row = await RowAsync(tray, offered);
        Assert.Equal("A job offer", row.GetProperty("source").GetProperty("name").GetString());
        Assert.Equal(1, (await tray.SourcesAsync()).Single(s => s.GetProperty("id").GetString() == SourceOf(row)).GetProperty("lookups").GetInt32());
    }

    // What isn't there, and what makes no sense

    [Fact]
    public async Task A_change_to_what_is_not_in_the_Notebook_is_not_found()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var nothing = Guid.CreateVersion7();
        await tray.DeleteAsync(new { lookupIds = new[] { jobOffer } });

        var replies = new[]
        {
            await tray.NotebookChangeAsync("known", new { lookupId = nothing, known = true }),
            await tray.NotebookChangeAsync("known", new { lookupId = jobOffer, known = true }),   // deleted
            await tray.NotebookChangeAsync("flag", new { lookupId = nothing, flagged = true }),
            await tray.NotebookChangeAsync("delete", new { lookupIds = new[] { nothing } }),
            await tray.NotebookChangeAsync("delete", new { sourceId = nothing }),
            await tray.NotebookChangeAsync("rename-source", new { sourceId = nothing, name = "A name" }),
            await tray.NotebookChangeAsync("move", new { lookupIds = new[] { nothing }, newSourceName = "A book" }),
            await tray.NotebookChangeAsync("move", new { lookupIds = new[] { nothing, Guid.Parse(jobOffer) }, sourceId = GeneralId }),
        };

        Assert.All(replies, reply => Assert.Equal(HttpStatusCode.NotFound, reply.StatusCode));
        foreach (var reply in replies) reply.Dispose();
        Assert.Empty(tray.Notebook.Rows("known"));
        Assert.DoesNotContain(tray.Notebook.Rows("reading_source"), row => (string?)row["name"] == "A book");
    }

    public static TheoryData<string, string> Unclear => new()
    {
        { "known", """{ "lookupId": null, "known": true }""" },
        { "known", """{ "lookupId": "{id}" }""" },
        { "flag", """{ "flagged": true }""" },
        { "delete", """{ }""" },
        { "delete", """{ "lookupIds": [] }""" },
        { "delete", """{ "lookupIds": ["{id}"], "sourceId": "{source}" }""" },
        { "rename-source", """{ "sourceId": "{source}", "name": "   " }""" },
        { "rename-source", """{ "sourceId": "{source}" }""" },
        { "move", """{ "lookupIds": ["{id}"] }""" },
        { "move", """{ "lookupIds": [], "sourceId": "{source}" }""" },
        { "move", """{ "lookupIds": ["{id}"], "sourceId": "{source}", "newSourceName": "A book" }""" },
        { "move", """{ "lookupIds": ["{id}"], "newSourceName": "" }""" },
        { "known", "not json" },
        // Longer than a name.
        { "rename-source", $$"""{ "sourceId": "{source}", "name": "{{new string('x', 301)}}" }""" },
        { "move", $$"""{ "lookupIds": ["{id}"], "newSourceName": "{{new string('x', 301)}}" }""" },
    };

    [Theory]
    [MemberData(nameof(Unclear))]
    public async Task A_change_that_does_not_say_what_to_do_is_refused_and_changes_nothing(string change, string body)
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var source = SourceOf(await RowAsync(tray, jobOffer));

        using var content = new StringContent(body.Replace("{id}", jobOffer).Replace("{source}", source), System.Text.Encoding.UTF8, "application/json");
        using var reply = await tray.Window.PostAsync($"/app/api/notebook/{change}", content);

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        var row = await RowAsync(tray, jobOffer);
        Assert.Equal((source, "A job offer"), (SourceOf(row), row.GetProperty("source").GetProperty("name").GetString()));
        Assert.Empty(tray.Notebook.Rows("known"));
    }

    [Fact]
    public async Task More_Lookups_than_one_change_takes_are_refused()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);

        using var delete = await tray.NotebookChangeAsync("delete", new { lookupIds = Enumerable.Repeat(jobOffer, 10_001) });
        using var move = await tray.NotebookChangeAsync("move", new { lookupIds = Enumerable.Repeat(jobOffer, 10_001), sourceId = GeneralId });

        Assert.Equal((HttpStatusCode.BadRequest, HttpStatusCode.BadRequest), (delete.StatusCode, move.StatusCode));
        Assert.Equal([jobOffer], IdsIn(await tray.NotebookAsync()));
    }
}
