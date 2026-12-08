using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;

namespace RealtimeDictionary.Storage;

/// <summary>What is asked of the Notebook before a model call: has this been looked up before?</summary>
/// <param name="SentenceKey">The sentence as <see cref="SentenceText.KeyOf"/> gives it.</param>
/// <param name="WordStart">Where the pointed word starts in that sentence.</param>
public sealed record LookupKey(string SentenceKey, string ExplanationLanguage, int WordStart, int WordLength);

/// <summary>A Lookup that got an Explanation, ready to be saved.</summary>
public sealed record NewLookup
{
    public required LookupKey Key { get; init; }
    public required string PointedWord { get; init; }
    public required string Sentence { get; init; }
    public required string SentText { get; init; }
    public required Explanation Explanation { get; init; }

    /// <summary>
    /// The page's address, as <see cref="ReadingSourceAddress.Of"/> gives it; null for a
    /// Lookup that goes to General, such as one in a reading app that gave no title.
    /// </summary>
    public required string? PageAddress { get; init; }

    public required string PageTitle { get; init; }

    /// <summary>
    /// For a Lookup in a reading app, the title of the book or document it was read in: its
    /// Reading Source is the one of that title. Null for a web page, and for a reading app
    /// that gave no title, whose Lookup goes to General.
    /// </summary>
    public string? BookTitle { get; init; }
    public required string Website { get; init; }
    public required string ReadingApp { get; init; }
    public required string StartedBy { get; init; }

    /// <summary>The answers the reader rejected before this one, the first one first; saved before it, marked rejected.</summary>
    public IReadOnlyList<RejectedAnswer> RejectedBefore { get; init; } = [];
}

/// <summary>An answer the reader rejected, with the company and the model that wrote it.</summary>
public sealed record RejectedAnswer(Explanation Explanation, string Company, string Model, string Effort);

/// <summary>A saved Lookup as a repeat shows it.</summary>
/// <param name="Spans">Where the HIGHLIGHT words are in the sentence.</param>
/// <param name="More">The Example and Details the reader opened for this answer, if any.</param>
public sealed record SavedLookup(
    Guid LookupId, Explanation Explanation, IReadOnlyList<(int Start, int Length)> Spans, LabelledAnswer? More);

/// <summary>What More needs of a saved Lookup: the answer on show and what Explain was sent for it.</summary>
/// <param name="AnswerId">The answer on show: the last one not rejected.</param>
/// <param name="More">The More already saved for that answer, if any.</param>
public sealed record LookupForMore(
    Guid LookupId, Guid AnswerId, string SentText, string ExplanationLanguage, Explanation Explanation, LabelledAnswer? More);

/// <summary>What Another meaning needs of a saved Lookup.</summary>
/// <param name="Key">The sentence and the pointed word, as they were when the Lookup was saved.</param>
/// <param name="Answers">Every answer the Lookup has got, the first one first, rejected or not.</param>
public sealed record LookupForAnotherMeaning(Guid LookupId, LookupKey Key, string SentText, IReadOnlyList<Explanation> Answers);

/// <summary>One month's figures from the Notebook.</summary>
/// <param name="AverageFirstViewMs">Over the Lookups whose wait the extension reported; null when none did.</param>
public sealed record MonthFigures(int Lookups, int Rejected, int Flagged, long CostNanoUsd, int? AverageFirstViewMs)
{
    /// <summary>
    /// Bad answers (the rejected and Flagged ones) as "about 1 in N" Lookups; null when there
    /// were none. A Lookup rejected more than once makes it 1 in 1, never less.
    /// </summary>
    public int? BadAnswersOneIn => Rejected + Flagged is var bad and > 0
        ? Math.Max(1, (int)Math.Round((double)Lookups / bad, MidpointRounding.AwayFromZero))
        : null;
}

/// <summary>A Reading Source as the Notebook shows it. A web page's address is never part of it.</summary>
/// <param name="General">Whether this is General, the Reading Source of Lookups whose reading app gave no title.</param>
public sealed record SourceShown(Guid Id, string Name, string? Website, bool General);

/// <summary>How the Notebook's list is put in order.</summary>
public enum NotebookOrder
{
    /// <summary>The newest Lookup first.</summary>
    Newest,

    /// <summary>
    /// By Reading Source: the pages of one website together, the website read last first,
    /// and in it the page read last first; within a page, the newest Lookup first.
    /// </summary>
    BySource,

    /// <summary>By the Expression's dictionary form, A to Z; one Expression's Lookups together, the newest first.</summary>
    AToZ,
}

/// <summary>
/// Which Lookups the Notebook's list shows. Lookups of a Known Expression show only under
/// <see cref="Known"/>; every other filter, and none, leaves them out.
/// </summary>
public enum NotebookFilter
{
    /// <summary>Every Lookup whose Expression isn't Known.</summary>
    None,

    /// <summary>The Lookups the reader Flagged («جواب خوب نبود»).</summary>
    Flagged,

    /// <summary>The Lookups with an answer the reader rejected with "Not this meaning?".</summary>
    Rejected,

    /// <summary>The Lookups in General, the Reading Source of reading apps that give no title.</summary>
    General,

    /// <summary>The Lookups of the Expressions the reader marked Known («بلدم»).</summary>
    Known,
}

/// <summary>What the Notebook's list shows, and in which order.</summary>
/// <param name="Search">
/// What the search box holds: only Lookups whose Expression, sentence or Persian hold every
/// word of it are shown (<see cref="NotebookSearch"/>).
/// </param>
public sealed record NotebookQuery(
    NotebookOrder Order = NotebookOrder.Newest, NotebookFilter Filter = NotebookFilter.None, string Search = "");

/// <summary>A row of the Notebook's list: one saved Lookup, as the reader reviews it.</summary>
/// <param name="Expression">The Expression in its dictionary form.</param>
/// <param name="Sentence">The sentence, or for a long one the part of it the Notebook shows.</param>
/// <param name="Bold">Where the Expression's words are in <paramref name="Sentence"/>.</param>
/// <param name="Short">The short meaning: the Persian equivalents, or the meaning when there are none.</param>
/// <param name="CreatedAt">When the Lookup was made, in UTC, as the file has it.</param>
/// <param name="Seen">How many times the reader has seen it: once, and once more for each repeat.</param>
/// <param name="Known">Whether its Expression is marked Known («بلدم»).</param>
/// <param name="Flagged">Whether the reader Flagged its answer («جواب خوب نبود»).</param>
/// <param name="FlagNote">The short note the reader wrote with the Flag, if any.</param>
/// <param name="ReadingApp">
/// Where it was read: the Windows reading app's name, such as "Kindle", or the browser's
/// ("Chrome", "Edge"). The Notebook shows it beside each Lookup in General.
/// </param>
/// <param name="Group">
/// The group the row is in, the same for every row of it: its Reading Source when the list
/// is by Reading Source, its Expression when it is A–Z, none when it is newest first.
/// </param>
public sealed record NotebookRow(
    Guid LookupId, string Expression, string Sentence, IReadOnlyList<(int Start, int Length)> Bold, string Short,
    SourceShown Source, string CreatedAt, int Seen, bool Known, bool Flagged, string? FlagNote, string ReadingApp,
    string? Group = null);

/// <summary>A Reading Source as the Notebook offers it to move Lookups to, with how many Lookups it holds.</summary>
public sealed record SourceWithCount(SourceShown Source, int Lookups);

/// <summary>A saved Lookup in full, as its row opens in the Notebook.</summary>
/// <param name="Answer">The answer the panel shows: the last one not rejected, or the last one when every one was.</param>
/// <param name="More">The More the reader opened under that answer, if any.</param>
public sealed record LookupInFull(NotebookRow Row, string ExplanationLanguage, Explanation Answer, LabelledAnswer? More);

/// <summary>A page of the Notebook's list.</summary>
/// <param name="Total">How many Lookups the whole list has.</param>
public sealed record NotebookPage(int Total, IReadOnlyList<NotebookRow> Rows);

/// <summary>
/// The Notebook: one SQLite file in the app's data folder, opened only by the tray app.
/// It holds the saved Lookups with their answers and any More, the Reading Sources, the
/// repeats, the Known marks, the cost ledger, the app's settings and the websites the
/// dictionary is turned off on. It is also the cache:
/// a repeat is answered from here.
///
/// Every record is made ready for syncing with the phone later: its id is made on this
/// device and begins with the time (UUIDv7), it carries its created and changed times,
/// its device, a deleted mark and an owner that stays empty until there are accounts.
/// Things that are counted (repeats, model calls, answers) are rows that are added,
/// never numbers that are changed.
/// </summary>
public sealed partial class Notebook : IDisposable
{
    public const string FileName = "notebook.db";

    /// <summary>
    /// General, the Reading Source for Lookups whose reading app gives no title. Its id is
    /// the same on every device, so each device's General is one record once they sync.
    /// </summary>
    public static readonly Guid GeneralId = new("00000000-0000-7000-8000-000000000001");

    /// <summary>The longest note the reader can write with a Flag: a few short sentences.</summary>
    public const int FlagNoteLength = 500;

    /// <summary>The longest name the reader can give a Reading Source.</summary>
    public const int SourceNameLength = 300;

    private const string Schema = """
        CREATE TABLE this_device (
            id          TEXT PRIMARY KEY,
            created_at  TEXT NOT NULL
        );

        CREATE TABLE reading_source (
            id          TEXT PRIMARY KEY,
            created_at  TEXT NOT NULL,
            changed_at  TEXT NOT NULL,
            device_id   TEXT NOT NULL,
            owner_id    TEXT,
            deleted     INTEGER NOT NULL DEFAULT 0,
            name        TEXT NOT NULL,
            website     TEXT,
            address     TEXT UNIQUE          -- a web page's identity; never shown as a link
        );

        CREATE TABLE lookup (
            id                    TEXT PRIMARY KEY,
            created_at            TEXT NOT NULL,
            changed_at            TEXT NOT NULL,
            device_id             TEXT NOT NULL,
            owner_id              TEXT,
            deleted               INTEGER NOT NULL DEFAULT 0,
            reading_source_id     TEXT NOT NULL REFERENCES reading_source (id),
            reading_app           TEXT NOT NULL,
            started_by            TEXT NOT NULL,
            explanation_language  TEXT NOT NULL,
            pointed_word          TEXT NOT NULL,
            pointed_word_start    INTEGER NOT NULL,   -- in the sentence, counted from 0
            expression            TEXT NOT NULL,      -- as in the sentence
            dictionary_form       TEXT NOT NULL,
            highlight             TEXT NOT NULL,      -- the HIGHLIGHT words, as the model named them
            highlight_spans       TEXT NOT NULL,      -- where they are in the sentence: [[start, length], ...]
            sentence              TEXT NOT NULL,
            sentence_key          TEXT NOT NULL,      -- the sentence as repeats compare it
            sent_text             TEXT NOT NULL,      -- the exact text sent to the Meaning Engine
            flagged               INTEGER NOT NULL DEFAULT 0,
            flag_note             TEXT,
            sent_to_anki          INTEGER NOT NULL DEFAULT 0,
            first_words_ms        INTEGER,            -- from the click, as the extension measured it
            first_view_ms         INTEGER
        );
        CREATE INDEX lookup_by_sentence ON lookup (sentence_key);

        CREATE TABLE answer (
            id              TEXT PRIMARY KEY,
            created_at      TEXT NOT NULL,
            changed_at      TEXT NOT NULL,
            device_id       TEXT NOT NULL,
            owner_id        TEXT,
            deleted         INTEGER NOT NULL DEFAULT 0,
            lookup_id       TEXT NOT NULL REFERENCES lookup (id),
            position        INTEGER NOT NULL,   -- 1 for the first answer; the last one not rejected is shown
            lines           TEXT NOT NULL,      -- the labelled lines, one "LABEL: text" per line
            prompt_version  TEXT NOT NULL,
            model           TEXT NOT NULL,
            effort          TEXT NOT NULL,
            rejected        INTEGER NOT NULL DEFAULT 0
        );
        CREATE INDEX answer_by_lookup ON answer (lookup_id);

        CREATE TABLE repeat (
            id                  TEXT PRIMARY KEY,
            created_at          TEXT NOT NULL,
            changed_at          TEXT NOT NULL,
            device_id           TEXT NOT NULL,
            owner_id            TEXT,
            deleted             INTEGER NOT NULL DEFAULT 0,
            lookup_id           TEXT NOT NULL REFERENCES lookup (id),
            pointed_word        TEXT NOT NULL,
            pointed_word_start  INTEGER NOT NULL
        );
        CREATE INDEX repeat_by_lookup ON repeat (lookup_id);

        CREATE TABLE model_call (
            id                     TEXT PRIMARY KEY,
            created_at             TEXT NOT NULL,   -- when the call ended, UTC
            changed_at             TEXT NOT NULL,
            device_id              TEXT NOT NULL,
            owner_id               TEXT,
            deleted                INTEGER NOT NULL DEFAULT 0,
            operation              TEXT NOT NULL,
            model                  TEXT NOT NULL,
            effort                 TEXT NOT NULL,
            input_tokens           INTEGER NOT NULL,
            cache_write_5m_tokens  INTEGER NOT NULL,
            cache_write_1h_tokens  INTEGER NOT NULL,
            cache_read_tokens      INTEGER NOT NULL,
            output_tokens          INTEGER NOT NULL,
            cost_nano_usd          INTEGER NOT NULL,   -- billionths of a US dollar
            first_words_ms         INTEGER,
            total_ms               INTEGER NOT NULL,
            outcome                TEXT NOT NULL,      -- done, refused, error or cancelled
            lookup_id              TEXT REFERENCES lookup (id)
        );
        CREATE INDEX model_call_by_time ON model_call (created_at);

        PRAGMA user_version = 1;
        """;

    /// <summary>Added on 2026-12-05 to files of version 1: the More a reader opened under an answer.</summary>
    private const string MoreTable = """
        CREATE TABLE more (
            id              TEXT PRIMARY KEY,
            created_at      TEXT NOT NULL,
            changed_at      TEXT NOT NULL,
            device_id       TEXT NOT NULL,
            owner_id        TEXT,
            deleted         INTEGER NOT NULL DEFAULT 0,
            lookup_id       TEXT NOT NULL REFERENCES lookup (id),
            answer_id       TEXT NOT NULL REFERENCES answer (id),   -- the answer it was opened under
            lines           TEXT NOT NULL,      -- the labelled lines, one "LABEL: text" per line
            prompt_version  TEXT NOT NULL,
            model           TEXT NOT NULL,
            effort          TEXT NOT NULL
        );
        CREATE INDEX more_by_answer ON more (answer_id);

        PRAGMA user_version = 2;
        """;

    /// <summary>
    /// Added on 2026-12-06 to files of version 2: for a long sentence, the part around the
    /// Expression that the Notebook shows. Null when the sentence is shown whole.
    /// </summary>
    private const string ShownPartColumn = """
        ALTER TABLE lookup ADD COLUMN shown_part TEXT;

        PRAGMA user_version = 3;
        """;

    /// <summary>
    /// Added on 2026-12-06 to files of version 3: the app's settings, one row per setting.
    /// A setting belongs to the device it was made on, so another device's choice never
    /// changes how this PC starts or where its windows open.
    /// </summary>
    private const string SettingTable = """
        CREATE TABLE setting (
            id          TEXT PRIMARY KEY,
            created_at  TEXT NOT NULL,
            changed_at  TEXT NOT NULL,
            device_id   TEXT NOT NULL,
            owner_id    TEXT,
            deleted     INTEGER NOT NULL DEFAULT 0,
            name        TEXT NOT NULL,
            value       TEXT NOT NULL,
            UNIQUE (device_id, name)
        );

        PRAGMA user_version = 4;
        """;

    /// <summary>
    /// Added on 2026-12-06 to files of version 4: the Expressions the reader marked Known.
    /// The mark belongs to an Expression, by its dictionary form, not to one Lookup; taking
    /// it off sets the deleted mark.
    /// </summary>
    private const string KnownTable = """
        CREATE TABLE known (
            id               TEXT PRIMARY KEY,
            created_at       TEXT NOT NULL,
            changed_at       TEXT NOT NULL,
            device_id        TEXT NOT NULL,
            owner_id         TEXT,
            deleted          INTEGER NOT NULL DEFAULT 0,
            dictionary_form  TEXT NOT NULL   -- as the Notebook compares it: no spaces at its ends, lower case, one kind of quote
        );
        CREATE INDEX known_by_form ON known (dictionary_form);

        PRAGMA user_version = 5;
        """;

    /// <summary>
    /// Added on 2026-12-06 to files of version 5: the websites the reader turned the
    /// dictionary off on. Turning one back on sets the deleted mark. Unlike a setting, the
    /// list is not this device's alone: a site the reader keeps private is private everywhere.
    /// </summary>
    private const string SiteOffTable = """
        CREATE TABLE site_off (
            id          TEXT PRIMARY KEY,
            created_at  TEXT NOT NULL,
            changed_at  TEXT NOT NULL,
            device_id   TEXT NOT NULL,
            owner_id    TEXT,
            deleted     INTEGER NOT NULL DEFAULT 0,
            site        TEXT NOT NULL   -- as the app compares it: the host in lower case, without "www."
        );
        CREATE INDEX site_off_by_site ON site_off (site);

        PRAGMA user_version = 6;
        """;

    /// <summary>
    /// Added on 2026-12-06 to files of version 6: the company whose model wrote an answer or
    /// a More, or was called, by the name the app shows for it. Everything before was Anthropic's.
    /// </summary>
    private const string CompanyColumns = """
        ALTER TABLE answer ADD COLUMN company TEXT NOT NULL DEFAULT 'Anthropic';
        ALTER TABLE more ADD COLUMN company TEXT NOT NULL DEFAULT 'Anthropic';
        ALTER TABLE model_call ADD COLUMN company TEXT NOT NULL DEFAULT 'Anthropic';

        PRAGMA user_version = 7;
        """;

    /// <summary>
    /// Added on 2026-12-08 to files of version 7: a book's identity, its title as the Notebook
    /// compares titles (<see cref="TitleKey"/>), so one book read in two reading apps is one
    /// Reading Source. None for a web page, whose address is its identity, and for General. A
    /// Reading Source the reader named before gets the key of its name, so a book of that title
    /// joins it; where two had one name, the first one still there.
    /// </summary>
    private const string TitleKeyColumn = """
        ALTER TABLE reading_source ADD COLUMN title_key TEXT;
        CREATE UNIQUE INDEX reading_source_by_title_key ON reading_source (title_key);
        UPDATE reading_source SET title_key = rtd_title_key(name)
         WHERE address IS NULL AND id <> $general
           AND rowid = (SELECT named.rowid FROM reading_source named
                         WHERE named.address IS NULL AND named.id <> $general
                           AND rtd_title_key(named.name) = rtd_title_key(reading_source.name)
                         ORDER BY named.deleted, named.created_at, named.rowid LIMIT 1);

        PRAGMA user_version = 8;
        """;

    /// <summary>Whether the Expression of Lookup "l" is marked Known.</summary>
    private const string IsKnown = """
        EXISTS (SELECT 1 FROM known k WHERE k.dictionary_form = rtd_form_key(l.dictionary_form) AND k.deleted = 0)
        """;

    /// <summary>
    /// The id of the answer of Lookup "l" that is shown: the last one not rejected. When
    /// the reader rejected every one and no other came, the last one is still shown.
    /// </summary>
    private const string AnswerOnShow = """
        (SELECT shown.id FROM answer shown
          WHERE shown.lookup_id = l.id AND shown.deleted = 0
          ORDER BY shown.rejected, shown.position DESC LIMIT 1)
        """;

    /// <summary>The lines of the More saved for answer "a", or null.</summary>
    private const string SavedMore = """
        (SELECT m.lines FROM more m
          WHERE m.answer_id = a.id AND m.deleted = 0
          ORDER BY m.created_at DESC, m.rowid DESC LIMIT 1)
        """;

    private readonly SqliteConnection _file;
    private readonly TimeProvider _clock;
    private readonly string _device;
    private readonly Lock _oneAtATime = new();

    private Notebook(SqliteConnection file, TimeProvider clock)
    {
        _file = file;
        _clock = clock;
        AddFunctions();
        using (var setUp = _file.BeginTransaction())
        {
            // A file is brought up to date one version at a time; nothing already in it changes.
            if ((long)Scalar("PRAGMA user_version")! == 0) Run(Schema);
            if ((long)Scalar("PRAGMA user_version")! == 1) Run(MoreTable);
            if ((long)Scalar("PRAGMA user_version")! == 2) Run(ShownPartColumn);
            if ((long)Scalar("PRAGMA user_version")! == 3) Run(SettingTable);
            if ((long)Scalar("PRAGMA user_version")! == 4) Run(KnownTable);
            if ((long)Scalar("PRAGMA user_version")! == 5) Run(SiteOffTable);
            if ((long)Scalar("PRAGMA user_version")! == 6) Run(CompanyColumns);
            if ((long)Scalar("PRAGMA user_version")! == 7) Run(TitleKeyColumn, ("$general", Text(GeneralId)));
            _device = (string?)Scalar("SELECT id FROM this_device") ?? NewId();
            Run("INSERT OR IGNORE INTO this_device (id, created_at) VALUES ($id, $now)", ("$id", _device), ("$now", Now()));
            Run("""
                INSERT OR IGNORE INTO reading_source (id, created_at, changed_at, device_id, name)
                VALUES ($id, $now, $now, $device, 'General')
                """, ("$id", Text(GeneralId)), ("$now", Now()), ("$device", _device));
            setUp.Commit();
        }
    }

    /// <summary>Opens the Notebook in this folder, making the file on the first start.</summary>
    public static Notebook Open(string dataFolder, TimeProvider clock)
    {
        Directory.CreateDirectory(dataFolder);
        var file = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(dataFolder, FileName),
            Pooling = false,
        }.ToString());
        try
        {
            file.Open();
            using (var mode = file.CreateCommand())
            {
                // Write-ahead mode: the file stays whole if the app is stopped in the middle of a write.
                mode.CommandText = "PRAGMA journal_mode = WAL; PRAGMA foreign_keys = ON;";
                mode.ExecuteNonQuery();
            }
            return new Notebook(file, clock);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The saved Lookup this would repeat, with the answer to show: a Lookup of the same
    /// sentence in the same Explanation Language, not deleted, where the pointed word is
    /// one of its HIGHLIGHT words or was answered with the answer it shows now. Null when
    /// there is none.
    /// </summary>
    public SavedLookup? FindSaved(LookupKey key)
    {
        lock (_oneAtATime)
        {
            using var command = Command($"""
                SELECT l.id, l.highlight_spans, a.lines, {SavedMore},
                       EXISTS (SELECT 1 FROM repeat r
                                WHERE r.lookup_id = l.id AND r.pointed_word_start = $start AND r.deleted = 0
                                  AND r.created_at >= a.created_at)   -- not a repeat of an answer rejected since
                  FROM lookup l JOIN answer a ON a.id = {AnswerOnShow}
                 WHERE l.sentence_key = $sentence AND l.explanation_language = $language AND l.deleted = 0
                 ORDER BY l.created_at DESC, l.rowid DESC
                """, ("$sentence", key.SentenceKey), ("$language", key.ExplanationLanguage), ("$start", key.WordStart));
            using var rows = command.ExecuteReader();
            while (rows.Read())
            {
                var pointedBefore = rows.GetBoolean(4);
                var spans = SentenceText.SpansFromText(rows.GetString(1));
                var onHighlight = SentenceText.Overlap(spans, [(key.WordStart, key.WordLength)]);
                if (onHighlight || pointedBefore)
                    return new(Guid.Parse(rows.GetString(0)), ExplanationFrom(rows.GetString(2)), spans, MoreFrom(rows, 3));
            }
            return null;
        }
    }

    /// <summary>What More needs of this Lookup. Null when it isn't saved, or has no answer left to show.</summary>
    public LookupForMore? FindForMore(Guid lookupId)
    {
        lock (_oneAtATime)
        {
            using var command = Command($"""
                SELECT a.id, l.sent_text, l.explanation_language, a.lines, {SavedMore}
                  FROM lookup l JOIN answer a ON a.id = {AnswerOnShow}
                 WHERE l.id = $id AND l.deleted = 0
                """, ("$id", Text(lookupId)));
            using var rows = command.ExecuteReader();
            return rows.Read()
                ? new(lookupId, Guid.Parse(rows.GetString(0)), rows.GetString(1), rows.GetString(2),
                    ExplanationFrom(rows.GetString(3)), MoreFrom(rows, 4))
                : null;
        }
    }

    /// <summary>What Another meaning needs of this Lookup. Null when it isn't saved.</summary>
    public LookupForAnotherMeaning? FindForAnotherMeaning(Guid lookupId)
    {
        lock (_oneAtATime)
        {
            LookupKey key;
            string sentText;
            using (var command = Command("""
                SELECT sentence_key, explanation_language, pointed_word_start, pointed_word, sent_text
                  FROM lookup WHERE id = $id AND deleted = 0
                """, ("$id", Text(lookupId))))
            {
                using var rows = command.ExecuteReader();
                if (!rows.Read()) return null;
                key = new(rows.GetString(0), rows.GetString(1), rows.GetInt32(2), rows.GetString(3).Length);
                sentText = rows.GetString(4);
            }

            var answers = new List<Explanation>();
            using (var command = Command(
                "SELECT lines FROM answer WHERE lookup_id = $id AND deleted = 0 ORDER BY position", ("$id", Text(lookupId))))
            {
                using var rows = command.ExecuteReader();
                while (rows.Read()) answers.Add(ExplanationFrom(rows.GetString(0)));
            }
            return new(lookupId, key, sentText, answers);
        }
    }

    private static Explanation ExplanationFrom(string lines) => new(LabelledAnswer.LinesFrom(lines));

    private static LabelledAnswer? MoreFrom(SqliteDataReader rows, int column) =>
        rows.IsDBNull(column) ? null : new(LabelledAnswer.LinesFrom(rows.GetString(column)));

    /// <summary>
    /// Counts one more look at a saved Lookup. Its Expression is no longer Known: looking it
    /// up again means it isn't learned.
    /// </summary>
    public void RecordRepeat(Guid lookupId, string pointedWord, int pointedWordStart)
    {
        lock (_oneAtATime)
        {
            using var all = _file.BeginTransaction();
            AddRepeat(lookupId, pointedWord, pointedWordStart);
            all.Commit();
        }
    }

    /// <summary>
    /// Saves a Lookup with its answer and the model call that paid for it, and gives back
    /// the Lookup's id. When the Expression is already saved for this sentence, nothing new
    /// is saved: it counts as a repeat of that Lookup, and that Lookup's id comes back. The
    /// call's cost is recorded either way, and the Expression is no longer Known.
    /// </summary>
    public Guid Save(NewLookup lookup, ModelCall call)
    {
        lock (_oneAtATime)
        {
            using var all = _file.BeginTransaction();
            var spans = SentenceText.HighlightSpans(
                lookup.Key.SentenceKey, lookup.Explanation.Highlight, lookup.Key.WordStart, lookup.Key.WordLength);
            var id = SavedWithSameExpression(lookup, spans);
            if (id is { } saved)
            {
                AddRepeat(saved, lookup.PointedWord, lookup.Key.WordStart);
            }
            else
            {
                id = AddLookup(lookup, spans, call);
            }
            AddModelCall(call, id);
            all.Commit();
            return id.Value;
        }
    }

    /// <summary>
    /// Marks the answer a Lookup shows as rejected: the reader clicked "Not this meaning?".
    /// The answer is kept, so bad answers can be reviewed. A Lookup never has two answers
    /// that are not rejected: another one is saved only after this.
    /// </summary>
    public void RejectAnswerOnShow(Guid lookupId)
    {
        lock (_oneAtATime)
        {
            Run("""
                UPDATE answer SET rejected = 1, changed_at = $now
                 WHERE lookup_id = $lookup AND rejected = 0 AND deleted = 0
                """, ("$lookup", Text(lookupId)), ("$now", Now()));
        }
    }

    /// <summary>
    /// Saves the answer that takes the place of a Lookup's rejected ones, with the model
    /// call that paid for it. From now on it is the answer the Lookup shows, and the Lookup
    /// names its Expression and where that is in the sentence. A Lookup sent to Anki before
    /// goes in the next Anki file again, so its card there takes the new answer.
    /// </summary>
    /// <param name="key">The Lookup's sentence and pointed word.</param>
    public void SaveAnotherAnswer(Guid lookupId, LookupKey key, Explanation explanation, ModelCall call)
    {
        lock (_oneAtATime)
        {
            using var all = _file.BeginTransaction();
            var spans = SentenceText.HighlightSpans(key.SentenceKey, explanation.Highlight, key.WordStart, key.WordLength);
            var sentence = (string)Scalar("SELECT sentence FROM lookup WHERE id = $id", ("$id", Text(lookupId)))!;
            Run("""
                UPDATE lookup SET expression = $expression, dictionary_form = $form, highlight = $highlight,
                                  highlight_spans = $spans, shown_part = $shown, sent_to_anki = 0, changed_at = $now
                 WHERE id = $id
                """,
                ("$id", Text(lookupId)), ("$now", Now()),
                ("$expression", explanation.Expression), ("$form", explanation.DictionaryForm),
                ("$highlight", explanation.Highlight), ("$spans", SentenceText.SpansAsText(spans)),
                ("$shown", SentenceText.ShownPart(sentence, spans, key.WordStart, key.WordLength)));
            AddAnswerRow(lookupId, explanation, call.Company, call.Model, call.Effort);
            AddModelCall(call, lookupId);
            // The reader has just looked this Expression up: it isn't Known any more.
            TakeKnownOff(explanation.DictionaryForm);
            all.Commit();
        }
    }

    /// <summary>
    /// Saves the More a reader opened under a Lookup's answer, with the model call that
    /// paid for it.
    /// </summary>
    public void SaveMore(Guid lookupId, Guid answerId, LabelledAnswer more, ModelCall call)
    {
        lock (_oneAtATime)
        {
            using var all = _file.BeginTransaction();
            Run("""
                INSERT INTO more (id, created_at, changed_at, device_id, lookup_id, answer_id, lines, prompt_version,
                                  company, model, effort)
                VALUES ($id, $now, $now, $device, $lookup, $answer, $lines, $prompt, $company, $model, $effort)
                """,
                ("$id", NewId()), ("$now", Now()), ("$device", _device),
                ("$lookup", Text(lookupId)), ("$answer", Text(answerId)), ("$lines", more.AsText()),
                ("$prompt", MeaningEngineSetup.PromptVersion), ("$company", call.Company), ("$model", call.Model),
                ("$effort", call.Effort));
            AddModelCall(call, lookupId);
            all.Commit();
        }
    }

    /// <summary>
    /// Records a model call that saved nothing: it failed, or its answer was not complete.
    /// </summary>
    /// <param name="lookupId">The saved Lookup the call was made for, when there is one.</param>
    public void RecordModelCall(ModelCall call, Guid? lookupId = null)
    {
        lock (_oneAtATime) AddModelCall(call, lookupId);
    }

    /// <summary>
    /// Stores how long the reader waited for a Lookup's first words and for its whole first
    /// view. Only the first report counts: a later look at the same Lookup is a repeat and
    /// says nothing about the wait. False when there is no such Lookup.
    /// </summary>
    public bool RecordTiming(Guid lookupId, int firstWordsMs, int firstViewMs)
    {
        lock (_oneAtATime)
        {
            Run("""
                UPDATE lookup SET first_words_ms = $firstWords, first_view_ms = $firstView, changed_at = $now
                 WHERE id = $id AND deleted = 0 AND first_words_ms IS NULL
                """, ("$id", Text(lookupId)), ("$firstWords", firstWordsMs), ("$firstView", firstViewMs), ("$now", Now()));
            return Scalar("SELECT 1 FROM lookup WHERE id = $id AND deleted = 0", ("$id", Text(lookupId))) is not null;
        }
    }

    /// <summary>
    /// How the app did in one month (UTC). Lookups are counted by when they were made,
    /// deleted ones too; their rejected answers and Flags go with them. The cost is every
    /// call that ended in the month, whatever came of it.
    /// </summary>
    public MonthFigures FiguresOfMonth(DateOnly firstDay)
    {
        var (from, to) = MonthBounds(firstDay);
        lock (_oneAtATime)
        {
            using var command = Command("""
                SELECT (SELECT COUNT(*) FROM lookup WHERE created_at >= $from AND created_at < $to),
                       (SELECT COUNT(*) FROM answer a JOIN lookup l ON l.id = a.lookup_id
                         WHERE a.rejected = 1 AND l.created_at >= $from AND l.created_at < $to),
                       (SELECT COUNT(*) FROM lookup WHERE flagged = 1 AND created_at >= $from AND created_at < $to),
                       (SELECT COALESCE(SUM(cost_nano_usd), 0) FROM model_call WHERE created_at >= $from AND created_at < $to),
                       (SELECT AVG(first_view_ms) FROM lookup WHERE created_at >= $from AND created_at < $to)
                """, ("$from", from), ("$to", to));
            using var row = command.ExecuteReader();
            row.Read();
            return new(row.GetInt32(0), row.GetInt32(1), row.GetInt32(2), row.GetInt64(3),
                row.IsDBNull(4) ? null : (int)Math.Round(row.GetDouble(4), MidpointRounding.AwayFromZero));
        }
    }

    /// <summary>What every call that ended in one month (UTC) cost, in billionths of a US dollar: the cost of <see cref="FiguresOfMonth"/>.</summary>
    public long CostOfMonth(DateOnly firstDay)
    {
        var (from, to) = MonthBounds(firstDay);
        lock (_oneAtATime)
        {
            return (long)Scalar("SELECT COALESCE(SUM(cost_nano_usd), 0) FROM model_call WHERE created_at >= $from AND created_at < $to",
                ("$from", from), ("$to", to))!;
        }
    }

    /// <summary>
    /// The first moment of a month and of the month after it, written as the times in the file
    /// are: in the Western calendar, whatever Windows is set to.
    /// </summary>
    private static (string From, string To) MonthBounds(DateOnly firstDay) => (
        firstDay.ToString("yyyy-MM-dd'T00:00:00.000Z'", CultureInfo.InvariantCulture),
        firstDay.AddMonths(1).ToString("yyyy-MM-dd'T00:00:00.000Z'", CultureInfo.InvariantCulture));

    /// <summary>A page of the Notebook's list.</summary>
    /// <param name="from">How many Lookups of the list come before the page.</param>
    public NotebookPage List(NotebookQuery query, int from, int pageSize)
    {
        // The order, and the group each row of it is shown under.
        (string Order, Func<NotebookRow, string?> GroupOf) arranged = query.Order switch
        {
            NotebookOrder.BySource => ("""
                MAX(l.created_at) OVER (PARTITION BY COALESCE(s.website, s.id)) DESC, COALESCE(s.website, s.id),
                MAX(l.created_at) OVER (PARTITION BY s.id) DESC, s.id,
                l.created_at DESC, l.rowid DESC
                """, row => Text(row.Source.Id)),
            // The same Expression's Lookups stay together even where two forms come to the same place.
            NotebookOrder.AToZ => ("rtd_a_to_z(l.dictionary_form), rtd_form_key(l.dictionary_form), l.created_at DESC, l.rowid DESC",
                row => FormKey(row.Expression)),
            _ => ("l.created_at DESC, l.rowid DESC", _ => null),
        };
        var (order, groupOf) = arranged;
        // A Known Expression's Lookups leave the main list only: each filter shows all it names,
        // so a poor answer stays easy to find, Known or not.
        var listed = Listed + " AND " + query.Filter switch
        {
            NotebookFilter.Flagged => "l.flagged = 1",
            NotebookFilter.Rejected => "EXISTS (SELECT 1 FROM answer r WHERE r.lookup_id = l.id AND r.rejected = 1 AND r.deleted = 0)",
            NotebookFilter.General => "l.reading_source_id = $general",
            NotebookFilter.Known => IsKnown,
            _ => $"NOT {IsKnown}",
        };
        if (!NotebookSearch.IsEmpty(query.Search))
            listed += " AND rtd_finds($search, l.expression, l.dictionary_form, l.sentence, a.lines)";
        (string, object?)[] values = [("$search", query.Search), ("$general", Text(GeneralId))];
        lock (_oneAtATime)
        {
            var rows = new List<NotebookRow>();
            using (var command = Command($"""
                SELECT {RowColumns}
                  FROM {listed}
                 ORDER BY {order}
                 LIMIT $size OFFSET $from
                """, [.. values, ("$size", pageSize), ("$from", from)]))
            {
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    var row = RowFrom(reader);
                    rows.Add(row with { Group = groupOf(row) });
                }
            }
            return new((int)(long)Scalar($"SELECT COUNT(*) FROM {listed}", values)!, rows);
        }
    }

    /// <summary>
    /// The functions the Notebook's queries use beside SQLite's own. They live in the app,
    /// not in the file: nothing stored in the file needs them. Each is called once for every
    /// Lookup a list looks at, so each does little.
    /// </summary>
    private void AddFunctions()
    {
        _file.CreateFunction<string, string>("rtd_form_key", FormKey, isDeterministic: true);
        _file.CreateFunction<string, string>("rtd_title_key", TitleKey, isDeterministic: true);
        _file.CreateFunction<string, string>("rtd_a_to_z", AToZ, isDeterministic: true);
        _file.CreateFunction<string, string, string, string, string, bool>("rtd_finds", NotebookSearch.Finds, isDeterministic: true);
        _file.CreateFunction<string, bool>("rtd_is_name", lines => ExplanationFrom(lines).IsName, isDeterministic: true);
    }

    /// <summary>
    /// An Expression's dictionary form as the Notebook compares it: without spaces at its
    /// ends, in lower case, with one kind of quote and apostrophe.
    /// </summary>
    internal static string FormKey(string dictionaryForm) => SentenceText.UniformQuotes(dictionaryForm.Trim()).ToLowerInvariant();

    /// <summary>
    /// A book's title as the Notebook compares it, its identity across reading apps: without
    /// spaces at its ends, each run of spaces one, in lower case, with one kind of quote and apostrophe.
    /// </summary>
    internal static string TitleKey(string title) => Spaces().Replace(SentenceText.UniformQuotes(title.Trim()), " ").ToLowerInvariant();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    /// <summary>
    /// An Expression's place from A to Z: its dictionary form in lower case and without
    /// accents, so "déjà vu" comes among the d's.
    /// </summary>
    private static string AToZ(string dictionaryForm)
    {
        var letters = new StringBuilder(dictionaryForm.Length);
        foreach (var c in FormKey(dictionaryForm).Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) letters.Append(c);
        return letters.ToString();
    }

    /// <summary>One Lookup of the Notebook's list in full. Null when the list doesn't have it.</summary>
    public LookupInFull? InFull(Guid lookupId)
    {
        lock (_oneAtATime)
        {
            using var command = Command($"""
                SELECT {RowColumns}, l.explanation_language, {SavedMore}
                  FROM {Listed} AND l.id = $id
                """, ("$id", Text(lookupId)));
            using var row = command.ExecuteReader();
            return row.Read()
                ? new(RowFrom(row), row.GetString(RowColumnCount), ExplanationFrom(row.GetString(5)), MoreFrom(row, RowColumnCount + 1))
                : null;
        }
    }

    /// <summary>
    /// The saved Lookups the Notebook lists, each with the answer it shows ("a") and its
    /// Reading Source ("s"). A Lookup whose answer on show is a name (Another meaning brought
    /// one) is left out: the Notebook holds only Expressions to learn.
    /// </summary>
    private const string Listed = $"""
        lookup l JOIN answer a ON a.id = {AnswerOnShow}
                 JOIN reading_source s ON s.id = l.reading_source_id
         WHERE l.deleted = 0 AND NOT {AnswerIsName}
        """;

    /// <summary>
    /// Whether answer "a" is a name, as <see cref="Explanation.IsName"/> decides. A stored
    /// KIND has no space at its start, so only an answer whose KIND begins "name" (in any
    /// case: LIKE ignores it) is read by the app; the list doesn't read every answer.
    /// </summary>
    private const string AnswerIsName = """
        CASE WHEN char(10) || a.lines LIKE '%' || char(10) || 'KIND: name%' THEN rtd_is_name(a.lines) ELSE 0 END
        """;

    /// <summary>What <see cref="RowFrom"/> reads, in its order.</summary>
    private const string RowColumns = $"""
        l.id, l.dictionary_form, l.sentence, l.shown_part, l.highlight_spans, a.lines,
        s.id, s.name, s.website, l.created_at,
        (SELECT COUNT(*) FROM repeat r WHERE r.lookup_id = l.id AND r.deleted = 0),
        {IsKnown}, l.flagged, l.flag_note, l.reading_app
        """;

    private const int RowColumnCount = 15;

    private static NotebookRow RowFrom(SqliteDataReader row)
    {
        var answer = ExplanationFrom(row.GetString(5));
        var (sentence, bold) = SentenceText.Shown(
            row.GetString(2), row.IsDBNull(3) ? null : row.GetString(3), SentenceText.SpansFromText(row.GetString(4)));
        var source = Guid.Parse(row.GetString(6));
        return new(
            Guid.Parse(row.GetString(0)), row.GetString(1), sentence, bold,
            answer.Line("EQUIVALENTS") is { Length: > 0 } equivalents ? equivalents : answer.Line("MEANING"),
            new(source, row.GetString(7), row.IsDBNull(8) ? null : row.GetString(8), source == GeneralId),
            row.GetString(9), 1 + row.GetInt32(10),
            Known: row.GetBoolean(11), Flagged: row.GetBoolean(12), FlagNote: row.IsDBNull(13) ? null : row.GetString(13),
            ReadingApp: row.GetString(14));
    }

    // What the reader does with saved Lookups in the Notebook. Nothing is ever removed from the
    // file: a deleted Lookup, Reading Source or Known mark keeps its row with the deleted mark,
    // and the cost of a deleted Lookup stays in the ledger.

    /// <summary>
    /// Marks the Expression of this Lookup Known («بلدم»), or takes the mark off. The mark
    /// belongs to the Expression, by its dictionary form, so every Lookup of it leaves the
    /// main list or comes back. False when there is no such Lookup.
    /// </summary>
    public bool SetKnown(Guid lookupId, bool known)
    {
        lock (_oneAtATime)
        {
            if (Scalar("SELECT dictionary_form FROM lookup WHERE id = $id AND deleted = 0", ("$id", Text(lookupId))) is not string form)
                return false;
            if (!known)
            {
                TakeKnownOff(form);
                return true;
            }
            // One row per Expression: a mark taken off before comes back on its own row.
            if (Scalar("SELECT 1 FROM known WHERE dictionary_form = $form AND deleted = 0", ("$form", FormKey(form))) is not null)
                return true;
            if (Scalar("SELECT id FROM known WHERE dictionary_form = $form ORDER BY created_at, rowid LIMIT 1", ("$form", FormKey(form)))
                is string before)
            {
                Run("UPDATE known SET deleted = 0, changed_at = $now WHERE id = $id", ("$id", before), ("$now", Now()));
            }
            else
            {
                Run("""
                    INSERT INTO known (id, created_at, changed_at, device_id, dictionary_form)
                    VALUES ($id, $now, $now, $device, $form)
                    """, ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$form", FormKey(form)));
            }
            return true;
        }
    }

    /// <summary>
    /// Flags this Lookup's answer («جواب خوب نبود») with an optional short note, or takes the
    /// Flag and its note off. False when there is no such Lookup.
    /// </summary>
    public bool SetFlag(Guid lookupId, bool flagged, string? note)
    {
        lock (_oneAtATime)
        {
            Run("""
                UPDATE lookup SET flagged = $flagged, flag_note = $note, changed_at = $now
                 WHERE id = $id AND deleted = 0
                """,
                ("$id", Text(lookupId)), ("$flagged", flagged ? 1 : 0), ("$now", Now()),
                ("$note", flagged && note?.Trim() is { Length: > 0 } written ? written : null));
            return Changes() > 0;
        }
    }

    /// <summary>Deletes these Lookups: they leave every list and are never a repeat again. Gives back how many were deleted.</summary>
    public int Delete(IReadOnlyCollection<Guid> lookupIds)
    {
        lock (_oneAtATime)
        {
            Run("""
                UPDATE lookup SET deleted = 1, changed_at = $now
                 WHERE id IN (SELECT value FROM json_each($ids)) AND deleted = 0
                """, ("$ids", IdsAsJson(lookupIds)), ("$now", Now()));
            return Changes();
        }
    }

    /// <summary>
    /// Deletes a Reading Source with all its Lookups. General itself stays, empty: it is the
    /// Reading Source of every reading app that gives no title. Gives back how many Lookups
    /// were deleted, or null when there is no such Reading Source.
    /// </summary>
    public int? DeleteSource(Guid sourceId)
    {
        lock (_oneAtATime)
        {
            if (Scalar("SELECT 1 FROM reading_source WHERE id = $id AND deleted = 0", ("$id", Text(sourceId))) is null) return null;
            using var all = _file.BeginTransaction();
            Run("""
                UPDATE lookup SET deleted = 1, changed_at = $now WHERE reading_source_id = $id AND deleted = 0
                """, ("$id", Text(sourceId)), ("$now", Now()));
            var deleted = Changes();
            if (sourceId != GeneralId)
                Run("UPDATE reading_source SET deleted = 1, changed_at = $now WHERE id = $id", ("$id", Text(sourceId)), ("$now", Now()));
            all.Commit();
            return deleted;
        }
    }

    /// <summary>
    /// Gives a Reading Source the name the reader chose; later Lookups on its page, or in its
    /// book (by the title it is known by), keep it.
    /// False when there is no such Reading Source, or it is General, whose name the app gives.
    /// </summary>
    public bool RenameSource(Guid sourceId, string name)
    {
        if (sourceId == GeneralId) return false;
        lock (_oneAtATime)
        {
            Run("UPDATE reading_source SET name = $name, changed_at = $now WHERE id = $id AND deleted = 0",
                ("$id", Text(sourceId)), ("$name", name.Trim()), ("$now", Now()));
            return Changes() > 0;
        }
    }

    /// <summary>
    /// Moves these Lookups to another Reading Source. Gives back how many were moved (those
    /// already there are not), or null when there is no such Reading Source or none of the
    /// Lookups is saved.
    /// </summary>
    public int? Move(IReadOnlyCollection<Guid> lookupIds, Guid sourceId)
    {
        lock (_oneAtATime)
        {
            if (Scalar("SELECT 1 FROM reading_source WHERE id = $id AND deleted = 0", ("$id", Text(sourceId))) is null
                || !AnySaved(lookupIds))
                return null;
            return MoveTo(lookupIds, Text(sourceId));
        }
    }

    /// <summary>
    /// Moves these Lookups to a new Reading Source with the name the reader gave it, such as
    /// a book read in an app that gives no title. It is a book's Reading Source: a later Lookup
    /// in a book of that title joins it. When a Reading Source already holds that title, the
    /// Lookups go to it instead (one deleted comes back), as to any Reading Source there is, and
    /// no second one is made. Gives back the Reading Source's id and how many Lookups were moved
    /// to it (those already there are not); null when none of the Lookups is saved, or none was
    /// moved to a new Reading Source, which is then not made.
    /// </summary>
    public (Guid? SourceId, int Moved) MoveToNewSource(IReadOnlyCollection<Guid> lookupIds, string name)
    {
        name = name.Trim();
        lock (_oneAtATime)
        {
            using var all = _file.BeginTransaction();
            if (Scalar("SELECT id FROM reading_source WHERE title_key = $key", ("$key", TitleKey(name))) is string held)
            {
                if (!AnySaved(lookupIds)) return (null, 0);
                Run("UPDATE reading_source SET deleted = 0, name = $name, changed_at = $now WHERE id = $id AND deleted = 1",
                    ("$id", held), ("$name", name), ("$now", Now()));
                var movedThere = MoveTo(lookupIds, held);
                all.Commit();
                return (Guid.Parse(held), movedThere);
            }
            var id = NewId();
            // Not a web page: it has no address, and no website.
            Run("""
                INSERT INTO reading_source (id, created_at, changed_at, device_id, name, title_key)
                VALUES ($id, $now, $now, $device, $name, $key)
                """, ("$id", id), ("$now", Now()), ("$device", _device), ("$name", name), ("$key", TitleKey(name)));
            var moved = MoveTo(lookupIds, id);
            if (moved == 0) return (null, 0);   // the transaction ends unfinished, and nothing stays
            all.Commit();
            return (Guid.Parse(id), moved);
        }
    }

    /// <summary>Whether any of these Lookups is saved and not deleted.</summary>
    private bool AnySaved(IReadOnlyCollection<Guid> lookupIds) =>
        Scalar("SELECT 1 FROM lookup WHERE id IN (SELECT value FROM json_each($ids)) AND deleted = 0", ("$ids", IdsAsJson(lookupIds))) is not null;

    private int MoveTo(IReadOnlyCollection<Guid> lookupIds, string sourceId)
    {
        Run("""
            UPDATE lookup SET reading_source_id = $source, changed_at = $now
             WHERE id IN (SELECT value FROM json_each($ids)) AND deleted = 0 AND reading_source_id <> $source
            """, ("$ids", IdsAsJson(lookupIds)), ("$source", sourceId), ("$now", Now()));
        return Changes();
    }

    /// <summary>
    /// The Reading Sources Lookups can be moved to: those that hold a Lookup the Notebook
    /// lists, with how many, the one read last first; and General, which is always there, last.
    /// </summary>
    public IReadOnlyList<SourceWithCount> Sources()
    {
        lock (_oneAtATime)
        {
            using var command = Command($"""
                SELECT s.id, s.name, s.website, COUNT(listed.id) AS lookups
                  FROM reading_source s
                       LEFT JOIN (SELECT l.id, l.reading_source_id, l.created_at FROM {Listed}) listed
                              ON listed.reading_source_id = s.id
                 WHERE s.deleted = 0
                 GROUP BY s.id
                HAVING lookups > 0 OR s.id = $general
                 ORDER BY s.id = $general, MAX(listed.created_at) DESC, s.rowid DESC
                """, ("$general", Text(GeneralId)));
            using var rows = command.ExecuteReader();
            var sources = new List<SourceWithCount>();
            while (rows.Read())
            {
                var id = Guid.Parse(rows.GetString(0));
                sources.Add(new(new(id, rows.GetString(1), rows.IsDBNull(2) ? null : rows.GetString(2), id == GeneralId), rows.GetInt32(3)));
            }
            return sources;
        }
    }

    /// <summary>Ids as a JSON list, which a query reads with json_each: one value, however many ids.</summary>
    private static string IdsAsJson(IEnumerable<Guid> ids) => $"[{string.Join(",", ids.Select(id => $"\"{Text(id)}\""))}]";

    /// <summary>How many rows the last change changed.</summary>
    private int Changes() => (int)(long)Scalar("SELECT changes()")!;

    /// <summary>This device's value of a setting, or null when it was never set.</summary>
    public string? Setting(string name)
    {
        lock (_oneAtATime)
        {
            return (string?)Scalar(
                "SELECT value FROM setting WHERE device_id = $device AND name = $name AND deleted = 0",
                ("$device", _device), ("$name", name));
        }
    }

    /// <summary>Sets a setting of this device, in place of its value before.</summary>
    public void SaveSetting(string name, string value)
    {
        lock (_oneAtATime)
        {
            Run("""
                INSERT INTO setting (id, created_at, changed_at, device_id, name, value)
                VALUES ($id, $now, $now, $device, $name, $value)
                ON CONFLICT (device_id, name) DO UPDATE SET value = excluded.value, changed_at = excluded.changed_at, deleted = 0
                """, ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$name", name), ("$value", value));
        }
    }

    /// <summary>Forgets a setting of this device: it reads as never set, and its row is marked deleted.</summary>
    public void ForgetSetting(string name)
    {
        lock (_oneAtATime)
        {
            Run("UPDATE setting SET deleted = 1, changed_at = $now WHERE device_id = $device AND name = $name AND deleted = 0",
                ("$now", Now()), ("$device", _device), ("$name", name));
        }
    }

    /// <summary>The websites the reader turned the dictionary off on, A to Z.</summary>
    public IReadOnlyList<string> SitesOff()
    {
        lock (_oneAtATime)
        {
            using var command = Command("SELECT DISTINCT site FROM site_off WHERE deleted = 0 ORDER BY site");
            using var rows = command.ExecuteReader();
            var sites = new List<string>();
            while (rows.Read()) sites.Add(rows.GetString(0));
            return sites;
        }
    }

    /// <summary>
    /// Turns the dictionary off on a website, as <see cref="RealtimeDictionary.SitesOff.SiteOf"/>
    /// gives it. False when it was off already.
    /// </summary>
    public bool TurnSiteOff(string site)
    {
        lock (_oneAtATime)
        {
            if (Scalar("SELECT 1 FROM site_off WHERE site = $site AND deleted = 0", ("$site", site)) is not null) return false;
            // One row per website: a site turned back on before is turned off again on its own row.
            if (Scalar("SELECT id FROM site_off WHERE site = $site ORDER BY created_at, rowid LIMIT 1", ("$site", site)) is string before)
            {
                Run("UPDATE site_off SET deleted = 0, changed_at = $now WHERE id = $id", ("$id", before), ("$now", Now()));
            }
            else
            {
                Run("""
                    INSERT INTO site_off (id, created_at, changed_at, device_id, site)
                    VALUES ($id, $now, $now, $device, $site)
                    """, ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$site", site));
            }
            return true;
        }
    }

    /// <summary>Turns the dictionary back on on a website. False when it wasn't off.</summary>
    public bool TurnSiteOn(string site)
    {
        lock (_oneAtATime)
        {
            Run("UPDATE site_off SET deleted = 1, changed_at = $now WHERE site = $site AND deleted = 0", ("$site", site), ("$now", Now()));
            return Changes() > 0;
        }
    }

    public void Dispose() => _file.Dispose();

    /// <summary>
    /// The saved Lookup of this sentence that has the same Expression: the same dictionary
    /// form, standing in the same place. The same word twice in one sentence ("She can open
    /// the can") is two Expressions.
    /// </summary>
    private Guid? SavedWithSameExpression(NewLookup lookup, IReadOnlyList<(int Start, int Length)> spans)
    {
        using var command = Command("""
            SELECT id, dictionary_form, highlight_spans FROM lookup
             WHERE sentence_key = $sentence AND explanation_language = $language AND deleted = 0
             ORDER BY created_at DESC, rowid DESC
            """, ("$sentence", lookup.Key.SentenceKey), ("$language", lookup.Key.ExplanationLanguage));
        using var rows = command.ExecuteReader();
        var form = FormKey(lookup.Explanation.DictionaryForm);
        while (rows.Read())
        {
            if (FormKey(rows.GetString(1)) == form && SentenceText.Overlap(SentenceText.SpansFromText(rows.GetString(2)), spans))
                return Guid.Parse(rows.GetString(0));
        }
        return null;
    }

    private Guid AddLookup(NewLookup lookup, IReadOnlyList<(int Start, int Length)> spans, ModelCall call)
    {
        var id = Guid.CreateVersion7(_clock.GetUtcNow());
        var explanation = lookup.Explanation;
        Run("""
            INSERT INTO lookup (id, created_at, changed_at, device_id, reading_source_id, reading_app, started_by,
                                explanation_language, pointed_word, pointed_word_start, expression, dictionary_form,
                                highlight, highlight_spans, sentence, sentence_key, sent_text, shown_part)
            VALUES ($id, $now, $now, $device, $source, $app, $startedBy,
                    $language, $word, $wordStart, $expression, $form,
                    $highlight, $spans, $sentence, $sentenceKey, $sentText, $shown)
            """,
            ("$id", Text(id)), ("$now", Now()), ("$device", _device),
            ("$source", ReadingSourceFor(lookup)), ("$app", lookup.ReadingApp), ("$startedBy", lookup.StartedBy),
            ("$language", lookup.Key.ExplanationLanguage), ("$word", lookup.PointedWord), ("$wordStart", lookup.Key.WordStart),
            ("$expression", explanation.Expression), ("$form", explanation.DictionaryForm),
            ("$highlight", explanation.Highlight), ("$spans", SentenceText.SpansAsText(spans)),
            ("$sentence", lookup.Sentence), ("$sentenceKey", lookup.Key.SentenceKey), ("$sentText", lookup.SentText),
            ("$shown", SentenceText.ShownPart(lookup.Sentence, spans, lookup.Key.WordStart, lookup.Key.WordLength)));
        foreach (var rejected in lookup.RejectedBefore)
            AddAnswerRow(id, rejected.Explanation, rejected.Company, rejected.Model, rejected.Effort, isRejected: true);
        AddAnswerRow(id, explanation, call.Company, call.Model, call.Effort);
        // A new Lookup of a Known Expression: the reader has forgotten it, and it comes back.
        TakeKnownOff(explanation.DictionaryForm);
        return id;
    }

    /// <summary>Adds an answer after those the Lookup already has.</summary>
    private void AddAnswerRow(
        Guid lookupId, Explanation explanation, string company, string model, string effort, bool isRejected = false) => Run("""
        INSERT INTO answer (id, created_at, changed_at, device_id, lookup_id, position, lines, prompt_version,
                            company, model, effort, rejected)
        VALUES ($id, $now, $now, $device, $lookup,
                (SELECT COALESCE(MAX(position), 0) + 1 FROM answer WHERE lookup_id = $lookup),
                $lines, $prompt, $company, $model, $effort, $rejected)
        """,
        ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$lookup", Text(lookupId)),
        ("$lines", explanation.AsText()), ("$prompt", MeaningEngineSetup.PromptVersion),
        ("$company", company), ("$model", model), ("$effort", effort), ("$rejected", isRejected ? 1 : 0));

    /// <summary>
    /// The id of the Lookup's Reading Source: its web page's, its book's, or General when its
    /// reading app gave no title.
    /// </summary>
    private string ReadingSourceFor(NewLookup lookup)
    {
        if (lookup.PageAddress is not null) return PageSourceFor(lookup);
        return lookup.BookTitle is { Length: > 0 } title ? BookSourceFor(title) : Text(GeneralId);
    }

    /// <summary>
    /// The id of the book's Reading Source, by its title, made now when this is the first
    /// Lookup in a book of that title, in whichever reading app. A book whose Reading Source the
    /// reader deleted gets it back, under the title, holding only the Lookups made from now on;
    /// one the reader renamed keeps its name.
    /// </summary>
    private string BookSourceFor(string title)
    {
        (string, object?)[] book = [("$id", NewId()), ("$now", Now()), ("$device", _device), ("$name", title), ("$key", TitleKey(title))];
        // Not a web page: it has no address, and no website.
        Run("""
            INSERT OR IGNORE INTO reading_source (id, created_at, changed_at, device_id, name, title_key)
            VALUES ($id, $now, $now, $device, $name, $key)
            """, book);
        Run("UPDATE reading_source SET deleted = 0, name = $name, changed_at = $now WHERE title_key = $key AND deleted = 1", book);
        return (string)Scalar("SELECT id FROM reading_source WHERE title_key = $key", book)!;
    }

    /// <summary>
    /// The id of the page's Reading Source, made now when this is the first Lookup on the
    /// page. A page whose Reading Source the reader deleted gets it back, under the page's
    /// name, holding only the Lookups made from now on.
    /// </summary>
    private string PageSourceFor(NewLookup lookup)
    {
        (string, object?)[] page =
        [
            ("$id", NewId()), ("$now", Now()), ("$device", _device),
            // A page without a title is named by its address.
            ("$name", lookup.PageTitle is { Length: > 0 } title ? title : lookup.PageAddress),
            ("$website", lookup.Website), ("$address", lookup.PageAddress),
        ];
        Run("""
            INSERT OR IGNORE INTO reading_source (id, created_at, changed_at, device_id, name, website, address)
            VALUES ($id, $now, $now, $device, $name, $website, $address)
            """, page);
        Run("""
            UPDATE reading_source SET deleted = 0, name = $name, website = $website, changed_at = $now
             WHERE address = $address AND deleted = 1
            """, page);
        return (string)Scalar("SELECT id FROM reading_source WHERE address = $address", ("$address", lookup.PageAddress))!;
    }

    /// <summary>Counts one more look at a saved Lookup, and takes the Known mark off its Expression.</summary>
    private void AddRepeat(Guid lookupId, string pointedWord, int pointedWordStart)
    {
        Run("""
            INSERT INTO repeat (id, created_at, changed_at, device_id, lookup_id, pointed_word, pointed_word_start)
            VALUES ($id, $now, $now, $device, $lookup, $word, $wordStart)
            """,
            ("$id", NewId()), ("$now", Now()), ("$device", _device),
            ("$lookup", Text(lookupId)), ("$word", pointedWord), ("$wordStart", pointedWordStart));
        if (Scalar("SELECT dictionary_form FROM lookup WHERE id = $id", ("$id", Text(lookupId))) is string form) TakeKnownOff(form);
    }

    /// <summary>Takes the Known mark off an Expression: its rows are kept, with the deleted mark.</summary>
    private void TakeKnownOff(string dictionaryForm) => Run("""
        UPDATE known SET deleted = 1, changed_at = $now WHERE dictionary_form = $form AND deleted = 0
        """, ("$form", FormKey(dictionaryForm)), ("$now", Now()));

    private void AddModelCall(ModelCall call, Guid? lookupId) => Run("""
        INSERT INTO model_call (id, created_at, changed_at, device_id, operation, company, model, effort,
                                input_tokens, cache_write_5m_tokens, cache_write_1h_tokens, cache_read_tokens, output_tokens,
                                cost_nano_usd, first_words_ms, total_ms, outcome, lookup_id)
        VALUES ($id, $now, $now, $device, $operation, $company, $model, $effort,
                $input, $write5m, $write1h, $read, $output,
                $cost, $firstWords, $total, $outcome, $lookup)
        """,
        ("$id", NewId()), ("$now", Now()), ("$device", _device),
        ("$operation", call.Operation), ("$company", call.Company), ("$model", call.Model), ("$effort", call.Effort),
        ("$input", call.Tokens.Input), ("$write5m", call.Tokens.CacheWrite5m), ("$write1h", call.Tokens.CacheWrite1h),
        ("$read", call.Tokens.CacheRead), ("$output", call.Tokens.Output),
        ("$cost", call.CostNanoUsd), ("$firstWords", call.FirstWordsMs), ("$total", call.TotalMs),
        ("$outcome", call.Outcome), ("$lookup", lookupId is { } id ? Text(id) : null));

    /// <summary>A new id that begins with the time now, so ids sort by when they were made.</summary>
    private string NewId() => Text(Guid.CreateVersion7(_clock.GetUtcNow()));

    private static string Text(Guid id) => id.ToString("D");

    /// <summary>The time now in UTC, written so that text order is time order.</summary>
    private string Now() => _clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private SqliteCommand Command(string sql, params (string Name, object? Value)[] values)
    {
        var command = _file.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    private void Run(string sql, params (string Name, object? Value)[] values)
    {
        using var command = Command(sql, values);
        command.ExecuteNonQuery();
    }

    private object? Scalar(string sql, params (string Name, object? Value)[] values)
    {
        using var command = Command(sql, values);
        return command.ExecuteScalar() is { } value and not DBNull ? value : null;
    }
}
