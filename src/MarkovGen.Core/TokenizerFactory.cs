namespace MarkovGen.Core;

public static class TokenizerFactory {
    public static ITokenizer Create(
        TokenizationStrategy strategy,
        string? grammar = null) {
        TokenizerGrammar parsed = TokenizerGrammar.Parse(grammar);
        IReadOnlyList<CleanupRulePattern> cleanupRules =
            CleanupRulePattern.CompileAll(parsed.CleanupRules);
        IReadOnlyList<CustomTokenPattern> customTokens =
            CustomTokenPattern.CompileAll(parsed.CustomTokenPatterns);

        return strategy switch {
            TokenizationStrategy.WordBoundary => new WordBoundaryTokenizer(customTokens, cleanupRules),
            TokenizationStrategy.WordSplit => new WordSplitTokenizer(customTokens, cleanupRules),
            TokenizationStrategy.Symbolic => new SymbolicTokenizer(customTokens, cleanupRules),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Unhandled tokenization strategy."),
        };
    }
}
