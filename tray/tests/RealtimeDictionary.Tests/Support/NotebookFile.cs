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

    /// <summary>Opens the file for reading only, beside the app that has it open.</summary>
    private SqliteConnection Open()
    {
        var file = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path, Mode = SqliteOpenMode.ReadOnly, Pooling = false,
        }.ToString());
        file.Open();
        return file;
    }
}
