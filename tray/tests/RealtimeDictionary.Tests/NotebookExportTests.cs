using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using RealtimeDictionary.Storage;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.NotebookTests;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// What the reader takes out of the Notebook: a file Anki imports directly, with one card per
/// Lookup not sent before, and a full backup that opens in Excel. The reader chooses where
/// each is saved (here the test answers Windows' "Save as" window). Neither holds the API key.
/// </summary>
public class NotebookExportTests
{
    /// <summary>Anki's header lines, at the top of every Anki file.</summary>
    private const string AnkiHeader = "#separator:tab\n#html:true\n#notetype:Basic\n#guid column:1\n#deck column:2\n";

    private const string NameAnswer = "EXPRESSION: down — Down\nHIGHLIGHT: down\nPRONUNCIATION: /daʊn/\nKIND: name\nMEANING: نامِ یک شهرستان.\nEQUIVALENTS: «داون»";

    /// <summary>The notes of an Anki file, each as its columns: the note's id, its deck, the front, the back.</summary>
    private static List<string[]> NotesIn(string path)
    {
        var text = File.ReadAllText(path, new UTF8Encoding(false));
        Assert.StartsWith(AnkiHeader, text);   // nothing before the first header line, not even a byte-order mark
        return [.. text[AnkiHeader.Length..].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(note => note.Split('\t'))];
    }

    /// <summary>Where the last file the app asked about was saved.</summary>
    private static string LastSaved(TrayUnderTest tray) => tray.ChooseFile(tray.FilesAsked.Last())!;

    private static string Today(TrayUnderTest tray) =>
        TimeZoneInfo.ConvertTime(tray.Clock.Now, tray.Clock.LocalTimeZone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A PC in Tehran's time, three and a half hours ahead of UTC.</summary>
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.CreateCustomTimeZone("Tehran, for the tests", TimeSpan.FromHours(3.5), "Tehran", "Tehran");

    // The Anki file

    [Fact]
    public async Task The_Anki_file_has_a_note_per_Lookup_with_the_sentence_in_front_and_the_meaning_behind()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);

        var reply = await tray.AnkiFileAsync();

        Assert.Equal(2, reply.GetProperty("cards").GetInt32());
        var asked = Assert.Single(tray.FilesAsked);
        Assert.Equal($"dictionary-anki-{Today(tray)}.txt", asked.SuggestedName);
        Assert.EndsWith("|*.txt", asked.Filter);
        var notes = NotesIn(LastSaved(tray));
        // The oldest first; each note's id in Anki is its Lookup's id, the same in every file.
        Assert.Equal([jobOffer, commute], notes.Select(note => note[0]));
        Assert.All(notes, note => Assert.Equal(4, note.Length));
        Assert.All(notes, note => Assert.Equal("دیکشنری", note[1]));
        Assert.Equal("<div dir=\"ltr\">They offered him the job, but he <b>turned</b> it <b>down</b>.</div>", notes[0][2]);
        Assert.Equal(
            "<div dir=\"ltr\">/ˌtɜːn ˈdaʊn/</div>" +
            "<div dir=\"ltr\"><b>turn (something) down</b></div>" +
            "<div dir=\"rtl\">پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).</div>" +
            "<div dir=\"rtl\">«رد کردن»، «قبول نکردن»</div>" +
            "<div dir=\"auto\" style=\"font-size: small; color: gray\">A job offer · example.com</div>",
            notes[0][3]);
        Assert.Contains("<b>puts up with</b>", notes[1][2]);
        Assert.Contains("The commuter's diary · news.example.org", notes[1][3]);
    }

    [Fact]
    public async Task Each_file_holds_only_the_Lookups_not_sent_before_and_marks_them_sent()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        tray.Clock.Now = tray.Clock.Now.AddMinutes(30);
        var first = await tray.AnkiFileAsync();
        var firstNotes = NotesIn(LastSaved(tray));
        var sent = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.NotEqual(sent["created_at"], sent["changed_at"]);
        var commute = await CommuteAsync(tray, 2);

        var second = await tray.AnkiFileAsync();
        var secondNotes = NotesIn(LastSaved(tray));
        var third = await tray.AnkiFileAsync();

        Assert.Equal([jobOffer], firstNotes.Select(note => note[0]));
        Assert.Equal(1, second.GetProperty("cards").GetInt32());
        Assert.Equal([commute], secondNotes.Select(note => note[0]));
        // Nothing new: no file, and the reader isn't asked where to save one.
        Assert.Equal(0, third.GetProperty("cards").GetInt32());
        Assert.False(third.GetProperty("cancelled").GetBoolean());
        Assert.Equal(2, tray.FilesAsked.Count);
        Assert.All(tray.Notebook.Rows("lookup"), lookup => Assert.Equal(1L, lookup["sent_to_anki"]));
        Assert.Equal(1, first.GetProperty("cards").GetInt32());
    }

    [Fact]
    public async Task Names_deleted_Lookups_rejected_answers_and_Known_Expressions_are_left_out()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        var commute = await CommuteAsync(tray, 2);
        var house = await HouseAsync(tray, 3);
        var council = await CouncilAsync(tray, 4);
        var offered = await OfferedAsync(tray, 5);
        // "Not this meaning?" brought a name.
        tray.Claude.PlayBack(NameAnswer);
        await tray.AnotherMeaningAsync(jobOffer).ToListAsync();
        // Deleted.
        await tray.DeleteAsync(new { lookupIds = new[] { commute } });
        // Its only answer rejected, and no other reading came.
        tray.Claude.PlayBack("NO OTHER READING: در این جمله فقط همین معنی ممکن است.");
        await tray.AnotherMeaningAsync(house).ToListAsync();
        // Known.
        await tray.MarkKnownAsync(council);
        // Its first answer rejected, and another took its place: the card has the new one.
        tray.Claude.PlayBack(AnswerFor("offered", "offer (something)", "offered"));
        await tray.AnotherMeaningAsync(offered).ToListAsync();

        await tray.AnkiFileAsync();

        var note = Assert.Single(NotesIn(LastSaved(tray)));
        Assert.Equal(offered, note[0]);
        Assert.Contains("<b>offer (something)</b>", note[3]);
        // Those left out are not sent: the Known one goes once its mark is off.
        await tray.MarkKnownAsync(council, known: false);
        await tray.AnkiFileAsync();
        Assert.Equal([council], NotesIn(LastSaved(tray)).Select(n => n[0]));
    }

    [Fact]
    public async Task A_Lookup_given_another_meaning_after_it_was_sent_goes_in_the_next_file_with_the_new_answer()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var offered = await OfferedAsync(tray, 1);
        await tray.AnkiFileAsync();
        tray.Claude.PlayBack(AnswerFor("offered", "offer (something)", "offered"));
        await tray.AnotherMeaningAsync(offered).ToListAsync();

        var reply = await tray.AnkiFileAsync();

        Assert.Equal(1, reply.GetProperty("cards").GetInt32());
        // The same note in Anki, which takes the new answer in place of the rejected one.
        var note = Assert.Single(NotesIn(LastSaved(tray)));
        Assert.Equal(offered, note[0]);
        Assert.Contains("<b>offer (something)</b>", note[3]);
        // Saved over the first file of the day, with nothing left beside it.
        Assert.Single(Directory.GetFiles(tray.SavedFolder));
    }

    [Fact]
    public async Task Nothing_is_marked_sent_when_the_reader_cancels_or_the_file_cannot_be_written()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await JobOfferAsync(tray, 1);
        // A file of the same name that can't be replaced.
        Directory.CreateDirectory(tray.SavedFolder);
        var before = Path.Combine(tray.SavedFolder, $"dictionary-anki-{Today(tray)}.txt");
        File.WriteAllText(before, "last week's cards");
        File.SetAttributes(before, FileAttributes.ReadOnly);

        tray.ChooseFile = _ => null;
        var cancelled = await tray.AnkiFileAsync();
        tray.ChooseFile = file => Path.Combine(tray.DataFolder, "no such folder", file.SuggestedName);
        using var failed = await tray.Window.PostAsJsonAsync("/app/api/notebook/anki", new { });
        tray.ChooseFile = file => Path.Combine(tray.SavedFolder, file.SuggestedName);
        using var refused = await tray.Window.PostAsJsonAsync("/app/api/notebook/anki", new { });

        Assert.True(cancelled.GetProperty("cancelled").GetBoolean());
        Assert.Equal(0, cancelled.GetProperty("cards").GetInt32());
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Equal(HttpStatusCode.InternalServerError, refused.StatusCode);
        // The file there is as it was, whole, and nothing was left beside it.
        Assert.Equal("last week's cards", File.ReadAllText(before));
        Assert.Single(Directory.GetFiles(tray.SavedFolder));
        Assert.Equal(0L, Assert.Single(tray.Notebook.Rows("lookup"))["sent_to_anki"]);
        File.SetAttributes(before, FileAttributes.Normal);
        Assert.Equal(1, (await tray.AnkiFileAsync()).GetProperty("cards").GetInt32());
        Assert.Equal([jobOffer], NotesIn(LastSaved(tray)).Select(note => note[0]));
    }

    [Fact]
    public async Task Text_that_HTML_would_read_stays_text_and_no_field_breaks_its_note()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await LookUpAsync(tray, 1, AnswerFor("go", "go", "go"),
            TurnedDown("go", "He said \"go\" & left <now>.", "Tom & Jerry <3", "https://example.com/tom"));
        // A name the reader gave can hold a tab, which would end the field.
        var source = (await tray.NotebookAsync()).GetProperty("lookups")[0].GetProperty("source").GetProperty("id").GetString();
        using var renamed = await tray.NotebookChangeAsync("rename-source", new { sourceId = source, name = "Tom & Jerry\t<3" });
        renamed.EnsureSuccessStatusCode();

        await tray.AnkiFileAsync();

        var note = Assert.Single(NotesIn(LastSaved(tray)));
        Assert.Equal(4, note.Length);
        Assert.Equal("<div dir=\"ltr\">He said &quot;<b>go</b>&quot; &amp; left &lt;now&gt;.</div>", note[2]);
        Assert.EndsWith(">Tom &amp; Jerry &lt;3 · example.com</div>", note[3]);
    }

    // The full backup

    [Fact]
    public async Task The_full_backup_is_one_workbook_with_a_sheet_each_for_Lookups_answers_Reading_Sources_and_Known_Expressions()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        tray.Clock.Zone = Tehran;
        var jobOffer = await JobOfferAsync(tray, 1);   // "A job offer", example.com
        var commute = await CommuteAsync(tray, 2);     // "The commuter's diary", news.example.org
        var house = await HouseAsync(tray, 3);         // "Is now the time to buy?", example.com
        var offered = await OfferedAsync(tray, 4);     // "A job offer" too
        await tray.FlagAsync(jobOffer, "معادل‌ها خشک‌اند");
        await tray.MarkKnownAsync(commute);
        tray.Claude.PlayBack("EXAMPLE: The bank [[turned]] her [[down]].\nTRANSLATION: «بانک درخواستش را رد کرد.»");
        await tray.MoreAsync(jobOffer).ToListAsync();
        tray.Claude.PlayBack(AnswerFor("jumping", "jump", "jumping"));
        await tray.AnotherMeaningAsync(house).ToListAsync();
        await tray.DeleteAsync(new { lookupIds = new[] { offered } });

        var reply = await tray.BackupAsync();

        Assert.True(reply.GetProperty("saved").GetBoolean());
        var asked = Assert.Single(tray.FilesAsked);
        Assert.Equal($"dictionary-backup-{Today(tray)}.xlsx", asked.SuggestedName);
        var workbook = new WorkbookFile(LastSaved(tray));
        Assert.Empty(workbook.Faults);
        Assert.Equal(["کلمه‌ها", "جواب‌ها", "منبع‌ها", "بلدم"], workbook.SheetNames);
        Assert.All(workbook.SheetNames, sheet => Assert.True(workbook.RightToLeft(sheet)));

        // The Lookups, the oldest first; the deleted one isn't there.
        var lookups = workbook.Rows("کلمه‌ها");
        Assert.Equal([jobOffer, commute, house], lookups.Select(row => row["شناسه"]));
        var job = lookups[0];
        Assert.Equal("turn (something) down", job["عبارت"]);
        Assert.Equal(TurnedDownSentence, job["جمله"]);
        Assert.Equal("پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).", job["معنی"]);
        Assert.Equal("«رد کردن»، «قبول نکردن»", job["معادل‌ها"]);
        Assert.Equal(("A job offer", "example.com"), (job["منبع"], job["وب‌سایت"]));
        Assert.Equal(("بله", "معادل‌ها خشک‌اند", "نه"), (job["جواب خوب نبود"], job["یادداشت"], job["بلدم"]));
        Assert.Equal("1", job["دفعه‌های دیده‌شدن"]);
        // Saved at 10:01 UTC: 13:31 on this PC.
        Assert.Equal(new DateTime(2026, 12, 6, 13, 31, 0),
            DateTime.FromOADate(double.Parse(job["زمان"], CultureInfo.InvariantCulture)), TimeSpan.FromSeconds(1));
        Assert.Equal(("Ctrl+کلیک", "Chrome"), (job["شروع با"], job["برنامه‌ی خواندن"]));
        // What its two model calls cost, the Explanation and the More.
        var paid = tray.Notebook.Rows("model_call").Where(call => (string?)call["lookup_id"] == jobOffer).ToList();
        Assert.Equal(2, paid.Count);
        Assert.Equal(paid.Sum(call => (long)call["cost_nano_usd"]!) / 1_000_000_000m,
            decimal.Parse(job["هزینه (دلار)"], NumberStyles.Float, CultureInfo.InvariantCulture));
        Assert.Equal("بله", lookups[1]["بلدم"]);
        Assert.Equal("jump", lookups[2]["عبارت"]);

        // Every answer, the rejected one too, and the More opened under one.
        var answers = workbook.Rows("جواب‌ها");
        Assert.Equal([jobOffer, commute, house, house], answers.Select(row => row["شناسه‌ی کلمه"]));
        Assert.Equal(("1", "بله", "نه"), (answers[2]["شماره"], answers[2]["ردشده"], answers[2]["نشان داده می‌شود"]));
        Assert.Equal(("2", "نه", "بله"), (answers[3]["شماره"], answers[3]["ردشده"], answers[3]["نشان داده می‌شود"]));
        Assert.Equal("فعل عبارتی", answers[0]["نوع"]);
        Assert.Contains("EXAMPLE: The bank [[turned]] her [[down]].", answers[0]["مثال و توضیح بیشتر"]);
        Assert.Contains("MEANING: پیشنهاد", answers[0]["همه‌ی خط‌ها"]);

        // General always, first; then the Reading Sources as they were made.
        var sources = workbook.Rows("منبع‌ها");
        Assert.Equal(["عمومی", "A job offer", "The commuter's diary", "Is now the time to buy?"], sources.Select(row => row["نام"]));
        Assert.Equal(["0", "1", "1", "1"], sources.Select(row => row["کلمه‌ها"]));
        Assert.Equal("https://example.com/stories/job-offer", sources[1]["نشانی"]);

        Assert.Equal("put up with", Assert.Single(workbook.Rows("بلدم"))["عبارت"]);
        // A backup sends nothing to Anki.
        Assert.All(tray.Notebook.Rows("lookup"), lookup => Assert.Equal(0L, lookup["sent_to_anki"]));
    }

    [Fact]
    public async Task The_backup_names_General_in_Persian_and_shows_a_page_title_as_it_was()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        // A title with what Excel's file can't carry (a bell), and what Excel would read as a character's code.
        await LookUpAsync(tray, 1, AnswerFor("go", "go", "go"),
            TurnedDown("go", "Let go.", "Bell\u0007 _x0041_ 😀", "https://example.com/odd"));
        var jobOffer = await JobOfferAsync(tray, 2);
        await tray.MoveAsync([jobOffer], Notebook.GeneralId.ToString("D"));

        await tray.BackupAsync();

        var workbook = new WorkbookFile(LastSaved(tray));
        Assert.Empty(workbook.Faults);
        var lookups = workbook.Rows("کلمه‌ها");
        Assert.Equal("Bell _x0041_ 😀", lookups[0]["منبع"]);
        Assert.Equal("عمومی", lookups[1]["منبع"]);
    }

    [Fact]
    public async Task A_backup_the_reader_cancels_saves_nothing()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await JobOfferAsync(tray, 1);
        tray.ChooseFile = _ => null;

        var reply = await tray.BackupAsync();

        Assert.True(reply.GetProperty("cancelled").GetBoolean());
        Assert.False(reply.GetProperty("saved").GetBoolean());
        Assert.Empty(Directory.GetFiles(tray.SavedFolder));
    }

    [Fact]
    public async Task The_API_key_is_in_neither_file()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        await JobOfferAsync(tray, 1);
        await CommuteAsync(tray, 2);

        await tray.AnkiFileAsync();
        var anki = File.ReadAllText(LastSaved(tray));
        await tray.BackupAsync();
        using var workbook = ZipFile.OpenRead(LastSaved(tray));

        Assert.DoesNotContain(TrayUnderTest.TestApiKey, anki);
        Assert.NotEmpty(workbook.Entries);
        foreach (var part in workbook.Entries)
        {
            using var reader = new StreamReader(part.Open());
            Assert.DoesNotContain(TrayUnderTest.TestApiKey, await reader.ReadToEndAsync());
        }
    }
}
