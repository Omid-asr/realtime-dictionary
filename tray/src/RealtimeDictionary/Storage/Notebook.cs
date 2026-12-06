using System.Globalization;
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

    /// <summary>The page's address, as <see cref="ReadingSourceAddress.Of"/> gives it.</summary>
    public required string PageAddress { get; init; }

    public required string PageTitle { get; init; }
    public required string Website { get; init; }
    public required string ReadingApp { get; init; }
    public required string StartedBy { get; init; }

    /// <summary>The answers the reader rejected before this one, the first one first; saved before it, marked rejected.</summary>
    public IReadOnlyList<RejectedAnswer> RejectedBefore { get; init; } = [];
}

/// <summary>An answer the reader rejected, with the model that wrote it.</summary>
public sealed record RejectedAnswer(Explanation Explanation, string Model, string Effort);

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

/// <summary>
/// The Notebook: one SQLite file in the app's data folder, opened only by the tray app.
/// It holds the saved Lookups with their answers and any More, the Reading Sources, the
/// repeats, the cost ledger and the app's settings. It is also the cache: a repeat is answered from here.
///
/// Every record is made ready for syncing with the phone later: its id is made on this
/// device and begins with the time (UUIDv7), it carries its created and changed times,
/// its device, a deleted mark and an owner that stays empty until there are accounts.
/// Things that are counted (repeats, model calls, answers) are rows that are added,
/// never numbers that are changed.
/// </summary>
public sealed class Notebook : IDisposable
{
    public const string FileName = "notebook.db";

    /// <summary>
    /// General, the Reading Source for Lookups whose reading app gives no title. Its id is
    /// the same on every device, so each device's General is one record once they sync.
    /// </summary>
    public static readonly Guid GeneralId = new("00000000-0000-7000-8000-000000000001");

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
        using (var setUp = _file.BeginTransaction())
        {
            // A file is brought up to date one version at a time; nothing already in it changes.
            if ((long)Scalar("PRAGMA user_version")! == 0) Run(Schema);
            if ((long)Scalar("PRAGMA user_version")! == 1) Run(MoreTable);
            if ((long)Scalar("PRAGMA user_version")! == 2) Run(ShownPartColumn);
            if ((long)Scalar("PRAGMA user_version")! == 3) Run(SettingTable);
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

    /// <summary>Counts one more look at a saved Lookup.</summary>
    public void RecordRepeat(Guid lookupId, string pointedWord, int pointedWordStart)
    {
        lock (_oneAtATime) AddRepeat(lookupId, pointedWord, pointedWordStart);
    }

    /// <summary>
    /// Saves a Lookup with its answer and the model call that paid for it, and gives back
    /// the Lookup's id. When the Expression is already saved for this sentence, nothing new
    /// is saved: it counts as a repeat of that Lookup, and that Lookup's id comes back. The
    /// call's cost is recorded either way.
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
    /// names its Expression and where that is in the sentence.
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
                                  highlight_spans = $spans, shown_part = $shown, changed_at = $now
                 WHERE id = $id
                """,
                ("$id", Text(lookupId)), ("$now", Now()),
                ("$expression", explanation.Expression), ("$form", explanation.DictionaryForm),
                ("$highlight", explanation.Highlight), ("$spans", SentenceText.SpansAsText(spans)),
                ("$shown", SentenceText.ShownPart(sentence, spans, key.WordStart, key.WordLength)));
            AddAnswerRow(lookupId, explanation, call.Model, call.Effort);
            AddModelCall(call, lookupId);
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
                INSERT INTO more (id, created_at, changed_at, device_id, lookup_id, answer_id, lines, prompt_version, model, effort)
                VALUES ($id, $now, $now, $device, $lookup, $answer, $lines, $prompt, $model, $effort)
                """,
                ("$id", NewId()), ("$now", Now()), ("$device", _device),
                ("$lookup", Text(lookupId)), ("$answer", Text(answerId)), ("$lines", more.AsText()),
                ("$prompt", MeaningEngineSetup.PromptVersion), ("$model", call.Model), ("$effort", call.Effort));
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
        // Written as the times in the file are: in the Western calendar, whatever Windows is set to.
        var from = firstDay.ToString("yyyy-MM-dd'T00:00:00.000Z'", CultureInfo.InvariantCulture);
        var to = firstDay.AddMonths(1).ToString("yyyy-MM-dd'T00:00:00.000Z'", CultureInfo.InvariantCulture);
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

        static string FormKey(string dictionaryForm) => SentenceText.UniformQuotes(dictionaryForm.Trim()).ToLowerInvariant();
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
            AddAnswerRow(id, rejected.Explanation, rejected.Model, rejected.Effort, isRejected: true);
        AddAnswerRow(id, explanation, call.Model, call.Effort);
        return id;
    }

    /// <summary>Adds an answer after those the Lookup already has.</summary>
    private void AddAnswerRow(Guid lookupId, Explanation explanation, string model, string effort, bool isRejected = false) => Run("""
        INSERT INTO answer (id, created_at, changed_at, device_id, lookup_id, position, lines, prompt_version, model, effort, rejected)
        VALUES ($id, $now, $now, $device, $lookup,
                (SELECT COALESCE(MAX(position), 0) + 1 FROM answer WHERE lookup_id = $lookup),
                $lines, $prompt, $model, $effort, $rejected)
        """,
        ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$lookup", Text(lookupId)),
        ("$lines", explanation.AsText()), ("$prompt", MeaningEngineSetup.PromptVersion),
        ("$model", model), ("$effort", effort), ("$rejected", isRejected ? 1 : 0));

    /// <summary>The id of the page's Reading Source, made now when this is the first Lookup on the page.</summary>
    private string ReadingSourceFor(NewLookup lookup)
    {
        Run("""
            INSERT OR IGNORE INTO reading_source (id, created_at, changed_at, device_id, name, website, address)
            VALUES ($id, $now, $now, $device, $name, $website, $address)
            """,
            ("$id", NewId()), ("$now", Now()), ("$device", _device),
            // A page without a title is named by its address.
            ("$name", lookup.PageTitle is { Length: > 0 } title ? title : lookup.PageAddress),
            ("$website", lookup.Website), ("$address", lookup.PageAddress));
        return (string)Scalar("SELECT id FROM reading_source WHERE address = $address", ("$address", lookup.PageAddress))!;
    }

    private void AddRepeat(Guid lookupId, string pointedWord, int pointedWordStart) => Run("""
        INSERT INTO repeat (id, created_at, changed_at, device_id, lookup_id, pointed_word, pointed_word_start)
        VALUES ($id, $now, $now, $device, $lookup, $word, $wordStart)
        """,
        ("$id", NewId()), ("$now", Now()), ("$device", _device),
        ("$lookup", Text(lookupId)), ("$word", pointedWord), ("$wordStart", pointedWordStart));

    private void AddModelCall(ModelCall call, Guid? lookupId) => Run("""
        INSERT INTO model_call (id, created_at, changed_at, device_id, operation, model, effort,
                                input_tokens, cache_write_5m_tokens, cache_write_1h_tokens, cache_read_tokens, output_tokens,
                                cost_nano_usd, first_words_ms, total_ms, outcome, lookup_id)
        VALUES ($id, $now, $now, $device, $operation, $model, $effort,
                $input, $write5m, $write1h, $read, $output,
                $cost, $firstWords, $total, $outcome, $lookup)
        """,
        ("$id", NewId()), ("$now", Now()), ("$device", _device),
        ("$operation", call.Operation), ("$model", call.Model), ("$effort", call.Effort),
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
