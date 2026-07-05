namespace MarkovGen.Core;

public enum TokenizationStrategy {
    WordBoundary,
    WordSplit,
    Symbolic,
}

public static class TokenizationStrategyExtensions {
    public static string ToMetaValue(this TokenizationStrategy strategy) {
        return strategy switch {
            TokenizationStrategy.WordBoundary => "word-boundary",
            TokenizationStrategy.WordSplit => "word-split",
            TokenizationStrategy.Symbolic => "symbolic",
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Unhandled tokenization strategy."),
        };
    }

    public static TokenizationStrategy ParseMetaValue(string value) {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.ToLowerInvariant() switch {
            "word-boundary" => TokenizationStrategy.WordBoundary,
            "word-split" => TokenizationStrategy.WordSplit,
            "symbolic" => TokenizationStrategy.Symbolic,
            _ => throw new ArgumentException($"Unknown tokenization strategy: {value}", nameof(value)),
        };
    }
}
