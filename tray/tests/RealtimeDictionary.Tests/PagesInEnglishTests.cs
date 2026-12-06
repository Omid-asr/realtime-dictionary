using System.Text.Json;
using System.Text.RegularExpressions;
using RealtimeDictionary.Tests.Support;

namespace RealtimeDictionary.Tests;

/// <summary>
/// The windows' pages are written in Persian; in English, language.js puts their words in
/// English from its table, ENGLISH. These tests read the pages as the app serves them and
/// check that every Persian text in them is in that table: the page's own texts and the
/// attributes that are read out, and every text the scripts show, which go through t().
/// </summary>
public partial class PagesInEnglishTests
{
    /// <summary>The scripts that show text; language.js holds the table itself.</summary>
    private static readonly string[] Scripts = ["windows.js", "main-window.js", "small-window.js", "notebook.js", "models.js"];

    [Fact]
    public async Task Every_Persian_text_of_the_windows_has_its_English()
    {
        await using var tray = await TrayUnderTest.StartAsync();
        var english = await EnglishAsync(tray);

        var texts = new List<string>();
        foreach (var page in new[] { "", "small" }) texts.AddRange(PageTexts(await tray.Window.GetStringAsync($"/app/{page}")));
        foreach (var script in Scripts) texts.AddRange(ShownTexts(await tray.Window.GetStringAsync($"/app/{script}"), script));

        Assert.NotEmpty(texts);
        Assert.Equal([], texts.Distinct().Where(text => !english.ContainsKey(text)));
    }

    [Fact]
    public async Task Every_English_text_fills_the_places_its_Persian_has_and_has_no_Persian_in_it()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        foreach (var (persian, inEnglish) in await EnglishAsync(tray))
        {
            var places = Places(persian);
            // "one|many": each of the two fills them.
            foreach (var form in inEnglish.Split('|')) Assert.True(places.SetEquals(Places(form)), $"{persian} → {form}");
            // Only the language's own name stays in Persian, as language choices are named.
            if (persian != "فارسی") Assert.DoesNotMatch(PersianLetter(), inEnglish);
        }
    }

    [Fact]
    public async Task No_script_shows_Persian_except_through_t()
    {
        await using var tray = await TrayUnderTest.StartAsync();

        foreach (var script in Scripts)
        {
            var code = WithoutComments(await tray.Window.GetStringAsync($"/app/{script}"));
            // A text in ' ' or ` ` can't be looked up; one in " " must be what t() or withName() is given.
            Assert.Equal([], OtherQuoted().Matches(code).Select(text => text.Value).Where(text => PersianLetter().IsMatch(text)));
            foreach (Match text in DoubleQuoted().Matches(code))
            {
                if (!PersianLetter().IsMatch(text.Value)) continue;
                var before = code[..text.Index].TrimEnd();
                Assert.True(before.EndsWith("t(", StringComparison.Ordinal) || before.EndsWith("withName(", StringComparison.Ordinal),
                    $"{script}: {text.Value}");
            }
        }
    }

    /// <summary>The table in language.js: its Persian texts and their English.</summary>
    private static async Task<Dictionary<string, string>> EnglishAsync(TrayUnderTest tray)
    {
        var script = await tray.Window.GetStringAsync("/app/language.js");
        const string Start = "const ENGLISH = ";
        var from = script.IndexOf(Start, StringComparison.Ordinal) + Start.Length;
        var to = script.IndexOf("\n};", from, StringComparison.Ordinal) + 2;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(script[from..to], new JsonSerializerOptions { AllowTrailingCommas = true })!;
    }

    /// <summary>
    /// A page's Persian texts as language.js finds them: the text an element marked data-key
    /// names, an element marked data-whole as one text, every other text on its own, and the
    /// attributes that are read out.
    /// </summary>
    private static IEnumerable<string> PageTexts(string page)
    {
        var texts = KeyAttribute().Matches(page).Select(key => key.Groups[1].Value).ToList();
        var rest = WholeElement().Replace(page, whole =>
        {
            texts.Add(Spaced(Tag().Replace(whole.Groups["inside"].Value, "")));
            return "";
        });
        texts.AddRange(TextBetweenTags().Matches(rest).Select(text => text.Groups[1].Value.Trim()));
        texts.AddRange(ReadOutAttribute().Matches(rest).Select(attribute => attribute.Groups[1].Value));
        return texts.Where(text => PersianLetter().IsMatch(text));
    }

    /// <summary>The Persian texts a script shows: each one t() or withName() is given.</summary>
    private static IEnumerable<string> ShownTexts(string script, string name)
    {
        var texts = Shown().Matches(WithoutComments(script)).Select(text => JsonSerializer.Deserialize<string>(text.Groups[1].Value)!).ToList();
        Assert.True(texts.Count > 0, $"{name} shows no text through t().");
        return texts.Where(text => PersianLetter().IsMatch(text));
    }

    private static string WithoutComments(string code) => LineComment().Replace(BlockComment().Replace(code, ""), "");

    private static string Spaced(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    private static HashSet<string> Places(string text) => [.. Place().Matches(text).Select(place => place.Value)];

    [GeneratedRegex(@"\p{IsArabic}")]
    private static partial Regex PersianLetter();

    [GeneratedRegex(@"<(?<tag>\w+)\b[^>]*\sdata-whole\b[^>]*>(?<inside>.*?)</\k<tag>>", RegexOptions.Singleline)]
    private static partial Regex WholeElement();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@">([^<]+)<")]
    private static partial Regex TextBetweenTags();

    [GeneratedRegex(@"\s(?:title|aria-label|placeholder)=""([^""]*)""")]
    private static partial Regex ReadOutAttribute();

    [GeneratedRegex(@"\sdata-key=""([^""]*)""")]
    private static partial Regex KeyAttribute();

    [GeneratedRegex(@"\b(?:t|withName)\(\s*(""(?:[^""\\\n]|\\.)*"")")]
    private static partial Regex Shown();

    [GeneratedRegex(@"""(?:[^""\\\n]|\\.)*""")]
    private static partial Regex DoubleQuoted();

    [GeneratedRegex(@"'[^'\n]*'|`[^`]*`")]
    private static partial Regex OtherQuoted();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"//[^\n]*")]
    private static partial Regex LineComment();

    [GeneratedRegex(@"\{\w+\}")]
    private static partial Regex Place();
}
