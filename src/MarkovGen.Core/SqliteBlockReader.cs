using Microsoft.Data.Sqlite;

namespace MarkovGen.Core;

public static class SqliteBlockReader {
    public static IReadOnlyList<string> ReadBlocks(string databasePath, string selectSql) {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(selectSql);
        ValidateSelectStatement(selectSql);

        if (!File.Exists(databasePath)) {
            throw new FileNotFoundException("SQLite database file was not found.", databasePath);
        }

        List<string> blocks = [];
        using SqliteConnection connection = OpenConnection(databasePath);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = selectSql;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read()) {
            if (reader.IsDBNull(0)) {
                continue;
            }

            string? block = reader.GetString(0);
            if (!string.IsNullOrWhiteSpace(block)) {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    internal static void ValidateSelectStatement(string selectSql) {
        string trimmed = selectSql.Trim();
        if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)) {
            throw new ArgumentException("Only SELECT statements are allowed.", nameof(selectSql));
        }

        if (trimmed.Contains(';', StringComparison.Ordinal)) {
            throw new ArgumentException("Multiple SQL statements are not allowed.", nameof(selectSql));
        }
    }

    internal static SqliteConnection OpenConnection(string databasePath) {
        SqliteConnection connection = new($"Data Source={databasePath}");
        connection.Open();
        return connection;
    }
}
