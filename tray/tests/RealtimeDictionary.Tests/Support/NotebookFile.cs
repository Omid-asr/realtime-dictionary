using Microsoft.Data.Sqlite;

namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// Reads the Notebook's file as it is on disk while the tray app runs. The file's
/// tables and columns are a lasting format (syncing and the backup read them later),
/// so the tests check what was saved here.
/// </summary>
public sealed class NotebookFile(string dataFolder)
{
    public string Path { get; } = System.IO.Path.Combine(dataFolder, "notebook.db");

    /// <summary>
    /// SQL that takes a file of version 8 back to version 7, as the app of Milestone 2's
    /// ticket 04 left it: without a book's title key. A test that goes further back starts with it.
    /// </summary>
    public const string BackToVersion7 = """
        DROP INDEX reading_source_by_title_key;
        ALTER TABLE reading_source DROP COLUMN title_key;
        PRAGMA user_version = 7;
        """;

    /// <summary>
    /// SQL that takes a file of version 8 back to version 6, as the app of ticket 17 left it:
    /// without the company columns. A test that goes further back starts with it.
    /// </summary>
    public const string BackToVersion6 = BackToVersion7 + """

        ALTER TABLE answer DROP COLUMN company;
        ALTER TABLE more DROP COLUMN company;
        ALTER TABLE model_call DROP COLUMN company;
        PRAGMA user_version = 6;
        """;

    /// <summary>Every row of a table, in the order the rows were added.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows(string table)
    {
        using var file = Open();
        using var command = file.CreateCommand();
        command.CommandText = $"SELECT * FROM \"{table}\" ORDER BY rowid";
        using var reader = command.ExecuteReader();
        var rows = new List<IReadOnlyDictionary<string, object?>>();
        while (reader.Read())
        {
            var row = new Dictionary<string, object?>();
            for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>The version of the file's format.</summary>
    public long Version
    {
        get
        {
            using var file = Open();
            using var command = file.CreateCommand();
            command.CommandText = "PRAGMA user_version";
            return (long)command.ExecuteScalar()!;
        }
    }

    /// <summary>The names of the Notebook's tables.</summary>
    public IReadOnlyList<string> Tables()
    {
        using var file = Open();
        using var command = file.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read()) names.Add(reader.GetString(0));
        return names;
    }

    /// <summary>
    /// Changes the file beside the app that has it open, for what the app can't do yet or
    /// what a test needs in bulk: a mark set from the Notebook later, thousands of Lookups.
    /// </summary>
    public void Change(string sql, params (string Name, object? Value)[] values)
    {
        using var file = Open(SqliteOpenMode.ReadWrite);
        using var command = file.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    /// <summary>Opens the file, for reading only unless asked, beside the app that has it open.</summary>
    private SqliteConnection Open(SqliteOpenMode mode = SqliteOpenMode.ReadOnly)
    {
        var file = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path, Mode = mode, Pooling = false,
        }.ToString());
        file.Open();
        return file;
    }
}
