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
}

/// <summary>
/// The Notebook: one SQLite file in the app's data folder, opened only by the tray app.
/// It holds the saved Lookups with their answers, the Reading Sources, the repeats and
/// the cost ledger. It is also the cache: a repeat is answered from here.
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
            if ((long)Scalar("PRAGMA user_version")! == 0) Run(Schema);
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
    /// one of its HIGHLIGHT words or was answered with it before. Null when there is none.
    /// </summary>
    public (Guid LookupId, Explanation Explanation, IReadOnlyList<(int Start, int Length)> Spans)? FindSaved(LookupKey key)
    {
        lock (_oneAtATime)
        {
            using var command = Command("""
                SELECT l.id, l.highlight_spans,
                       (SELECT a.lines FROM answer a
                         WHERE a.lookup_id = l.id AND a.rejected = 0 AND a.deleted = 0
                         ORDER BY a.position DESC LIMIT 1),
                       EXISTS (SELECT 1 FROM repeat r
                                WHERE r.lookup_id = l.id AND r.pointed_word_start = $start AND r.deleted = 0)
                  FROM lookup l
                 WHERE l.sentence_key = $sentence AND l.explanation_language = $language AND l.deleted = 0
                 ORDER BY l.created_at DESC, l.rowid DESC
                """, ("$sentence", key.SentenceKey), ("$language", key.ExplanationLanguage), ("$start", key.WordStart));
            using var rows = command.ExecuteReader();
            while (rows.Read())
            {
                if (rows.IsDBNull(2)) continue;   // every answer it got was rejected
                var pointedBefore = rows.GetBoolean(3);
                var spans = SentenceText.SpansFromText(rows.GetString(1));
                var onHighlight = SentenceText.Overlap(spans, [(key.WordStart, key.WordLength)]);
                if (onHighlight || pointedBefore) return (Guid.Parse(rows.GetString(0)), Explanation.FromText(rows.GetString(2)), spans);
            }
            return null;
        }
    }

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

    /// <summary>Records a model call that saved no Lookup: it failed, or its answer was no Explanation.</summary>
    public void RecordModelCall(ModelCall call)
    {
        lock (_oneAtATime) AddModelCall(call, lookupId: null);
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
                                highlight, highlight_spans, sentence, sentence_key, sent_text)
            VALUES ($id, $now, $now, $device, $source, $app, $startedBy,
                    $language, $word, $wordStart, $expression, $form,
                    $highlight, $spans, $sentence, $sentenceKey, $sentText)
            """,
            ("$id", Text(id)), ("$now", Now()), ("$device", _device),
            ("$source", ReadingSourceFor(lookup)), ("$app", lookup.ReadingApp), ("$startedBy", lookup.StartedBy),
            ("$language", lookup.Key.ExplanationLanguage), ("$word", lookup.PointedWord), ("$wordStart", lookup.Key.WordStart),
            ("$expression", explanation.Expression), ("$form", explanation.DictionaryForm),
            ("$highlight", explanation.Highlight), ("$spans", SentenceText.SpansAsText(spans)),
            ("$sentence", lookup.Sentence), ("$sentenceKey", lookup.Key.SentenceKey), ("$sentText", lookup.SentText));
        Run("""
            INSERT INTO answer (id, created_at, changed_at, device_id, lookup_id, position, lines, prompt_version, model, effort)
            VALUES ($id, $now, $now, $device, $lookup, 1, $lines, $prompt, $model, $effort)
            """,
            ("$id", NewId()), ("$now", Now()), ("$device", _device), ("$lookup", Text(id)),
            ("$lines", explanation.AsText()), ("$prompt", MeaningEngineSetup.PromptVersion),
            ("$model", call.Model), ("$effort", call.Effort));
        return id;
    }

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
