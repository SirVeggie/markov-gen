using MarkovGen.Core;
using Microsoft.Data.Sqlite;

namespace MarkovGen.Core.Tests;

public class SqlitePersistenceTests {
    [Fact]
    public void ReadBlocks_returns_first_column_text() {
        string databasePath = CreateTrainingDatabase([
            "space opera stars",
            "space travel galaxy",
        ]);

        IReadOnlyList<string> blocks = SqliteBlockReader.ReadBlocks(
            databasePath,
            "SELECT body FROM blocks ORDER BY id");

        Assert.Equal(["space opera stars", "space travel galaxy"], blocks);
    }

    [Fact]
    public void ReadBlocks_rejects_non_select_statements() {
        Assert.Throws<ArgumentException>(() =>
            SqliteBlockReader.ValidateSelectStatement("DELETE FROM blocks"));
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_generation() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars", "space travel galaxy"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            TagGenerationOptions options = new() {
                Count = 5,
                Seed = 42,
            };

            IReadOnlyList<string> trainedOutput = trained.Generate([new WeightedToken("space")], options, new Random(42));
            IReadOnlyList<string> loadedOutput = loaded.Model.Generate([new WeightedToken("space")], options, new Random(42));

            Assert.Equal(trainedOutput, loadedOutput);
            Assert.Equal(TokenizationStrategy.WordBoundary, loaded.TokenizationStrategy);
            Assert.Equal(string.Empty, loaded.Grammar);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_tokenization_strategy() {
        MarkovTagTrainer trainer = new(TokenizerFactory.Create(TokenizationStrategy.Symbolic));
        MarkovTagModel trained = trainer.Train(["a b"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath, TokenizationStrategy.Symbolic);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(TokenizationStrategy.Symbolic, loaded.TokenizationStrategy);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_grammar() {
        const string grammar = """
            [CUSTOM_TOKENS]
            <lora:\d\.\d+>
            \-\-\w+
            """;
        MarkovTagTrainer trainer = new(TokenizerFactory.Create(TokenizationStrategy.WordBoundary, grammar));
        MarkovTagModel trained = trainer.Train(["hello <lora:0.8> world"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(
                trained,
                modelPath,
                TokenizationStrategy.WordBoundary,
                grammar);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(grammar, loaded.Grammar);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_cleanup_rules() {
        const string grammar = """
            [CLEANUP_TEXT]
            style\([^)]*\)
            """;
        MarkovTagTrainer trainer = new(TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar));
        MarkovTagModel trained = trainer.Train(["hello world"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(
                trained,
                modelPath,
                TokenizationStrategy.WordBoundary,
                grammar);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(grammar, loaded.Grammar);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_output_format() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(
                trained,
                modelPath,
                outputFormat: TagOutputFormat.Concat);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(TagOutputFormat.Concat, loaded.OutputFormat);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Load_uses_plain_output_format_when_metadata_is_missing() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath);
            using (SqliteConnection connection = SqliteBlockReader.OpenConnection(modelPath)) {
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "DELETE FROM model_meta WHERE key = 'output_format';";
                command.ExecuteNonQuery();
            }

            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(TagOutputFormat.Plain, loaded.OutputFormat);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_and_load_roundtrip_preserves_temperature() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath, temperature: 0.75);
            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(0.75, loaded.Temperature);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Load_uses_default_temperature_when_metadata_is_missing() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath);
            using (SqliteConnection connection = SqliteBlockReader.OpenConnection(modelPath)) {
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "DELETE FROM model_meta WHERE key = 'temperature';";
                command.ExecuteNonQuery();
            }

            LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(modelPath);

            Assert.Equal(1.0, loaded.Temperature);
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_stores_each_token_once_with_integer_edge_ids() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel trained = trainer.Train(["space opera stars", "space travel galaxy"]);

        string modelPath = Path.Combine(Path.GetTempPath(), $"markov-model-{Guid.NewGuid():N}.db");
        try {
            MarkovTagModelStore.Save(trained, modelPath);

            using SqliteConnection connection = SqliteBlockReader.OpenConnection(modelPath);
            int tokenCount = ReadScalarInt(connection, "SELECT COUNT(*) FROM tokens;");
            int distinctTokenValues = ReadScalarInt(connection, "SELECT COUNT(DISTINCT value) FROM tokens;");
            int edgeCount = ReadScalarInt(connection, "SELECT COUNT(*) FROM transition_counts;");

            Assert.True(tokenCount > 0);
            Assert.Equal(tokenCount, distinctTokenValues);
            Assert.True(edgeCount > 0);
            Assert.Equal(2, ReadScalarInt(connection, "SELECT COUNT(*) FROM graph_kinds;"));
        } finally {
            SqliteConnection.ClearAllPools();
            if (File.Exists(modelPath)) {
                File.Delete(modelPath);
            }
        }
    }

    [Fact]
    public void Save_creates_output_directory() {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["alpha beta"]);

        string directory = Path.Combine(Path.GetTempPath(), $"markov-data-{Guid.NewGuid():N}");
        string modelPath = Path.Combine(directory, "nested", "model.db");
        try {
            MarkovTagModelStore.Save(model, modelPath);
            Assert.True(File.Exists(modelPath));
        } finally {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory)) {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static int ReadScalarInt(SqliteConnection connection, string sql) {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? result = command.ExecuteScalar();
        return Convert.ToInt32(result);
    }

    private static string CreateTrainingDatabase(IReadOnlyList<string> blocks) {
        string databasePath = Path.Combine(Path.GetTempPath(), $"markov-corpus-{Guid.NewGuid():N}.db");
        using SqliteConnection connection = SqliteBlockReader.OpenConnection(databasePath);
        using SqliteCommand createTable = connection.CreateCommand();
        createTable.CommandText = """
            CREATE TABLE blocks (
                id INTEGER PRIMARY KEY,
                body TEXT NOT NULL
            );
            """;
        createTable.ExecuteNonQuery();

        for (int i = 0; i < blocks.Count; i++) {
            using SqliteCommand insert = connection.CreateCommand();
            insert.CommandText = "INSERT INTO blocks (body) VALUES ($body);";
            SqliteParameter parameter = insert.CreateParameter();
            parameter.ParameterName = "$body";
            parameter.Value = blocks[i];
            insert.Parameters.Add(parameter);
            insert.ExecuteNonQuery();
        }

        return databasePath;
    }
}
