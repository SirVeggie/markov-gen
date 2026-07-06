using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class WeightedTokenTests {
    [Fact]
    public void Parse_reads_optional_weight_suffix() {
        WeightedToken parsed = WeightedToken.Parse("space=2.5");

        Assert.Equal("space", parsed.Token);
        Assert.Equal(2.5, parsed.Weight, precision: 5);
    }

    [Fact]
    public void Parse_defaults_weight_to_one_when_suffix_is_missing() {
        WeightedToken parsed = WeightedToken.Parse("space");

        Assert.Equal("space", parsed.Token);
        Assert.Equal(1.0, parsed.Weight, precision: 5);
    }

    [Fact]
    public void Parse_rejects_non_positive_weights() {
        Assert.Throws<ArgumentOutOfRangeException>(() => WeightedToken.Parse("space=0"));
    }

    [Fact]
    public void ExpandTokenized_applies_entry_weight_to_each_token() {
        ITokenizer tokenizer = new WordBoundaryTokenizer();

        IReadOnlyList<WeightedToken> weighted = WeightedToken.ExpandTokenized(
            tokenizer,
            ["space", "opera=2"]);

        Assert.Equal(
            [
                new WeightedToken("space", 1.0),
                new WeightedToken("opera", 2.0),
            ],
            weighted);
    }
}
