using Microsoft.Data.Sqlite;

namespace MarkovGen.Core;

public static class MarkovTagModelStore {
    public const string DefaultModelPath = "data/markov-model.db";

    private const string SequentialGraph = "sequential";
    private const string CooccurrenceGraph = "cooccurrence";

    public static void Save(
        MarkovTagModel model,
        string databasePath,
        TokenizationStrategy tokenizationStrategy = TokenizationStrategy.WordBoundary,
        string grammar = "",
        TagOutputFormat outputFormat = TagOutputFormat.Plain,
        double temperature = 1.0) {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        string? directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(directory)) {
            Directory.CreateDirectory(directory);
        }

        using SqliteConnection connection = SqliteBlockReader.OpenConnection(databasePath);
        using SqliteTransaction transaction = connection.BeginTransaction();
        EnsureSchema(connection, transaction);
        ClearModel(connection, transaction);
        WriteMeta(connection, transaction, tokenizationStrategy, grammar, outputFormat, temperature);
        Dictionary<string, int> graphKindIds = EnsureGraphKinds(connection, transaction);
        TokenIdCache tokenIds = new(connection, transaction);
        WriteGraph(connection, transaction, graphKindIds[SequentialGraph], tokenIds, model.SequentialGraph);
        WriteGraph(connection, transaction, graphKindIds[CooccurrenceGraph], tokenIds, model.CooccurrenceGraph);
        transaction.Commit();
    }

    public static LoadedMarkovTagModel Load(string databasePath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        if (!File.Exists(databasePath)) {
            throw new FileNotFoundException("SQLite model file was not found.", databasePath);
        }

        using SqliteConnection connection = SqliteBlockReader.OpenConnection(databasePath);

        TokenizationStrategy tokenizationStrategy = ReadTokenizationStrategy(connection);
        string grammar = ReadGrammar(connection);
        TagOutputFormat outputFormat = ReadOutputFormat(connection);
        double temperature = ReadTemperature(connection);
        CountGraph sequentialGraph = ReadGraph(connection, SequentialGraph);
        CountGraph cooccurrenceGraph = ReadGraph(connection, CooccurrenceGraph);
        return new LoadedMarkovTagModel(
            new MarkovTagModel(sequentialGraph, cooccurrenceGraph),
            tokenizationStrategy,
            grammar,
            outputFormat,
            temperature);
    }

    private static void EnsureSchema(SqliteConnection connection, SqliteTransaction transaction) {
        ExecuteNonQuery(connection, transaction, """
            CREATE TABLE IF NOT EXISTS model_meta (
                key TEXT PRIMARY KEY NOT NULL,
                value TEXT NOT NULL
            );

            DROP TABLE IF EXISTS transition_counts;
            DROP TABLE IF EXISTS tokens;
            DROP TABLE IF EXISTS graph_kinds;

            CREATE TABLE graph_kinds (
                id INTEGER PRIMARY KEY,
                name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE tokens (
                id INTEGER PRIMARY KEY,
                value TEXT NOT NULL UNIQUE
            );

            CREATE TABLE transition_counts (
                graph_id INTEGER NOT NULL,
                source_token_id INTEGER NOT NULL,
                target_token_id INTEGER NOT NULL,
                count INTEGER NOT NULL CHECK(count > 0),
                PRIMARY KEY (graph_id, source_token_id, target_token_id),
                FOREIGN KEY (graph_id) REFERENCES graph_kinds(id),
                FOREIGN KEY (source_token_id) REFERENCES tokens(id),
                FOREIGN KEY (target_token_id) REFERENCES tokens(id)
            );
            """);
    }

    private static void ClearModel(SqliteConnection connection, SqliteTransaction transaction) {
        ExecuteNonQuery(connection, transaction, """
            DELETE FROM transition_counts;
            DELETE FROM tokens;
            DELETE FROM graph_kinds;
            DELETE FROM model_meta;
            """);
    }

    private static Dictionary<string, int> EnsureGraphKinds(
        SqliteConnection connection,
        SqliteTransaction transaction) {
        ExecuteNonQuery(connection, transaction, """
            INSERT INTO graph_kinds (name) VALUES ('sequential'), ('cooccurrence');
            """);

        Dictionary<string, int> graphKindIds = new(StringComparer.Ordinal);
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, name FROM graph_kinds;
            """;
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read()) {
            graphKindIds[reader.GetString(1)] = reader.GetInt32(0);
        }

        return graphKindIds;
    }

    private static void WriteMeta(
        SqliteConnection connection,
        SqliteTransaction transaction,
        TokenizationStrategy tokenizationStrategy,
        string grammar,
        TagOutputFormat outputFormat,
        double temperature) {
        WriteMetaEntry(connection, transaction, "tokenization_strategy", tokenizationStrategy.ToMetaValue());
        WriteMetaEntry(connection, transaction, "grammar", grammar);
        WriteMetaEntry(connection, transaction, "output_format", outputFormat.ToMetaValue());
        WriteMetaEntry(
            connection,
            transaction,
            "temperature",
            temperature.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static void WriteMetaEntry(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string key,
        string value) {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO model_meta (key, value) VALUES ($key, $value);
            """;
        SqliteParameter keyParameter = command.CreateParameter();
        keyParameter.ParameterName = "$key";
        keyParameter.Value = key;
        command.Parameters.Add(keyParameter);
        SqliteParameter valueParameter = command.CreateParameter();
        valueParameter.ParameterName = "$value";
        valueParameter.Value = value;
        command.Parameters.Add(valueParameter);
        command.ExecuteNonQuery();
    }

    private static TokenizationStrategy ReadTokenizationStrategy(SqliteConnection connection) {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT value FROM model_meta WHERE key = 'tokenization_strategy' LIMIT 1;
            """;
        object? result = command.ExecuteScalar();
        if (result is null or DBNull) {
            return TokenizationStrategy.WordBoundary;
        }

        return TokenizationStrategyExtensions.ParseMetaValue((string)result);
    }

    private static string ReadGrammar(SqliteConnection connection) {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT value FROM model_meta WHERE key = 'grammar' LIMIT 1;
            """;
        object? result = command.ExecuteScalar();
        if (result is null or DBNull) {
            return string.Empty;
        }

        return (string)result;
    }

    private static TagOutputFormat ReadOutputFormat(SqliteConnection connection) {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT value FROM model_meta WHERE key = 'output_format' LIMIT 1;
            """;
        object? result = command.ExecuteScalar();
        if (result is null or DBNull) {
            return TagOutputFormat.Plain;
        }

        return TagOutputFormatExtensions.ParseMetaValue((string)result);
    }

    private static double ReadTemperature(SqliteConnection connection) {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT value FROM model_meta WHERE key = 'temperature' LIMIT 1;
            """;
        object? result = command.ExecuteScalar();
        if (result is null or DBNull) {
            return 1.0;
        }

        return double.Parse((string)result, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void WriteGraph(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int graphId,
        TokenIdCache tokenIds,
        CountGraph graph) {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO transition_counts (graph_id, source_token_id, target_token_id, count)
            VALUES ($graphId, $sourceId, $targetId, $count);
            """;
        SqliteParameter graphIdParameter = command.CreateParameter();
        graphIdParameter.ParameterName = "$graphId";
        graphIdParameter.Value = graphId;
        command.Parameters.Add(graphIdParameter);
        SqliteParameter sourceIdParameter = command.CreateParameter();
        sourceIdParameter.ParameterName = "$sourceId";
        command.Parameters.Add(sourceIdParameter);
        SqliteParameter targetIdParameter = command.CreateParameter();
        targetIdParameter.ParameterName = "$targetId";
        command.Parameters.Add(targetIdParameter);
        SqliteParameter countParameter = command.CreateParameter();
        countParameter.ParameterName = "$count";
        command.Parameters.Add(countParameter);

        foreach ((string source, string target, int count) in graph.EnumerateEdges()) {
            sourceIdParameter.Value = tokenIds.GetOrInsert(source);
            targetIdParameter.Value = tokenIds.GetOrInsert(target);
            countParameter.Value = count;
            command.ExecuteNonQuery();
        }
    }

    private static CountGraph ReadGraph(SqliteConnection connection, string graphName) {
        List<(string Source, string Target, int Count)> edges = [];
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT source.value, target.value, transition_counts.count
            FROM transition_counts
            INNER JOIN graph_kinds ON graph_kinds.id = transition_counts.graph_id
            INNER JOIN tokens AS source ON source.id = transition_counts.source_token_id
            INNER JOIN tokens AS target ON target.id = transition_counts.target_token_id
            WHERE graph_kinds.name = $graphName;
            """;
        SqliteParameter graphNameParameter = command.CreateParameter();
        graphNameParameter.ParameterName = "$graphName";
        graphNameParameter.Value = graphName;
        command.Parameters.Add(graphNameParameter);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read()) {
            edges.Add((reader.GetString(0), reader.GetString(1), reader.GetInt32(2)));
        }

        return CountGraph.FromEdges(edges);
    }

    private static void ExecuteNonQuery(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql) {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private sealed class TokenIdCache {
        private readonly Dictionary<string, int> _ids = new(StringComparer.Ordinal);
        private readonly SqliteCommand _insertCommand;
        private readonly SqliteCommand _selectCommand;
        private readonly SqliteParameter _insertValueParameter;
        private readonly SqliteParameter _selectValueParameter;

        public TokenIdCache(SqliteConnection connection, SqliteTransaction transaction) {
            _insertCommand = connection.CreateCommand();
            _insertCommand.Transaction = transaction;
            _insertCommand.CommandText = """
                INSERT OR IGNORE INTO tokens (value) VALUES ($value);
                """;
            _insertValueParameter = _insertCommand.CreateParameter();
            _insertValueParameter.ParameterName = "$value";
            _insertCommand.Parameters.Add(_insertValueParameter);

            _selectCommand = connection.CreateCommand();
            _selectCommand.Transaction = transaction;
            _selectCommand.CommandText = """
                SELECT id FROM tokens WHERE value = $value LIMIT 1;
                """;
            _selectValueParameter = _selectCommand.CreateParameter();
            _selectValueParameter.ParameterName = "$value";
            _selectCommand.Parameters.Add(_selectValueParameter);
        }

        public int GetOrInsert(string token) {
            if (_ids.TryGetValue(token, out int cachedId)) {
                return cachedId;
            }

            _insertValueParameter.Value = token;
            _insertCommand.ExecuteNonQuery();

            _selectValueParameter.Value = token;
            object? result = _selectCommand.ExecuteScalar();
            if (result is null or DBNull) {
                throw new InvalidOperationException($"Failed to resolve token id for '{token}'.");
            }

            int id = Convert.ToInt32(result);
            _ids[token] = id;
            return id;
        }
    }
}
