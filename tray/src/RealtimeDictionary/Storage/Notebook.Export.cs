using Microsoft.Data.Sqlite;
using RealtimeDictionary.MeaningEngine;

namespace RealtimeDictionary.Storage;

/// <summary>A saved Lookup as its Anki card shows it: its row as the Notebook lists it, and the answer on show.</summary>
public sealed record AnkiCard(NotebookRow Row, Explanation Answer);

/// <summary>Everything the Notebook holds for the reader, for the full backup. What was deleted is left out.</summary>
public sealed record NotebookBackup(
    IReadOnlyList<BackupLookup> Lookups, IReadOnlyList<BackupAnswer> Answers,
    IReadOnlyList<BackupSource> Sources, IReadOnlyList<BackupKnown> Known);

/// <summary>A saved Lookup in the backup, with the lines of the answer it shows.</summary>
/// <param name="CreatedAt">When it was made, in UTC, as the file has it.</param>
/// <param name="Expression">The Expression as in the sentence.</param>
/// <param name="StartedBy">What started it: "ctrl-click", "double-click" or "dictionary-mode".</param>
/// <param name="Seen">How many times the reader saw it: once, and once more for each repeat.</param>
/// <param name="CostNanoUsd">What its model calls cost (its answers and its More), in billionths of a US dollar.</param>
/// <param name="AnswerOnShow">The labelled lines of the answer the panel shows.</param>
public sealed record BackupLookup(
    Guid Id, string CreatedAt, string Expression, string DictionaryForm, string PointedWord, string Highlight,
    string Sentence, string? ShownPart, string SentText, Guid SourceId, string SourceName, string? Website,
    string ReadingApp, string StartedBy, string ExplanationLanguage, bool Known, bool Flagged, string? FlagNote,
    bool SentToAnki, int Seen, int? FirstWordsMs, int? FirstViewMs, long CostNanoUsd, string AnswerOnShow);

/// <summary>One answer a Lookup got, in the backup, with the More opened under it.</summary>
/// <param name="Position">1 for the Lookup's first answer.</param>
/// <param name="OnShow">Whether it is the answer the Lookup shows.</param>
/// <param name="Lines">The labelled lines as the model wrote them, one "LABEL: text" per line.</param>
public sealed record BackupAnswer(
    Guid LookupId, int Position, string CreatedAt, bool OnShow, bool Rejected, string Lines, string? More,
    string Company, string Model, string Effort, string PromptVersion);

/// <summary>A Reading Source in the backup, with how many saved Lookups it holds.</summary>
/// <param name="Address">A web page's address, without the part after "#" and tracking parameters; none for General or a source the reader named.</param>
public sealed record BackupSource(Guid Id, string Name, string? Website, string? Address, bool General, string CreatedAt, int Lookups);

/// <summary>An Expression marked Known, by its dictionary form as the Notebook compares it, and when it was marked.</summary>
public sealed record BackupKnown(string DictionaryForm, string MarkedAt);

// What the reader takes out of the Notebook: the Anki file and the full backup.
public sealed partial class Notebook
{
    /// <summary>
    /// The Lookups to send to Anki, the oldest first: those the Notebook lists that weren't sent
    /// before, with an answer the reader didn't reject. A Known Expression's Lookups wait: the
    /// reader knows it; they go once the mark is off and they aren't sent yet.
    /// </summary>
    public IReadOnlyList<AnkiCard> ForAnki()
    {
        lock (_oneAtATime)
        {
            return Read($"""
                SELECT {RowColumns}
                  FROM {Listed} AND l.sent_to_anki = 0 AND a.rejected = 0 AND NOT {IsKnown}
                 ORDER BY l.created_at, l.rowid
                """, rows => new AnkiCard(RowFrom(rows), ExplanationFrom(rows.GetString(5))));
        }
    }

    /// <summary>Marks these Lookups as sent to Anki, so the next file leaves them out.</summary>
    public void MarkSentToAnki(IReadOnlyCollection<Guid> lookupIds)
    {
        lock (_oneAtATime)
        {
            Run("""
                UPDATE lookup SET sent_to_anki = 1, changed_at = $now
                 WHERE id IN (SELECT value FROM json_each($ids)) AND sent_to_anki = 0
                """, ("$ids", IdsAsJson(lookupIds)), ("$now", Now()));
        }
    }

    /// <summary>Everything for the full backup, read at one moment. Nothing deleted is in it.</summary>
    public NotebookBackup Backup()
    {
        lock (_oneAtATime)
        {
            using var oneMoment = _file.BeginTransaction();
            return new(
                Read($"""
                    SELECT l.id, l.created_at, l.expression, l.dictionary_form, l.pointed_word, l.highlight,
                           l.sentence, l.shown_part, l.sent_text, s.id, s.name, s.website,
                           l.reading_app, l.started_by, l.explanation_language, {IsKnown}, l.flagged, l.flag_note,
                           l.sent_to_anki, 1 + (SELECT COUNT(*) FROM repeat r WHERE r.lookup_id = l.id AND r.deleted = 0),
                           l.first_words_ms, l.first_view_ms, COALESCE(paid.cost, 0),
                           COALESCE((SELECT a.lines FROM answer a WHERE a.id = {AnswerOnShow}), '')
                      FROM lookup l JOIN reading_source s ON s.id = l.reading_source_id
                      LEFT JOIN (SELECT lookup_id, SUM(cost_nano_usd) AS cost FROM model_call
                                  WHERE lookup_id IS NOT NULL GROUP BY lookup_id) paid ON paid.lookup_id = l.id
                     WHERE l.deleted = 0
                     ORDER BY l.created_at, l.rowid
                    """, row => new BackupLookup(
                    Guid.Parse(row.GetString(0)), row.GetString(1), row.GetString(2), row.GetString(3), row.GetString(4),
                    row.GetString(5), row.GetString(6), TextOrNull(row, 7), row.GetString(8), Guid.Parse(row.GetString(9)),
                    row.GetString(10), TextOrNull(row, 11), row.GetString(12), row.GetString(13), row.GetString(14),
                    row.GetBoolean(15), row.GetBoolean(16), TextOrNull(row, 17), row.GetBoolean(18), row.GetInt32(19),
                    NumberOrNull(row, 20), NumberOrNull(row, 21), row.GetInt64(22), row.GetString(23))),
                Read($"""
                    SELECT a.lookup_id, a.position, a.created_at, a.id = {AnswerOnShow}, a.rejected, a.lines, {SavedMore},
                           a.company, a.model, a.effort, a.prompt_version
                      FROM answer a JOIN lookup l ON l.id = a.lookup_id
                     WHERE a.deleted = 0 AND l.deleted = 0
                     ORDER BY l.created_at, l.rowid, a.position
                    """, row => new BackupAnswer(
                    Guid.Parse(row.GetString(0)), row.GetInt32(1), row.GetString(2), row.GetBoolean(3), row.GetBoolean(4),
                    row.GetString(5), TextOrNull(row, 6), row.GetString(7), row.GetString(8), row.GetString(9),
                    row.GetString(10))),
                Read("""
                    SELECT s.id, s.name, s.website, s.address, s.created_at,
                           (SELECT COUNT(*) FROM lookup l WHERE l.reading_source_id = s.id AND l.deleted = 0)
                      FROM reading_source s
                     WHERE s.deleted = 0
                     ORDER BY s.id <> $general, s.created_at, s.rowid
                    """, row => new BackupSource(
                    Guid.Parse(row.GetString(0)), row.GetString(1), TextOrNull(row, 2), TextOrNull(row, 3),
                    Guid.Parse(row.GetString(0)) == GeneralId, row.GetString(4), row.GetInt32(5)),
                    ("$general", Text(GeneralId))),
                Read("""
                    SELECT dictionary_form, changed_at FROM known WHERE deleted = 0 ORDER BY dictionary_form
                    """, row => new BackupKnown(row.GetString(0), row.GetString(1))));
        }
    }

    private List<T> Read<T>(string sql, Func<SqliteDataReader, T> made, params (string Name, object? Value)[] values)
    {
        using var command = Command(sql, values);
        using var rows = command.ExecuteReader();
        var all = new List<T>();
        while (rows.Read()) all.Add(made(rows));
        return all;
    }

    private static string? TextOrNull(SqliteDataReader row, int column) => row.IsDBNull(column) ? null : row.GetString(column);

    private static int? NumberOrNull(SqliteDataReader row, int column) => row.IsDBNull(column) ? null : row.GetInt32(column);
}
