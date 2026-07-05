using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class TokenizerTests {
    [Fact]
    public void WordBoundaryTokenizer_lowercases_and_extracts_words() {
        WordBoundaryTokenizer tokenizer = new();

        IReadOnlyList<string> tokens = tokenizer.Tokenize("Space Opera, Stars!");

        Assert.Equal(["space", "opera", "stars"], tokens);
    }

    [Fact]
    public void WordSplitTokenizer_splits_on_spaces() {
        WordSplitTokenizer tokenizer = new();

        IReadOnlyList<string> tokens = tokenizer.Tokenize("Space Opera, Stars!");

        Assert.Equal(["space", "opera,", "stars!"], tokens);
    }

    [Fact]
    public void SymbolicTokenizer_splits_symbols_and_alphanumeric_runs() {
        SymbolicTokenizer tokenizer = new();

        IReadOnlyList<string> tokens = tokenizer.Tokenize("Hi, 2!");

        Assert.Equal(["hi", ",", " ", "2", "!"], tokens);
    }

    [Theory]
    [InlineData(TokenizationStrategy.WordBoundary, typeof(WordBoundaryTokenizer))]
    [InlineData(TokenizationStrategy.WordSplit, typeof(WordSplitTokenizer))]
    [InlineData(TokenizationStrategy.Symbolic, typeof(SymbolicTokenizer))]
    public void TokenizerFactory_creates_expected_tokenizer(
        TokenizationStrategy strategy,
        Type expectedType) {
        ITokenizer tokenizer = TokenizerFactory.Create(strategy);

        Assert.IsType(expectedType, tokenizer);
        Assert.Equal(strategy, tokenizer.Strategy);
    }

    [Fact]
    public void SplitIntoBlocks_splits_on_blank_lines() {
        WordBoundaryTokenizer tokenizer = new();

        IReadOnlyList<string> blocks = tokenizer.SplitIntoBlocks("first block\n\nsecond block");

        Assert.Equal(["first block", "second block"], blocks);
    }
}
