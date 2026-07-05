namespace MarkovGen.Core;

public sealed class MarkovTagTrainer {
    private readonly ITokenizer _tokenizer;

    public MarkovTagTrainer(ITokenizer? tokenizer = null) {
        _tokenizer = tokenizer ?? TokenizerFactory.Create(TokenizationStrategy.WordBoundary);
    }

    public MarkovTagModel Train(IEnumerable<string> blocks, IProgress<TrainingProgress>? progress = null) {
        ArgumentNullException.ThrowIfNull(blocks);

        List<string> blockList = blocks as List<string> ?? [.. blocks];
        int totalBlocks = blockList.Count;

        CountGraph sequentialGraph = new();
        CountGraph cooccurrenceGraph = new();

        int processedBlocks = 0;
        foreach (string block in blockList) {
            processedBlocks++;
            progress?.Report(new TrainingProgress(processedBlocks, totalBlocks));

            IReadOnlyList<string> tokens = _tokenizer.Tokenize(block);
            if (tokens.Count == 0) {
                continue;
            }

            IReadOnlyList<string> blockTokens = AppendEndToken(tokens);

            TrainSequential(sequentialGraph, blockTokens);
            TrainCooccurrence(cooccurrenceGraph, blockTokens);
        }

        return new MarkovTagModel(sequentialGraph, cooccurrenceGraph);
    }

    private static IReadOnlyList<string> AppendEndToken(IReadOnlyList<string> tokens) {
        List<string> blockTokens = new(tokens.Count + 1);
        blockTokens.AddRange(tokens);
        blockTokens.Add(MarkovTagModel.EndToken);
        return blockTokens;
    }

    public MarkovTagModel TrainFromText(string text) {
        IReadOnlyList<string> blocks = _tokenizer.SplitIntoBlocks(text);
        if (blocks.Count == 0 && !string.IsNullOrWhiteSpace(text)) {
            blocks = [text];
        }

        return Train(blocks);
    }

    private static void TrainSequential(CountGraph graph, IReadOnlyList<string> blockTokens) {
        graph.Increment(MarkovTagModel.StartToken, blockTokens[0]);

        for (int i = 0; i < blockTokens.Count - 1; i++) {
            graph.Increment(blockTokens[i], blockTokens[i + 1]);
        }
    }

    private static void TrainCooccurrence(CountGraph graph, IReadOnlyList<string> blockTokens) {
        foreach (string anchor in blockTokens) {
            foreach (string coToken in blockTokens) {
                graph.Increment(anchor, coToken);
            }
        }
    }
}
