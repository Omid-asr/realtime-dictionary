using System.Text.Json;

namespace RealtimeDictionary.Tests.Support;

/// <summary>The sentences the tests look words up in, and small helpers to read a reply.</summary>
public static class Sentences
{
    public const string TurnedDownSentence = "They offered him the job, but he turned it down.";

    /// <summary>A Ctrl+click (or the trigger given) on a word of "They offered him the job, but he turned it down."</summary>
    public static object TurnedDown(
        string word = "down",
        string sentence = TurnedDownSentence,
        string pageTitle = "A job offer",
        string pageUrl = "https://example.com/stories/job-offer",
        int? wordStart = null,
        string trigger = "ctrl-click") => new
    {
        word,
        wordStart = wordStart ?? sentence.IndexOf(word, StringComparison.Ordinal),
        sentence,
        before = "Daniel had waited months for the call.",
        after = "Nobody understood why.",
        pageTitle,
        pageUrl,
        site = new Uri(pageUrl).Host,
        browser = "Chrome",
        trigger,
    };

    /// <summary>The recorded answer for "turned it down", as Claude wrote it.</summary>
    public static string TurnedDownAnswer => TrayUnderTest.Recording("explain-turned-down-persian.txt");

    /// <summary>A complete answer for one word used in its ordinary meaning.</summary>
    public static string AnswerFor(string word, string dictionaryForm, string highlight) =>
        $"""
        EXPRESSION: {word} — {dictionaryForm}
        HIGHLIGHT: {highlight}
        PRONUNCIATION: /ˈɒfə/
        KIND: word
        MEANING: چیزی را به کسی پیشنهاد دادن.
        EQUIVALENTS: «پیشنهاد دادن»
        """;

    /// <summary>An answer to the Trial a model gets before it is added: "off" in "The match was called off because of the heavy rain."</summary>
    public const string CalledOffAnswer = """
        EXPRESSION: called off — call off
        HIGHLIGHT: called off
        PRONUNCIATION: /kɔːl ɒf/
        KIND: phrasal verb
        MEANING: لغو کردن کاری که قرار بود انجام شود، مثل مسابقه یا جلسه.
        EQUIVALENTS: «لغو کردن»، «کنسل کردن»
        """;

    public static string TypeOf(JsonElement e) => e.GetProperty("type").GetString()!;

    /// <summary>The last line event of a reply with this label.</summary>
    public static JsonElement LineEvent(IEnumerable<JsonElement> events, string label) =>
        events.Last(e => TypeOf(e) == "line" && e.GetProperty("label").GetString() == label);

    /// <summary>What the reader's turn of one request to Claude says: the request's one message.</summary>
    /// <param name="request">Which request, counted from 0.</param>
    public static string ReadersTurn(TrayUnderTest tray, int request) =>
        Assert.Single(tray.Claude.Requests[request].Json.GetProperty("messages").EnumerateArray()).GetProperty("content").GetString()!;

    /// <summary>
    /// The Explanation's lines as a panel would show them at the end: each label once, its
    /// pieces joined, and everything before a "restart" event forgotten.
    /// </summary>
    public static List<(string Label, string Text)> LinesIn(IEnumerable<JsonElement> events)
    {
        var lines = new List<(string Label, string Text)>();
        foreach (var e in events)
        {
            if (TypeOf(e) == "restart") lines.Clear();
            if (TypeOf(e) != "line") continue;
            var label = e.GetProperty("label").GetString()!;
            var text = e.GetProperty("text").GetString()!;
            var at = lines.FindIndex(l => l.Label == label);
            if (at < 0) lines.Add((label, text));
            else lines[at] = (label, lines[at].Text + text);
        }
        return lines;
    }
}
