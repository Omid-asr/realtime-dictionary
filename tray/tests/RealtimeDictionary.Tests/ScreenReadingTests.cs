using System.Text.RegularExpressions;
using RealtimeDictionary.ReadingSide;
using RealtimeDictionary.Tests.Support;
using static RealtimeDictionary.Tests.Support.Sentences;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The word and the sentence a Ctrl+click reads off the screen, in pictures taken from the
/// tried reading apps with the test book (public domain) open: the pages the capture test
/// found hard, and the cases it left untested. The test plays the click on a fake desktop that
/// shows the picture; Windows' own text recognition reads it, as it does on the reader's PC.
/// </summary>
public class ScreenReadingTests
{
    /// <summary>Thorium's window, as it stood when its pictures were taken.</summary>
    private static readonly ScreenRect ThoriumPlace = new(358, 68, 358 + 1303, 68 + 983);

    /// <summary>A window maximized on a screen of 1920 by 1080, as Windows places it: its frame 9 pixels past the screen's edges.</summary>
    private static readonly ScreenRect Maximized = new(-9, -9, 1929, 1029);

    /// <summary>
    /// A window maximized on a screen of 2560 by 1600 at 175% scaling, as Windows places it: its
    /// frame 12 pixels past the screen's edges. The pictures named "…-at-175.png" were taken so.
    /// </summary>
    private static readonly ScreenRect MaximizedAt175 = new(-12, -12, 2572, 1528);

    /// <summary>Foxit's window, as in the Lookup tests: not at the screen's top left, so the picture's place counts.</summary>
    private static readonly ScreenRect FoxitPlace = new(100, 50, 100 + 1938, 50 + 1038);

    /// <summary>"I had seen little of Holmes lately …": the second sentence goes on for 8 lines in Thorium.</summary>
    private const string LongSentence =
        "My own complete happiness, and the home-centred interests which rise up around the man who first finds himself " +
        "master of his own establishment, were sufficient to absorb all my attention, while Holmes, who loathed every form " +
        "of society with his whole Bohemian soul, remained in our lodgings in Baker Street, buried among his old books, and " +
        "[[alternating]] from week to week between cocaine and ambition, the drowsiness of the drug, and the fierce energy " +
        "of his own keen nature.";

    /// <summary>"alternating" in the long sentence, in the pictures of Thorium's window.</summary>
    private const int ThoriumAlternatingX = 560, ThoriumAlternatingY = 534;

    /// <summary>
    /// What is read for a click is cut to the clicked column: small print read enlarged three
    /// times is quick only when the rest of the window's width is left out. The edges expected
    /// are the column's text, with a little room on each side (pixels of the picture).
    /// </summary>
    [Theory]
    [InlineData("thorium-page.png", 560, 534, 290, 1010)]        // the page's text, not the window's empty sides
    [InlineData("thorium-night.png", 560, 534, 290, 1010)]       // the same, light text on a dark page
    [InlineData("thorium-two-pages.png", 1130, 229, 1060, 1780)] // the right one of two pages side by side
    [InlineData("thorium-two-pages.png", 820, 849, 160, 880)]    // the left one, at its last line
    [InlineData("acrobat-page-6.png", 962, 646, 820, 1500)]      // Acrobat's small print: the page, not the grey around it
    [InlineData("foxit-page-6.png", 349, 285, 160, 1820)]        // the first line under Foxit's tabs
    [InlineData("foxit-page-6.png", 1176, 967, 160, 1820)]       // the last line above its status bar
    [InlineData("acrobat-page-6-at-175.png", 1320, 970, 1100, 2110)]  // small print set so close that its lines are more ink than page
    [InlineData("foxit-page-12-at-175.png", 1312, 392, 260, 2390)]    // the first line under Foxit's tabs, at 150%: not one word's width
    public void What_is_read_is_cut_to_the_clicked_column(string file, int x, int y, int leftmost, int rightmost)
    {
        var place = PlaceOf(file);
        using var picture = new ScreenPicture(new System.Drawing.Bitmap(FakeDesktop.Picture(file)), place);

        var (area, _, _) = TextRecognition.AreaAround(picture, new ScreenPoint(place.Left + x, place.Top + y), textHeight: null);

        Assert.InRange(area.Left - place.Left, leftmost, x);
        Assert.InRange(area.Right - place.Left, x, rightmost);
    }

    [Fact]
    public void The_first_line_under_Foxits_tabs_is_read_across_its_whole_column()
    {
        // The tab strip's thin lines just above it must not pass for lines of text a few pixels
        // high: a gap between two words would then pass for a gutter, and one word be read.
        var place = MaximizedAt175;
        using var picture = new ScreenPicture(new System.Drawing.Bitmap(FakeDesktop.Picture("foxit-page-12-at-175.png")), place);

        var (area, _, _) = TextRecognition.AreaAround(picture, new ScreenPoint(place.Left + 1312, place.Top + 392), textHeight: null);

        Assert.InRange(area.Left - place.Left, 260, 400);     // the page's text begins at about 372
        Assert.InRange(area.Right - place.Left, 2250, 2390);  // and ends at about 2277
    }

    /// <summary>
    /// The first click in a window, before any of its text has been read, enlarges its text as
    /// much as the text's height needs, judged from the pixels: large print isn't read three
    /// times enlarged, which takes seconds. The scale expected is the one the height text
    /// recognition reads there calls for (×3 below 15 pixels, ×2 below 20).
    /// </summary>
    [Theory]
    [InlineData("thorium-page.png", 560, 534, 3)]                // read 14.7 pixels high
    [InlineData("acrobat-page-6.png", 962, 646, 3)]              // 10.7
    [InlineData("acrobat-page-6-larger.png", 900, 600, 2)]       // 16.7
    [InlineData("acrobat-page-6-at-175.png", 1320, 970, 3)]      // 14.7
    [InlineData("foxit-page-6.png", 1176, 967, 1)]               // 26.3
    [InlineData("foxit-page-12-at-175.png", 1319, 706, 1)]       // 30.3
    public void A_windows_first_click_enlarges_its_text_as_its_height_needs(string file, int x, int y, int scale)
    {
        var place = PlaceOf(file);
        using var picture = new ScreenPicture(new System.Drawing.Bitmap(FakeDesktop.Picture(file)), place);

        var (_, chosen, _) = TextRecognition.AreaAround(picture, new ScreenPoint(place.Left + x, place.Top + y), textHeight: null);

        Assert.Equal(scale, chosen);
    }

    /// <summary>Where the window a picture was taken of stood: Thorium's own pictures where it stood, the others maximized.</summary>
    private static ScreenRect PlaceOf(string file) => file switch
    {
        "thorium-page.png" or "thorium-sepia.png" or "thorium-night.png" or "thorium-page-highlighted.png" => ThoriumPlace,
        _ when file.EndsWith("-at-175.png", StringComparison.Ordinal) => MaximizedAt175,
        _ => Maximized,
    };

    [ReadsTextTheory]
    [InlineData("thorium-page.png")]
    [InlineData("thorium-sepia.png")]
    [InlineData("thorium-night.png")]   // light text on a dark page
    [InlineData("thorium-page-highlighted.png")]   // the reader's own yellow highlight over two of its lines
    public async Task A_long_sentence_over_many_lines_in_Thorium_comes_whole_in_each_theme(string picture)
    {
        var sentence = await SentenceAtAsync("Thorium.exe", picture, ThoriumPlace, ThoriumAlternatingX, ThoriumAlternatingY);

        Assert.Equal(LongSentence, sentence);
    }

    [ReadsTextFact]
    public async Task On_a_page_of_two_columns_the_clicked_columns_sentence_is_read()
    {
        // Thorium maximized shows two pages side by side; the right one begins mid-sentence.
        var sentence = await SentenceAtAsync("Thorium.exe", "thorium-two-pages.png", Maximized, 1130, 229);

        Assert.Equal(
            "[[instrument]], or a crack in one of his own high-power lenses, would not be more disturbing than a strong " +
            "emotion in a nature such as his.",
            sentence);
    }

    [ReadsTextFact]
    public async Task A_sentence_cut_by_the_end_of_a_column_is_taken_as_far_as_it_is_visible()
    {
        // "Grit in a sensitive" ends the left page; it goes on at the top of the right one.
        var sentence = await SentenceAtAsync("Thorium.exe", "thorium-two-pages.png", Maximized, 820, 849);

        Assert.Equal("Grit in a [[sensitive]]", sentence);
    }

    [ReadsTextFact]
    public async Task A_sentence_cut_by_the_windows_edge_is_taken_as_far_as_it_is_visible()
    {
        // The last line Foxit's window shows: "From the lower part of the face he appeared to be a man"; "of strong character …" is below it.
        var sentence = await SentenceAtAsync("FoxitPDFReader.exe", "foxit-page-6.png", FoxitPlace, 1176, 967);

        Assert.Equal("From the [[lower]] part of the face he appeared to be a man", sentence);
    }

    [ReadsTextFact]
    public async Task Foxits_toolbar_and_tab_labels_are_never_glued_into_the_sentence()
    {
        // The page's first line, just under the tab labels ("Start", "The Adventures of …") and the toolbar.
        var sentence = await SentenceAtAsync("FoxitPDFReader.exe", "foxit-page-6.png", FoxitPlace, 349, 285);

        Assert.Equal("\"Not a [[bit]], Doctor.", sentence);
    }

    [ReadsTextFact]
    public async Task The_first_line_under_Foxits_tabs_gives_its_whole_sentence_at_a_larger_zoom()
    {
        // Foxit at 150% on a screen at 175%: "She will not be able to. But I hear the rumble of wheels. …"
        var sentence = await SentenceAtAsync("FoxitPDFReader.exe", "foxit-page-12-at-175.png", MaximizedAt175, 1312, 392);

        Assert.Equal("But I hear the rumble of [[wheels]].", sentence);
    }

    [ReadsTextFact]
    public async Task A_last_line_of_one_short_word_ends_its_sentence()
    {
        // "… looking back into the" ends a line; "street." alone on the next one has no tall letter.
        var sentence = await SentenceAtAsync("FoxitPDFReader.exe", "foxit-page-12-at-175.png", MaximizedAt175, 1343, 1021);

        Assert.Equal(
            "Irene Adler, as I will still call her, had hurried up the steps; but she stood at the top with her superb figure " +
            "[[outlined]] against the lights of the hall, looking back into the street.",
            sentence);
    }

    [ReadsTextFact]
    public async Task A_scanned_page_with_no_text_of_its_own_gets_a_Lookup()
    {
        // Page 6 as a scanner makes it, open in Acrobat: a picture, tilted a little, of grey and
        // grainy paper, in a PDF with no text. The small print is misread in places ("I leavy",
        // "ofa"): such misreads go to the model as they are.
        var sentence = await SentenceAtAsync("Acrobat.exe", "acrobat-scanned-page.png", Maximized, 975, 674);

        Assert.Contains("bands of [[astrakhan]] were slashed across the sleeves and fronts of his double-breasted coat,", sentence);
        Assert.EndsWith("single flaming beryl.", sentence);
    }

    [ReadsTextFact]
    public async Task A_window_on_a_second_screen_left_of_the_main_one_is_read_too()
    {
        // A screen left of the main one has negative coordinates: the window is at -1990 … -52.
        var place = new ScreenRect(-1990, 30, -1990 + 1938, 30 + 1038);

        var sentence = await SentenceAtAsync("FoxitPDFReader.exe", "foxit-page-6.png", place, 489, 727);

        Assert.Equal(
            "Heavy bands of [[astrakhan]] were slashed across the sleeves and fronts of his double-breasted coat, while the " +
            "deep blue cloak which was thrown over his shoulders was lined with flame-coloured silk and secured at the neck " +
            "with a brooch which consisted of a single flaming beryl.",
            sentence);
    }

    /// <summary>
    /// A Ctrl+click at a point of a reading app's window that shows a picture (the point in the
    /// picture's pixels): the sentence its Lookup sent the model, with the word marked.
    /// </summary>
    private static async Task<string> SentenceAtAsync(string programFile, string picture, ScreenRect place, int x, int y)
    {
        await using var tray = await TrayUnderTest.StartAsync(desktop: true);
        var desktop = tray.Desktop!;
        desktop.AddWindow(programFile, place, FakeDesktop.Picture(picture));
        desktop.MoveTo(place.Left + x, place.Top + y);
        await tray.Server.ReadingApps!.WorkDoneAsync();
        tray.Claude.PlayBack("NO EXPLANATION: The model's answer doesn't matter here.\n");

        Assert.Equal((HookAnswer.Swallow, HookAnswer.Swallow), desktop.CtrlClick(place.Left + x, place.Top + y));
        await desktop.ReplyAsync(id: 1);

        return Regex.Match(ReadersTurn(tray, 0), "<sentence>(.*)</sentence>", RegexOptions.Singleline).Groups[1].Value;
    }
}
