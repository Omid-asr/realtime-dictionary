namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// The word at a character of a paragraph of a document's own text (Word's), and its sentence.
/// </summary>
/// <param name="WordStart">Where the word starts in the sentence.</param>
/// <param name="Before">A little of the paragraph's text before the sentence.</param>
/// <param name="After">A little of it after the sentence.</param>
/// <param name="Pieces">Where each of the sentence's words stands in the sentence, and in the paragraph.</param>
public sealed record WordInParagraph(string Word, int WordStart, string Sentence, string Before, string After, IReadOnlyList<SentencePiece> Pieces)
{
    /// <summary>
    /// The stretch of the paragraph that a stretch of the sentence stands for: from its first
    /// character in a word to its last, the paragraph's own spaces between; null when it holds
    /// no character of a word of the sentence.
    /// </summary>
    public (int Start, int Length)? InParagraph(int start, int length)
    {
        var end = start + length;
        if (start < 0 || length <= 0) return null;
        var first = Pieces.FirstOrDefault(p => p.InSentence + p.Length > start && p.InSentence < end);
        var last = Pieces.LastOrDefault(p => p.InSentence < end && p.InSentence + p.Length > start);
        if (first is null || last is null) return null;
        var from = first.InParagraph + Math.Max(0, start - first.InSentence);
        var to = last.InParagraph + Math.Min(last.Length, end - last.InSentence);
        return to > from ? (from, to - from) : null;
    }
}

/// <summary>A word of a sentence taken from a paragraph: where it starts in the sentence, where in the paragraph, and how long it is.</summary>
public sealed record SentencePiece(int InSentence, int InParagraph, int Length);

/// <summary>
/// Finds the word at a character of a paragraph of a document's own text, and its sentence,
/// with the extension's rules, as the text is exact (find-word.js):
/// <list type="bullet">
/// <item>The words stand between spaces and the document's marks (a paragraph's end, a table
/// cell's, a line break). A word to look up has a Latin letter, and is in no address
/// (<see cref="PrintedText"/>'s word rule, which is the extension's).</item>
/// <item>The sentence ends where the browser's sentence segmenter ends one (Unicode's sentence
/// rules): at "!" or "?", and at a full stop unless the next word starts in lower case ("etc. at",
/// "p.m. on"); but not after a title or an initial (ABBREVIATION_AT_END: "Mr.", "St.", "J.").
/// It ends at the paragraph's end too.</item>
/// <item>The sentence's words are joined by one space each, as on a page. A sentence of more than
/// about 300 words is one no full stop ended: only about 150 words on each side of the word go.</item>
/// </list>
/// </summary>
public static partial class ParagraphText
{
    /// <summary>A sentence of more words than this is no sentence a full stop ended.</summary>
    private const int LongestSentenceWords = 300;

    /// <summary>How many words on each side of the pointed word go along when only a part of a sentence does.</summary>
    private const int WordsOnEachSide = 150;

    /// <summary>
    /// The word at a character of a paragraph and its sentence; null when the character is no
    /// part of a word to look up: a space, a full stop, a number, an address.
    /// </summary>
    /// <param name="paragraph">The paragraph's text, as the document gives it, its end mark too.</param>
    /// <param name="at">Where the character is in it.</param>
    public static WordInParagraph? Find(string paragraph, int at)
    {
        if (at < 0 || at >= paragraph.Length || StandsBetween(paragraph[at])) return null;
        var tokens = TokensOf(paragraph);
        var pointed = tokens.FindIndex(t => at >= t.Start && at < t.Start + t.Length);
        var token = tokens[pointed];
        var tokenText = paragraph.Substring(token.Start, token.Length);
        var word = PrintedText.Word.Matches(tokenText).FirstOrDefault(w => at - token.Start >= w.Index && at - token.Start < w.Index + w.Length);
        if (word is null || !word.Value.Any(PrintedText.IsLatinLetter) || PrintedText.IsInAddress(tokenText, word)) return null;

        var texts = tokens.Select(t => paragraph.Substring(t.Start, t.Length)).ToList();
        var start = pointed;
        while (start > 0 && !EndsSentence(texts, start - 1)) start--;
        var end = pointed;
        while (end < tokens.Count - 1 && !EndsSentence(texts, end)) end++;
        if (end - start + 1 > LongestSentenceWords)
            (start, end) = (Math.Max(start, pointed - WordsOnEachSide), Math.Min(end, pointed + WordsOnEachSide));

        var sentence = new System.Text.StringBuilder();
        var pieces = new List<SentencePiece>();
        var wordStart = 0;
        for (var t = start; t <= end; t++)
        {
            if (t > start) sentence.Append(' ');
            if (t == pointed) wordStart = sentence.Length + word.Index;
            pieces.Add(new SentencePiece(sentence.Length, tokens[t].Start, tokens[t].Length));
            sentence.Append(texts[t]);
        }
        var before = string.Join(' ', texts.Take(start));
        var after = string.Join(' ', texts.Skip(end + 1));
        return new WordInParagraph(
            word.Value, wordStart, sentence.ToString(),
            before.Length > PrintedText.ContextLength ? before[^PrintedText.ContextLength..] : before,
            after.Length > PrintedText.ContextLength ? after[..PrintedText.ContextLength] : after,
            pieces);
    }

    /// <summary>What may close a sentence after its last mark: quotes and brackets.</summary>
    private const string Closers = "\"'”’)]»";

    /// <summary>
    /// A title or an initial with its full stop, which the extension doesn't end a sentence after
    /// (ABBREVIATION_AT_END in find-word.js), in capitals as written there.
    /// </summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"^[(\[“""'‘]*(?:Mr|Mrs|Ms|Dr|Prof|St|Sr|Jr|Gen|Col|Lt|Sgt|Rev|Mt|vs|e\.g|i\.e|\p{Lu})\.$")]
    private static partial System.Text.RegularExpressions.Regex TitleOrInitial();

    /// <summary>
    /// Whether a word of the paragraph ends its sentence, as the browser's sentence segmenter
    /// and the extension end one: "!" or "?" at its end, but for quotes and brackets; or a full
    /// stop, unless it is a title's or an initial's, or the first letter after it is in lower case.
    /// </summary>
    private static bool EndsSentence(List<string> words, int at)
    {
        var bare = words[at].TrimEnd(Closers.ToCharArray());
        if (bare.Length == 0) return false;
        if (bare[^1] is '!' or '?') return true;
        if (bare[^1] != '.' || TitleOrInitial().IsMatch(words[at])) return false;
        // Unicode's rule SB8: a full stop followed by a lower-case letter, with only marks, digits
        // and spaces between, ends nothing.
        foreach (var c in words.Skip(at + 1).SelectMany(word => word))
        {
            if (char.IsLetter(c)) return !char.IsLower(c);
            if (c is '.' or '!' or '?') return true;
        }
        return true;
    }

    /// <summary>Whether a character stands between words: a space, or one of the document's marks (a paragraph's end "\r", a cell's "\a", a line break "\v").</summary>
    private static bool StandsBetween(char c) => char.IsWhiteSpace(c) || char.IsControl(c);

    /// <summary>The paragraph's runs of characters between spaces and marks: where each starts, and how long it is.</summary>
    private static List<(int Start, int Length)> TokensOf(string paragraph)
    {
        var tokens = new List<(int, int)>();
        for (var i = 0; i < paragraph.Length;)
        {
            if (StandsBetween(paragraph[i]))
            {
                i++;
                continue;
            }
            var start = i;
            while (i < paragraph.Length && !StandsBetween(paragraph[i])) i++;
            tokens.Add((start, i - start));
        }
        return tokens;
    }
}
