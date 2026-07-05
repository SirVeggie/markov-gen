namespace MarkovGen.Core;

public sealed class SymbolicTokenizer : ITokenizer {
    private readonly IReadOnlyList<CustomTokenPattern> _customTokens;
    private readonly IReadOnlyList<CleanupRulePattern> _cleanupRules;

    public SymbolicTokenizer(
        IReadOnlyList<CustomTokenPattern>? customTokens = null,
        IReadOnlyList<CleanupRulePattern>? cleanupRules = null) {
        _customTokens = customTokens ?? [];
        _cleanupRules = cleanupRules ?? [];
    }

    public TokenizationStrategy Strategy => TokenizationStrategy.Symbolic;

    public string PrepareText(string text) {
        return TokenizerPreprocessor.PrepareForTokenization(text, _cleanupRules);
    }

    public IReadOnlyList<string> Tokenize(string text) {
        return TokenizePrepared(PrepareText(text));
    }

    public IReadOnlyList<string> TokenizePrepared(string preparedText) {
        return GreedyTokenizerEngine.Tokenize(preparedText, _customTokens, Strategy);
    }

    public IReadOnlyList<string> SplitIntoBlocks(string text) {
        return BlockText.SplitIntoBlocks(text);
    }
}
