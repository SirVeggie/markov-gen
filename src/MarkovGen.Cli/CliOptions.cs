using MarkovGen.Core;

namespace MarkovGen.Cli;

internal sealed class CliOptions {
    public CliCommand Command { get; init; }
    public string? InputFilePath { get; init; }
    public string? SqliteDatabasePath { get; init; }
    public string? SqliteQuery { get; init; }
    public string? ModelInputPath { get; init; }
    public string? ModelOutputPath { get; init; }
    public IReadOnlyList<string> InlineBlocks { get; init; } = [];
    public IReadOnlyList<string> InputEntries { get; init; } = [];
    public IReadOnlyList<string> AvoidEntries { get; init; } = [];
    public int Count { get; init; } = 5;
    public long? RandomSeed { get; init; }
    public double? Temperature { get; init; }
    public double? RepetitionPenalty { get; init; }
    public int? MinCount { get; init; }
    public IReadOnlyList<string> RemoveTokens { get; init; } = [];
    public TagOutputFormat? Format { get; init; }
    public TokenizationStrategy TokenizationStrategy { get; init; } = TokenizationStrategy.WordBoundary;
    public string Grammar { get; init; } = string.Empty;

    public static CliOptions Parse(IReadOnlyList<string> args) {
        if (args.Count == 0) {
            throw new ArgumentException("Command required: train, generate, tokenize, or prune.");
        }

        CliCommand command = ParseCommand(args[0]);
        IReadOnlyList<string> optionArgs = args.Skip(1).ToArray();

        string? inputFilePath = null;
        string? sqliteDatabasePath = null;
        string? sqliteQuery = null;
        string? modelInputPath = null;
        string? modelOutputPath = null;
        List<string> inlineBlocks = [];
        List<string> inputEntries = [];
        List<string> avoidEntries = [];
        int count = 5;
        long? randomSeed = null;
        double? temperature = null;
        double? repetitionPenalty = null;
        int? minCount = null;
        List<string> removeTokens = [];
        TagOutputFormat? format = null;
        TokenizationStrategy tokenizationStrategy = TokenizationStrategy.WordBoundary;
        string grammar = string.Empty;

        for (int i = 0; i < optionArgs.Count; i++) {
            string arg = optionArgs[i];
            switch (arg) {
            case "--input":
            case "-i":
                if (command == CliCommand.Generate) {
                    inputEntries.Add(RequireValue(optionArgs, ref i, arg));
                } else {
                    inputFilePath = RequireValue(optionArgs, ref i, arg);
                }
                break;
            case "--sqlite-db":
                sqliteDatabasePath = RequireValue(optionArgs, ref i, arg);
                break;
            case "--sqlite-query":
            case "--select":
                sqliteQuery = RequireValue(optionArgs, ref i, arg);
                break;
            case "--model":
                modelInputPath = RequireValue(optionArgs, ref i, arg);
                break;
            case "--save-model":
                modelOutputPath = TryOptionalValue(optionArgs, ref i, MarkovTagModelStore.DefaultModelPath);
                break;
            case "--block":
            case "-b":
                inlineBlocks.Add(RequireValue(optionArgs, ref i, arg));
                break;
            case "--avoid":
                avoidEntries.Add(RequireValue(optionArgs, ref i, arg));
                break;
            case "--count":
            case "-c":
                count = int.Parse(RequireValue(optionArgs, ref i, arg));
                break;
            case "--random-seed":
                randomSeed = long.Parse(RequireValue(optionArgs, ref i, arg));
                break;
            case "--temperature":
                temperature = double.Parse(RequireValue(optionArgs, ref i, arg));
                break;
            case "--repetition-penalty":
                repetitionPenalty = double.Parse(RequireValue(optionArgs, ref i, arg));
                break;
            case "--min-count":
                minCount = int.Parse(RequireValue(optionArgs, ref i, arg));
                break;
            case "--remove-tokens":
                removeTokens.AddRange(ReadTokenList(RequireValue(optionArgs, ref i, arg)));
                break;
            case "--format":
                format = ParseFormat(RequireValue(optionArgs, ref i, arg));
                break;
            case "--tokenize":
                tokenizationStrategy =
                    TokenizationStrategyExtensions.ParseMetaValue(RequireValue(optionArgs, ref i, arg));
                break;
            case "--grammar":
                grammar = File.ReadAllText(RequireValue(optionArgs, ref i, arg));
                break;
            default:
                throw new ArgumentException($"Unknown argument: {arg}");
            }
        }

        if (sqliteDatabasePath is not null ^ sqliteQuery is not null) {
            throw new ArgumentException("Both --sqlite-db and --sqlite-query (or --select) are required together.");
        }

        ValidateForCommand(
            command,
            inputFilePath,
            sqliteDatabasePath,
            sqliteQuery,
            modelInputPath,
            minCount,
            inlineBlocks);

        if (command == CliCommand.Train && modelOutputPath is null) {
            modelOutputPath = MarkovTagModelStore.DefaultModelPath;
        }

        if (command == CliCommand.Prune && modelOutputPath is null) {
            modelOutputPath = modelInputPath;
        }

        return new CliOptions {
            Command = command,
            InputFilePath = inputFilePath,
            SqliteDatabasePath = sqliteDatabasePath,
            SqliteQuery = sqliteQuery,
            ModelInputPath = modelInputPath,
            ModelOutputPath = modelOutputPath,
            InlineBlocks = inlineBlocks,
            InputEntries = inputEntries,
            AvoidEntries = avoidEntries,
            Count = count,
            RandomSeed = randomSeed,
            Temperature = temperature,
            RepetitionPenalty = repetitionPenalty,
            MinCount = minCount,
            RemoveTokens = removeTokens,
            Format = format,
            TokenizationStrategy = tokenizationStrategy,
            Grammar = grammar,
        };
    }

    private static CliCommand ParseCommand(string value) {
        return value.ToLowerInvariant() switch {
            "train" => CliCommand.Train,
            "generate" => CliCommand.Generate,
            "tokenize" => CliCommand.Tokenize,
            "prune" => CliCommand.Prune,
            _ => throw new ArgumentException($"Unknown command: {value}. Use 'train', 'generate', 'tokenize', or 'prune'."),
        };
    }

    private static void ValidateForCommand(
        CliCommand command,
        string? inputFilePath,
        string? sqliteDatabasePath,
        string? sqliteQuery,
        string? modelInputPath,
        int? minCount,
        IReadOnlyList<string> inlineBlocks) {
        if (minCount is < 1) {
            throw new ArgumentException("--min-count must be at least 1.");
        }

        switch (command) {
        case CliCommand.Train:
            if (string.IsNullOrWhiteSpace(inputFilePath) &&
                string.IsNullOrWhiteSpace(sqliteDatabasePath) &&
                inlineBlocks.Count == 0) {
                throw new ArgumentException(
                    "Training requires at least one of --input, --sqlite-db with --select, or --block.");
            }

            break;
        case CliCommand.Generate:
            if (string.IsNullOrWhiteSpace(modelInputPath)) {
                throw new ArgumentException("--model is required for generate.");
            }

            break;
        case CliCommand.Tokenize:
            if (string.IsNullOrWhiteSpace(inputFilePath) && inlineBlocks.Count == 0) {
                throw new ArgumentException("Tokenize requires --input or --block.");
            }

            break;
        case CliCommand.Prune:
            if (string.IsNullOrWhiteSpace(modelInputPath)) {
                throw new ArgumentException("--model is required for prune.");
            }

            break;
        default:
            throw new ArgumentOutOfRangeException(nameof(command), command, "Unhandled command.");
        }
    }

    private static IReadOnlyList<string> ReadTokenList(string path) {
        string[]? tokens = System.Text.Json.JsonSerializer.Deserialize<string[]>(File.ReadAllText(path));
        if (tokens is null || tokens.Any(token => token is null)) {
            throw new ArgumentException($"{path} must contain a JSON array of token strings.");
        }

        return tokens;
    }

    private static string TryOptionalValue(IReadOnlyList<string> args, ref int index, string defaultValue) {
        if (index + 1 < args.Count && !args[index + 1].StartsWith('-')) {
            index++;
            return args[index];
        }

        return defaultValue;
    }

    private static string RequireValue(IReadOnlyList<string> args, ref int index, string optionName) {
        if (index + 1 >= args.Count) {
            throw new ArgumentException($"Missing value for {optionName}.");
        }

        index++;
        return args[index];
    }

    private static TagOutputFormat ParseFormat(string value) {
        return TagOutputFormatExtensions.ParseMetaValue(value);
    }
}
