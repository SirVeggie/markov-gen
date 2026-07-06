using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class CorpusTokenResolverTests {
    [Fact]
    public void Resolve_returns_exact_match_when_present() {
        CorpusTokenResolver resolver = CreateResolver(["space", "opera"]);

        Assert.Equal("space", resolver.Resolve("space"));
    }

    [Fact]
    public void Resolve_matches_token_when_only_whitespace_differs() {
        CorpusTokenResolver resolver = CreateResolver([" car", "red"]);

        Assert.Equal(" car", resolver.Resolve("car"));
    }

    [Fact]
    public void Resolve_prefers_closest_whitespace_variant() {
        CorpusTokenResolver resolver = CreateResolver(["car", " car"]);

        Assert.Equal("car", resolver.Resolve("car"));
    }

    [Fact]
    public void Resolve_uses_edit_distance_when_stripped_match_fails() {
        CorpusTokenResolver resolver = CreateResolver(["car", "cart"]);

        Assert.Equal("car", resolver.Resolve("caar"));
    }

    [Fact]
    public void Resolve_returns_input_unchanged_when_vocabulary_is_empty() {
        CorpusTokenResolver resolver = CreateResolver([]);

        Assert.Equal("missing", resolver.Resolve("missing"));
    }

    [Fact]
    public void ResolveAll_resolves_each_input_token() {
        CorpusTokenResolver resolver = CreateResolver([" car", " red"]);

        IReadOnlyList<string> resolved = resolver.ResolveAll(["car", "red"]);

        Assert.Equal([" car", " red"], resolved);
    }

    [Fact]
    public void Model_ResolveGuidanceTokens_uses_corpus_tokens_for_block_bias() {
        const string grammar = """
            [CUSTOM_TOKENS]
             \w+
            """;

        MarkovTagTrainer trainer = new(TokenizerFactory.Create(
            TokenizationStrategy.Symbolic,
            grammar));
        MarkovTagModel model = trainer.Train([
            ", car",
            ", car",
        ]);

        IReadOnlyDictionary<string, double> resolvedBias =
            model.BuildBlockBias(model.ResolveGuidanceTokens([new WeightedToken("car")]));
        IReadOnlyDictionary<string, double> unresolvedBias =
            model.BuildBlockBias([new WeightedToken("car")]);

        Assert.True(resolvedBias.Count > 0);
        Assert.Empty(unresolvedBias);
        Assert.Equal(" car", model.ResolveGuidanceTokens([new WeightedToken("car")]).Single().Token);
    }

    private static CorpusTokenResolver CreateResolver(IReadOnlyList<string> tokens) {
        CountGraph graph = new();
        foreach (string token in tokens) {
            graph.Increment(token, MarkovTagModel.EndToken);
        }

        return CorpusTokenResolver.Create(graph);
    }
}
