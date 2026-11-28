using MarkovGen.Core;

namespace MarkovGen.Cli;

internal static class Program {
    private static int Main(string[] args) {
        if (args.Length == 0 || args.Contains("--help") || args.Contains("-h")) {
            PrintHelp();
            return 0;
        }

        try {
            CliOptions options = CliOptions.Parse(args);
            return options.Command switch {
                CliCommand.Train => RunTrain(options),
                CliCommand.Generate => RunGenerate(options),
                CliCommand.Tokenize => RunTokenize(options),
                CliCommand.Prune => RunPrune(options),
                _ => throw new ArgumentOutOfRangeException(nameof(options.Command), options.Command, "Unhandled command."),
            };
        } catch (Exception ex) {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int RunTrain(CliOptions options) {
        WriteProgress("Loading training blocks...");
        IReadOnlyList<string> blocks = LoadBlocks(options);
        if (blocks.Count == 0) {
            Console.Error.WriteLine("No training text was provided.");
            return 1;
        }

        WriteProgress($"Loaded {blocks.Count} blocks.");

        ITokenizer tokenizer = TokenizerFactory.Create(
            options.TokenizationStrategy,
            options.Grammar);
        MarkovTagTrainer trainer = new(tokenizer);
        MarkovTagModel model = trainer.Train(blocks, new ConsoleTrainingProgress());

        Console.Error.WriteLine();
        if (options.MinCount is int minCount) {
            model = PruneModel(model, minCount);
        }

        WriteProgress($"Saving model to {options.ModelOutputPath}...");
        MarkovTagModelStore.Save(
            model,
            options.ModelOutputPath!,
            options.TokenizationStrategy,
            options.Grammar,
            options.Format ?? TagOutputFormat.Plain,
            options.Temperature ?? 1.0);
        WriteProgress("Training complete.");

        return 0;
    }

    private static int RunPrune(CliOptions options) {
        WriteProgress($"Loading model from {options.ModelInputPath}...");
        LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(options.ModelInputPath!);
        MarkovTagModel model = PruneModel(loaded.Model, options.MinCount ?? 1, options.RemoveTokens);

        WriteProgress($"Saving model to {options.ModelOutputPath}...");
        MarkovTagModelStore.Save(
            model,
            options.ModelOutputPath!,
            loaded.TokenizationStrategy,
            loaded.Grammar,
            loaded.OutputFormat,
            loaded.Temperature);
        WriteProgress("Pruning complete.");

        return 0;
    }

    private static MarkovTagModel PruneModel(
        MarkovTagModel model,
        int minCount,
        IReadOnlyList<string>? removeTokens = null) {
        WriteProgress("Pruning tokens...");
        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, minCount, removeTokens);
        WriteProgress(
            $"Removed {result.RareTokensRemoved} rare tokens, {result.ListedTokensRemoved} listed tokens, " +
            $"{result.DeadEndTokensRemoved} tokens left without successors, " +
            $"and {result.UnreachableTokensRemoved} tokens unreachable from <START>.");
        foreach (string token in result.ListedTokensNotFound ?? []) {
            WriteProgress($"Listed token not in model: {System.Text.Json.JsonSerializer.Serialize(token)}");
        }

        return result.Model;
    }

    private static int RunTokenize(CliOptions options) {
        string text = LoadTokenizeText(options);
        if (string.IsNullOrWhiteSpace(text)) {
            Console.Error.WriteLine("No text was provided to tokenize.");
            return 1;
        }

        ITokenizer tokenizer = TokenizerFactory.Create(
            options.TokenizationStrategy,
            options.Grammar);
        string prepared = tokenizer.PrepareText(text);

        Console.WriteLine(TokenDisplay.VisualizeWhitespace(prepared));
        Console.Error.WriteLine("Tokens:");

        IReadOnlyList<string> tokens = tokenizer.TokenizePrepared(prepared);

        foreach (string token in tokens) {
            if (token.Length == 0) {
                continue;
            }

            Console.WriteLine(TokenDisplay.VisualizeWhitespace(token));
        }

        return 0;
    }

    private static int RunGenerate(CliOptions options) {
        WriteProgress($"Loading model from {options.ModelInputPath}...");
        LoadedMarkovTagModel loaded = MarkovTagModelStore.Load(options.ModelInputPath!);
        ITokenizer tokenizer = TokenizerFactory.Create(
            loaded.TokenizationStrategy,
            loaded.Grammar);
        IReadOnlyList<WeightedToken> inputTokens =
            WeightedToken.ExpandTokenized(tokenizer, options.InputEntries);
        IReadOnlyList<WeightedToken> avoidTokens =
            WeightedToken.ExpandTokenized(tokenizer, options.AvoidEntries);
        TokenizerGrammar grammar = TokenizerGrammar.Parse(loaded.Grammar);
        TagGenerationOptions generationOptions = new() {
            Count = options.Count,
            Seed = options.RandomSeed,
            Temperature = options.Temperature ?? loaded.Temperature,
            RepetitionPenalty = options.RepetitionPenalty ?? 1.0,
            RepetitionExclusions = grammar.RepetitionExclusions.ToHashSet(StringComparer.Ordinal),
            AvoidTokens = avoidTokens,
        };

        IReadOnlyList<string> generated = loaded.Model.Generate(inputTokens, generationOptions);
        TagOutputFormat format = options.Format ?? loaded.OutputFormat;

        Console.WriteLine(format.FormatTokens(generated));
        return 0;
    }

    private sealed class ConsoleTrainingProgress : IProgress<TrainingProgress> {
        public void Report(TrainingProgress progress) {
            double percent = progress.TotalBlocks == 0
                ? 100
                : 100.0 * progress.ProcessedBlocks / progress.TotalBlocks;
            Console.Error.Write(
                $"\rTraining block {progress.ProcessedBlocks}/{progress.TotalBlocks} ({percent:0}%)...");
        }
    }

    private static void WriteProgress(string message) {
        Console.Error.WriteLine(message);
    }

    private static string LoadTokenizeText(CliOptions options) {
        List<string> parts = [];

        if (!string.IsNullOrWhiteSpace(options.InputFilePath)) {
            parts.Add(File.ReadAllText(options.InputFilePath));
        }

        parts.AddRange(options.InlineBlocks.Where(block => !string.IsNullOrWhiteSpace(block)));
        return string.Join('\n', parts);
    }

    private static IReadOnlyList<string> LoadBlocks(CliOptions options) {
        ITokenizer tokenizer = TokenizerFactory.Create(
            options.TokenizationStrategy,
            options.Grammar);
        List<string> blocks = [];

        if (!string.IsNullOrWhiteSpace(options.SqliteDatabasePath) &&
            !string.IsNullOrWhiteSpace(options.SqliteQuery)) {
            WriteProgress($"Reading blocks from {options.SqliteDatabasePath}...");
            blocks.AddRange(SqliteBlockReader.ReadBlocks(options.SqliteDatabasePath, options.SqliteQuery));
        }

        if (!string.IsNullOrWhiteSpace(options.InputFilePath)) {
            WriteProgress($"Reading blocks from {options.InputFilePath}...");
            string text = File.ReadAllText(options.InputFilePath);
            blocks.AddRange(tokenizer.SplitIntoBlocks(text));

            if (blocks.Count == 0 && !string.IsNullOrWhiteSpace(text)) {
                blocks.Add(text);
            }
        }

        blocks.AddRange(options.InlineBlocks.Where(block => !string.IsNullOrWhiteSpace(block)));
        return blocks;
    }

    private static void PrintHelp() {
        Console.WriteLine("""
            MarkovGen - random tag generation with Markov + block co-occurrence bias

            Usage:
              MarkovGen.Cli train --input corpus.txt
              MarkovGen.Cli train --sqlite-db corpus.db --select "SELECT body FROM tags"
              MarkovGen.Cli generate --model data/markov-model.db --input "space=2" --input "opera=0.5" --avoid "military=3" --count 10
              MarkovGen.Cli tokenize --block "Space Opera, Stars!"
              MarkovGen.Cli prune --model data/markov-model.db --min-count 3

            Commands:
              train       Train a model from text blocks and save to SQLite
              generate    Load a saved model and generate tags
              tokenize    Tokenize example text and print one token per line
              prune       Remove rare tokens from a saved model

            Train options:
              --input, -i         Path to a text file containing training blocks
              --sqlite-db         Path to a SQLite database for training block extraction
              --sqlite-query      SELECT statement returning one text block per row (first column)
              --select            Alias for --sqlite-query
              --save-model        Output model path (default: data/markov-model.db)
              --block, -b         Inline training block (repeatable)
              --tokenize          word-boundary (default), word-split, or symbolic
              --grammar           Tokenizer grammar file (cleanup rules and custom token patterns)
              --format            Intended output format saved with model: plain (default), lines, csv, or concat
              --temperature       Intended sampling temperature saved with model (default: 1.0)
              --min-count         Drop tokens that occur fewer than this many times before saving

            Generate options:
              --model             Path to a saved SQLite model (required)
              --input, -i         Input token or phrase for block bias; optional suffix =weight (repeatable)
              --avoid             Avoid token or phrase for negative block bias; optional suffix =weight (repeatable)
              --count, -c         Maximum tokens to generate; may stop earlier at learned end (default: 5)
              --random-seed       RNG seed for repeatable output
              --temperature       Override model sampling temperature (default: saved at train time)
              --repetition-penalty  Divide weights of already-generated tokens by this factor (default: 1.0)
              --format            Override model output format: plain, lines, csv, or concat

            Tokenize options:
              --input, -i         Path to a text file to tokenize
              --block, -b         Inline text to tokenize (repeatable; joined with newlines)
              --tokenize          word-boundary (default), word-split, or symbolic
              --grammar           Tokenizer grammar file (cleanup rules and custom token patterns)

            Prune options:
              --model             Path to a saved SQLite model (required)
              --min-count         Drop tokens that occur fewer than this many times (optional)
              --remove-tokens     JSON file with an array of tokens to drop whatever their count
              --save-model        Output model path (default: overwrite --model)

            General:
              --help, -h          Show this help

            Progress messages are written to stderr during training.
            """);
    }
}
