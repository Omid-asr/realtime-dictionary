using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Storage;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.FoxitOnPage6;

namespace RealtimeDictionary.Tests;

/// <summary>
/// Lookups in the Windows reading apps saved under the title of the book or document they
/// were read in: the title comes from the reading app's window title, without the app's own
/// part, or, in the Kindle app, through UI Automation. The same title read in two reading
/// apps is one Reading Source. A Lookup whose reading app gives no title goes to General.
/// </summary>
public class BookTitlesTests
{
    private const string SherlockHolmes = "The Adventures of Sherlock Holmes | Project Gutenberg";

    /// <summary>The tray app with a fake desktop that shows Foxit on page 6 under this window title, the pointer over it.</summary>
    private static async Task<(TrayUnderTest Tray, FakeDesktop Desktop, FakeWindow Foxit)> FoxitTitledAsync(string? title)
    {
        var tray = await TrayUnderTest.StartAsync(desktop: true);
        var foxit = tray.Desktop!.AddWindow("FoxitPDFReader.exe", Place, FakeDesktop.Picture("foxit-page-6.png"), title: title);
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        return (tray, tray.Desktop, foxit);
    }

    /// <summary>Ctrl+clicks "astrakhan" and waits until its Lookup is saved; gives back its id.</summary>
    private static async Task<string> LookUpAstrakhanAsync(TrayUnderTest tray, FakeDesktop desktop, int id = 1)
    {
        tray.Claude.PlayBack(AstrakhanAnswer);
        CtrlClickAstrakhan(desktop);
        var reply = await desktop.ReplyAsync(id);
        return reply[^1].GetProperty("lookupId").GetString()!;
    }

    private static IReadOnlyDictionary<string, object?> SourceOf(TrayUnderTest tray, string lookupId)
    {
        var lookup = tray.Notebook.Rows("lookup").Single(row => (string?)row["id"] == lookupId);
        return tray.Notebook.Rows("reading_source").Single(row => (string?)row["id"] == (string?)lookup["reading_source_id"]);
    }

    [ReadsTextFact]
    public async Task A_Lookup_in_Foxit_is_saved_under_the_title_of_its_document()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;

        var lookupId = await LookUpAstrakhanAsync(tray, desktop);

        var source = SourceOf(tray, lookupId);
        Assert.Equal(SherlockHolmes, source["name"]);
        // A book has no website and no address: its title is what it is known by.
        Assert.Null(source["website"]);
        Assert.Null(source["address"]);
        Assert.Equal("the adventures of sherlock holmes | project gutenberg", source["title_key"]);
        Assert.Equal("Foxit", tray.Notebook.Rows("lookup").Single()["reading_app"]);
    }

    // Each app's title, from window titles as the real apps wrote them (the capture test's) and in their other shapes.

    [Theory]
    [InlineData("Acrobat.exe", "The Adventures of Sherlock Holmes | Project Gutenberg - Adobe Acrobat Reader (64-bit)", SherlockHolmes)]
    [InlineData("Acrobat.exe", "Annual report 2025 - draft.pdf - Adobe Acrobat Pro", "Annual report 2025 - draft.pdf")]
    [InlineData("AcroRd32.exe", "sherlock.pdf - Adobe Acrobat Reader DC", "sherlock.pdf")]
    [InlineData("Acrobat.exe", "Adobe Acrobat Reader (64-bit)", null)]
    [InlineData("FoxitPDFReader.exe", "The Adventures of Sherlock Holmes | Project Gutenberg - Foxit PDF Reader", SherlockHolmes)]
    [InlineData("FoxitPDFReader.exe", "Foxit PDF Reader", null)]
    [InlineData("Thorium.exe", "Thorium - The Adventures of Sherlock Holmes", "The Adventures of Sherlock Holmes")]
    [InlineData("Thorium.exe", "Thorium", null)]
    [InlineData("WINWORD.EXE", "Chapter 3 - Word", "Chapter 3")]
    [InlineData("WINWORD.EXE", "Old thesis [Compatibility Mode] - Word", "Old thesis")]
    [InlineData("WINWORD.EXE", "Letter from the bank - Read-Only - Word", "Letter from the bank")]
    // As the real Word wrote them (hand check, 2026-12-08): its mark between two spaces, and a name that holds " - " itself.
    [InlineData("WINWORD.EXE", "A Scandal in Bohemia  -  Compatibility Mode - Word", "A Scandal in Bohemia")]
    [InlineData("WINWORD.EXE", "Field notes - Chapter 2 draft - Word", "Field notes - Chapter 2 draft")]
    [InlineData("WINWORD.EXE", "Word", null)]
    // The Kindle app's window title is only "Kindle": its book's title comes through UI Automation.
    [InlineData("Kindle.exe", "Kindle", null)]
    public void A_tried_reading_app_gives_the_title_in_its_window_title_without_its_own_name(
        string programFile, string windowTitle, string? title)
    {
        var app = new ReadingApp(Path.GetFileNameWithoutExtension(programFile), programFile);

        Assert.Equal(title, BookTitles.FromWindowTitle(app, windowTitle));
    }

    [Theory]
    [InlineData("SumatraPDF", "SumatraPDF.exe", "sherlock.pdf - SumatraPDF", "sherlock.pdf")]
    // By the name the reader sees, when it isn't the program file's.
    [InlineData("PDF-XChange Editor", "PDFXEdit.exe", "Holmes - The Final Problem.pdf - PDF-XChange Editor", "Holmes - The Final Problem.pdf")]
    [InlineData("Notepad", "notepad.exe", "reading notes.txt - notepad", "reading notes.txt")]
    // Not plainly "<title> - <app>": no title, and the Lookup goes to General.
    [InlineData("Okular", "okular.exe", "sherlock.pdf — Okular", null)]
    [InlineData("SumatraPDF", "SumatraPDF.exe", "SumatraPDF", null)]
    [InlineData("Notepad", "notepad.exe", "reading notes.txt - Notepad++", null)]
    [InlineData("Notepad", "notepad.exe", " - Notepad", null)]
    public void Another_reading_apps_window_title_is_a_title_only_when_it_plainly_is_title_dash_app(
        string name, string programFile, string windowTitle, string? title)
    {
        Assert.Equal(title, BookTitles.FromWindowTitle(new ReadingApp(name, programFile), windowTitle));
    }

    /// <summary>"Heavy" in the astrakhan sentence on page 6 in Foxit, in the picture's pixels.</summary>
    private const int HeavyX = 216, HeavyY = 727;

    private const string HeavyAnswer = """
        EXPRESSION: Heavy — heavy
        HIGHLIGHT: Heavy
        PRONUNCIATION: /ˈhevi/
        KIND: word
        MEANING: پهن و ضخیم.
        EQUIVALENTS: «پهن»، «ضخیم»
        """;

    /// <summary>"astrakhan" on page 6 in Acrobat, in the picture's pixels (<see cref="ReadingAppLookupTests"/>).</summary>
    private const int AcrobatAstrakhanX = 962, AcrobatAstrakhanY = 646;

    /// <summary>Ctrl+clicks "Heavy" in the Foxit window and waits until its Lookup is saved; gives back its id.</summary>
    private static async Task<string> LookUpHeavyAsync(TrayUnderTest tray, FakeDesktop desktop, int id)
    {
        tray.Claude.PlayBack(HeavyAnswer);
        desktop.CtrlClick(Place.Left + HeavyX, Place.Top + HeavyY);
        var reply = await desktop.ReplyAsync(id);
        return reply[^1].GetProperty("lookupId").GetString()!;
    }

    [ReadsTextFact]
    public async Task The_same_title_in_two_reading_apps_is_one_Reading_Source_and_each_Lookup_keeps_its_app()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        var acrobatPlace = new ScreenRect(2600, 0, 2600 + 1938, 1038);
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 5120, 1400), 1)];
        desktop.AddWindow("Acrobat.exe", acrobatPlace, FakeDesktop.Picture("acrobat-page-6.png"),
            title: "Sherlock Holmes’s Adventures - Adobe Acrobat Reader (64-bit)");
        desktop.AddWindow("FoxitPDFReader.exe", Place, FakeDesktop.Picture("foxit-page-6.png"),
            title: "  sherlock  holmes's ADVENTURES - Foxit PDF Reader");
        await PointerOverAsync(tray, acrobatPlace.Left + 400, acrobatPlace.Top + 400);
        tray.Claude.PlayBack(AstrakhanAnswer);
        desktop.CtrlClick(acrobatPlace.Left + AcrobatAstrakhanX, acrobatPlace.Top + AcrobatAstrakhanY);
        var inAcrobat = (await desktop.ReplyAsync(id: 1))[^1].GetProperty("lookupId").GetString()!;

        // The pointer comes over Foxit after the Lookup in Acrobat: the reading side looks at the process under a moving pointer only so often.
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);
        var inFoxit = await LookUpHeavyAsync(tray, desktop, id: 2);

        // Compared trimmed, with runs of spaces made one, case ignored and one kind of quote.
        var source = SourceOf(tray, inAcrobat);
        Assert.Equal(source["id"], SourceOf(tray, inFoxit)["id"]);
        Assert.Equal("Sherlock Holmes’s Adventures", source["name"]);
        Assert.Equal(2, tray.Notebook.Rows("reading_source").Count);   // the book, and General
        Assert.Equal(["Acrobat", "Foxit"], tray.Notebook.Rows("lookup").Select(lookup => lookup["reading_app"]));
    }

    [ReadsTextFact]
    public async Task Foxits_title_is_the_tab_on_show_at_each_click()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var first = await LookUpAstrakhanAsync(tray, desktop);

        desktop.Retitled(foxit, "The Hound of the Baskervilles - Foxit PDF Reader");
        var second = await LookUpHeavyAsync(tray, desktop, id: 2);

        Assert.Equal(SherlockHolmes, SourceOf(tray, first)["name"]);
        Assert.Equal("The Hound of the Baskervilles", SourceOf(tray, second)["name"]);
    }

    // The reader's changes to a book's Reading Source.

    [ReadsTextFact]
    public async Task A_Reading_Source_named_by_hand_is_joined_by_a_later_Lookup_in_a_book_of_that_title()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync("Foxit PDF Reader");
        await using var _ = tray;
        var inGeneral = await LookUpAstrakhanAsync(tray, desktop);
        using var moved = await tray.NotebookChangeAsync("move", new { lookupIds = new[] { inGeneral }, newSourceName = " Sherlock  Holmes " });
        var named = (await moved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sourceId").GetString();

        desktop.Retitled(foxit, "sherlock holmes - Foxit PDF Reader");
        var later = await LookUpHeavyAsync(tray, desktop, id: 2);

        var source = SourceOf(tray, later);
        Assert.Equal(named, source["id"]);
        Assert.Equal("Sherlock  Holmes", source["name"]);   // the reader's name, as they wrote it
        Assert.Equal("sherlock holmes", source["title_key"]);
    }

    [ReadsTextFact]
    public async Task Lookups_moved_to_a_new_Reading_Source_named_as_a_book_there_is_go_to_that_book()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var inBook = await LookUpAstrakhanAsync(tray, desktop);
        var book = SourceOf(tray, inBook)["id"];
        var onPage = await NotebookTests.JobOfferAsync(tray, 30);

        using var moved = await tray.NotebookChangeAsync("move",
            new { lookupIds = new[] { onPage }, newSourceName = "the adventures of sherlock holmes | PROJECT GUTENBERG" });

        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var reply = await moved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(book, reply.GetProperty("sourceId").GetString());
        Assert.Equal(1, reply.GetProperty("moved").GetInt32());
        Assert.Equal(book, SourceOf(tray, onPage)["id"]);
        Assert.Equal(SherlockHolmes, SourceOf(tray, onPage)["name"]);
        // The page's own Reading Source, General and the book: no second book of that title.
        Assert.Equal(3, tray.Notebook.Rows("reading_source").Count);
    }

    [ReadsTextFact]
    public async Task A_renamed_book_keeps_its_Reading_Source_for_later_Lookups()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var first = await LookUpAstrakhanAsync(tray, desktop);
        var book = (string)SourceOf(tray, first)["id"]!;

        using var renamed = await tray.NotebookChangeAsync("rename-source", new { sourceId = book, name = "Holmes, for the book club" });
        var later = await LookUpHeavyAsync(tray, desktop, id: 2);

        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        var source = SourceOf(tray, later);
        Assert.Equal(book, source["id"]);
        Assert.Equal("Holmes, for the book club", source["name"]);
        Assert.Equal("the adventures of sherlock holmes | project gutenberg", source["title_key"]);
    }

    [ReadsTextFact]
    public async Task A_book_whose_Reading_Source_was_deleted_gets_it_back_with_only_new_Lookups()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var first = await LookUpAstrakhanAsync(tray, desktop);
        var book = (string)SourceOf(tray, first)["id"]!;
        await tray.NotebookChangeAsync("rename-source", new { sourceId = book, name = "Holmes" });
        Assert.Equal(1, await tray.DeleteAsync(new { sourceId = book }));

        // A deleted Lookup is never a repeat: the same word is a new Lookup.
        var again = await LookUpAstrakhanAsync(tray, desktop, id: 2);

        var source = SourceOf(tray, again);
        Assert.Equal(book, source["id"]);
        Assert.Equal(0L, source["deleted"]);
        Assert.Equal(SherlockHolmes, source["name"]);   // under its title again, as a web page under its page's
        var listed = (await tray.NotebookAsync()).GetProperty("lookups").EnumerateArray().ToList();
        Assert.Equal([again], listed.Select(row => row.GetProperty("id").GetString()));
        Assert.Equal(1L, tray.Notebook.Rows("lookup").Single(row => (string?)row["id"] == first)["deleted"]);
    }

    [ReadsTextFact]
    public async Task A_repeat_is_free_across_a_web_page_and_the_reading_apps()
    {
        var (tray, desktop, _) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var __ = tray;
        var kindlePlace = new ScreenRect(2600, 0, 2600 + 1938, 1038);
        desktop.Monitors = [new DesktopMonitor(new ScreenRect(0, 0, 5120, 1400), 1)];
        desktop.AddWindow("Kindle.exe", kindlePlace, FakeDesktop.Picture("foxit-page-6.png"), title: "Kindle", documentName: "Sherlock Holmes");
        var onPage = await NotebookTests.LookUpAsync(tray, 1, AstrakhanAnswer, Sentences.TurnedDown(
            "astrakhan", AstrakhanSentence, "A Scandal in Bohemia", "https://www.gutenberg.org/files/1661/1661-h/1661-h.htm"));

        CtrlClickAstrakhan(desktop);
        var inFoxit = await desktop.ReplyAsync(id: 1);
        await PointerOverAsync(tray, kindlePlace.Left + 400, kindlePlace.Top + 400);
        desktop.CtrlClick(kindlePlace.Left + AstrakhanX, kindlePlace.Top + AstrakhanY);
        var inKindle = await desktop.ReplyAsync(id: 2);

        Assert.Single(tray.Claude.Requests);
        Assert.All([inFoxit, inKindle], reply =>
        {
            Assert.True(reply[0].GetProperty("repeat").GetBoolean());
            Assert.Equal(onPage, reply[^1].GetProperty("lookupId").GetString());
        });
        // One Lookup, seen three times, where it was first read.
        var lookup = Assert.Single(tray.Notebook.Rows("lookup"));
        Assert.Equal("Chrome", lookup["reading_app"]);
        Assert.Equal(2, tray.Notebook.Rows("repeat").Count);
    }

    // What the Notebook shows and what the reader takes out.

    [ReadsTextFact]
    public async Task The_Notebooks_rows_carry_the_reading_app_and_a_book_by_its_title_alone()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var inBook = await LookUpAstrakhanAsync(tray, desktop);
        desktop.Retitled(foxit, "Foxit PDF Reader");
        var inGeneral = await LookUpHeavyAsync(tray, desktop, id: 2);
        var onPage = await NotebookTests.JobOfferAsync(tray, 30);

        var rows = (await tray.NotebookAsync()).GetProperty("lookups").EnumerateArray()
            .ToDictionary(row => row.GetProperty("id").GetString()!);

        Assert.Equal("Foxit", rows[inGeneral].GetProperty("readingApp").GetString());
        Assert.True(rows[inGeneral].GetProperty("source").GetProperty("general").GetBoolean());
        Assert.Equal("Chrome", rows[onPage].GetProperty("readingApp").GetString());
        var book = rows[inBook].GetProperty("source");
        Assert.Equal(SherlockHolmes, book.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, book.GetProperty("website").ValueKind);
        Assert.False(book.GetProperty("general").GetBoolean());
        Assert.Equal("Foxit", (await tray.LookupInFullAsync(inBook)).GetProperty("readingApp").GetString());
    }

    [ReadsTextFact]
    public async Task The_Anki_file_and_the_backup_carry_a_book_by_its_title_and_each_Lookups_reading_app()
    {
        var (tray, desktop, foxit) = await FoxitTitledAsync($"{SherlockHolmes} - Foxit PDF Reader");
        await using var _ = tray;
        var inBook = await LookUpAstrakhanAsync(tray, desktop);
        desktop.Retitled(foxit, "Foxit PDF Reader");
        var inGeneral = await LookUpHeavyAsync(tray, desktop, id: 2);

        await tray.AnkiFileAsync();
        var anki = File.ReadAllText(tray.ChooseFile(tray.FilesAsked.Last())!);
        await tray.BackupAsync();
        var backup = new WorkbookFile(tray.ChooseFile(tray.FilesAsked.Last())!);

        var card = anki.Split('\n').Single(note => note.StartsWith(inBook, StringComparison.Ordinal));
        Assert.EndsWith($"<div dir=\"auto\" style=\"font-size: small; color: gray\">{SherlockHolmes}</div>", card);
        var lookups = backup.Rows("کلمه‌ها").ToDictionary(row => row["شناسه"]);
        Assert.Equal((SherlockHolmes, "", "Foxit"),
            (lookups[inBook]["منبع"], lookups[inBook].GetValueOrDefault("وب‌سایت", ""), lookups[inBook]["برنامه‌ی خواندن"]));
        Assert.Equal(("عمومی", "Foxit"), (lookups[inGeneral]["منبع"], lookups[inGeneral]["برنامه‌ی خواندن"]));
        var book = backup.Rows("منبع‌ها").Single(source => source["نام"] == SherlockHolmes);
        Assert.Equal(("", "1"), (book.GetValueOrDefault("وب‌سایت", ""), book["کلمه‌ها"]));
    }

    // The Notebook's file.

    [Fact]
    public async Task An_older_Notebook_is_brought_up_with_everything_in_it_and_the_books_named_by_hand_get_their_title_keys()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var jobOffer = await NotebookTests.JobOfferAsync(tray, 1);
        var commute = await NotebookTests.CommuteAsync(tray, 2);
        tray.Claude.PlayBack(Sentences.TurnedDownAnswer);
        await tray.ExplainAsync(Sentences.TurnedDown()).ToListAsync();   // a repeat
        await tray.NotebookChangeAsync("move", new { lookupIds = new[] { jobOffer }, newSourceName = "Sherlock Holmes" });
        await tray.StopAsync();
        // The file as the app of ticket 04 left it, with a second Reading Source of the same name, as the reader could make then.
        tray.Notebook.Change($"""
            {NotebookFile.BackToVersion7}
            INSERT INTO reading_source (id, created_at, changed_at, device_id, name)
            SELECT '00000000-0000-7000-8000-00000000beef', '2026-12-07T10:00:00.000Z', '2026-12-07T10:00:00.000Z', id, 'sherlock  HOLMES'
              FROM this_device;
            UPDATE lookup SET reading_source_id = '00000000-0000-7000-8000-00000000beef' WHERE id = $commute;
            """, ("$commute", commute));
        string[] kept = ["lookup", "answer", "repeat", "model_call"];
        var before = kept.Select(tray.Notebook.Rows).ToList();

        await tray.StartAgainAsync();

        Assert.Equal(8, tray.Notebook.Version);
        Assert.Equal(before, kept.Select(tray.Notebook.Rows).ToList());
        var sources = tray.Notebook.Rows("reading_source");
        Assert.Equal("sherlock holmes", SourceOf(tray, jobOffer)["title_key"]);
        // The later of the two keeps its Lookups, without the key; web pages and General have none.
        Assert.Null(SourceOf(tray, commute)["title_key"]);
        Assert.All(sources.Where(source => source["address"] is not null), page => Assert.Null(page["title_key"]));
        Assert.Null(sources.Single(source => (string?)source["id"] == Notebook.GeneralId.ToString())["title_key"]);
    }

    [ReadsTextFact]
    public async Task A_Lookup_in_the_Kindle_app_is_saved_under_the_book_UI_Automation_names()
    {
        const string Book = "Agentic AI Engineering: Systems That Reason and Act Autonomously";
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        // The picture is Foxit's: only where the title comes from is the Kindle app's here.
        desktop.AddWindow("Kindle.exe", Place, FakeDesktop.Picture("foxit-page-6.png"), title: "Kindle", documentName: Book);
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);

        var lookupId = await LookUpAstrakhanAsync(tray, desktop);

        Assert.Equal(Book, SourceOf(tray, lookupId)["name"]);
        Assert.Equal("Kindle", tray.Notebook.Rows("lookup").Single()["reading_app"]);
    }

    [ReadsTextFact]
    public async Task A_Lookup_in_a_reading_app_that_gives_no_title_goes_to_General_with_the_apps_name()
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow("Kindle.exe", Place, FakeDesktop.Picture("foxit-page-6.png"), title: "Kindle", documentName: null);
        await PointerOverAsync(tray, Place.Left + 400, Place.Top + 400);

        var lookupId = await LookUpAstrakhanAsync(tray, desktop);

        Assert.Equal(Notebook.GeneralId.ToString(), SourceOf(tray, lookupId)["id"]);
        Assert.Equal("Kindle", tray.Notebook.Rows("lookup").Single()["reading_app"]);
        // No Reading Source is made for it: General is the only one.
        Assert.Single(tray.Notebook.Rows("reading_source"));
    }
}
