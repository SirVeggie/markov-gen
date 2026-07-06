using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class ProbabilityMathTests
{
    [Fact]
    public void Normalize_counts_sums_to_one()
    {
        Dictionary<string, int> counts = new(StringComparer.Ordinal)
        {
            ["a"] = 1,
            ["b"] = 3,
        };

        IReadOnlyDictionary<string, double> normalized = ProbabilityMath.Normalize(counts);

        Assert.Equal(0.25, normalized["a"], precision: 5);
        Assert.Equal(0.75, normalized["b"], precision: 5);
        Assert.Equal(1.0, normalized.Values.Sum(), precision: 5);
    }

    [Fact]
    public void AddWeightedCounts_scales_each_map_before_summing()
    {
        Dictionary<string, int> left = new(StringComparer.Ordinal)
        {
            ["a"] = 2,
            ["b"] = 1,
        };

        Dictionary<string, int> right = new(StringComparer.Ordinal)
        {
            ["b"] = 4,
            ["c"] = 1,
        };

        Dictionary<string, double> combined = ProbabilityMath.AddWeightedCounts([
            (left, 2.0),
            (right, 0.5),
        ]);

        Assert.Equal(["a", "b", "c"], combined.Keys.OrderBy(static key => key, StringComparer.Ordinal));
        Assert.Equal(4.0, combined["a"], precision: 5);
        Assert.Equal(4.0, combined["b"], precision: 5);
        Assert.Equal(0.5, combined["c"], precision: 5);
    }

    [Fact]
    public void AddCounts_unions_keys_and_sums_counts()
    {
        Dictionary<string, int> left = new(StringComparer.Ordinal)
        {
            ["a"] = 1,
            ["b"] = 2,
        };

        Dictionary<string, int> right = new(StringComparer.Ordinal)
        {
            ["b"] = 3,
            ["c"] = 1,
        };

        Dictionary<string, int> combined = ProbabilityMath.AddCounts([left, right]);

        Assert.Equal(["a", "b", "c"], combined.Keys.OrderBy(static key => key, StringComparer.Ordinal));
        Assert.Equal(1, combined["a"]);
        Assert.Equal(5, combined["b"]);
        Assert.Equal(1, combined["c"]);
    }

    [Fact]
    public void Multiply_intersects_keys_and_multiplies_weights()
    {
        Dictionary<string, double> left = new(StringComparer.Ordinal)
        {
            ["a"] = 0.5,
            ["b"] = 0.5,
        };

        Dictionary<string, double> right = new(StringComparer.Ordinal)
        {
            ["a"] = 0.2,
            ["b"] = 0.8,
            ["c"] = 0.5,
        };

        Dictionary<string, double> combined = ProbabilityMath.Multiply([left, right]);

        Assert.Equal(["a", "b"], combined.Keys.OrderBy(static key => key, StringComparer.Ordinal));
        Assert.Equal(0.1, combined["a"], precision: 5);
        Assert.Equal(0.4, combined["b"], precision: 5);
    }

    [Fact]
    public void Merge_multiplies_and_normalizes()
    {
        Dictionary<string, double> markov = new(StringComparer.Ordinal)
        {
            ["a"] = 0.5,
            ["b"] = 0.5,
        };

        Dictionary<string, double> block = new(StringComparer.Ordinal)
        {
            ["a"] = 0.25,
            ["b"] = 0.75,
        };

        Dictionary<string, double> merged = ProbabilityMath.Merge(markov, block);

        Assert.Equal(0.25, merged["a"], precision: 5);
        Assert.Equal(0.75, merged["b"], precision: 5);
        Assert.Equal(1.0, merged.Values.Sum(), precision: 5);
    }

    [Fact]
    public void ApplyAvoidancePenalty_reduces_weights_from_avoidance_bias()
    {
        Dictionary<string, double> distribution = new(StringComparer.Ordinal)
        {
            ["near"] = 0.5,
            ["far"] = 0.5,
        };
        Dictionary<string, double> avoidanceBias = new(StringComparer.Ordinal)
        {
            ["near"] = 0.9,
            ["far"] = 0.1,
        };

        Dictionary<string, double> adjusted = ProbabilityMath.ApplyAvoidancePenalty(
            distribution,
            avoidanceBias);

        Assert.True(adjusted["near"] < adjusted["far"]);
        Assert.Equal(1.0, adjusted.Values.Sum(), precision: 5);
    }

    [Fact]
    public void ApplyRepetitionPenalty_reduces_weights_of_generated_tokens()
    {
        Dictionary<string, double> distribution = new(StringComparer.Ordinal)
        {
            ["a"] = 0.5,
            ["b"] = 0.5,
        };

        Dictionary<string, double> penalized = ProbabilityMath.ApplyRepetitionPenalty(
            distribution,
            ["a"],
            repetitionPenalty: 2.0,
            exclusions: new HashSet<string>(StringComparer.Ordinal));

        Assert.True(penalized["a"] < penalized["b"]);
        Assert.Equal(1.0, penalized.Values.Sum(), precision: 5);
    }

    [Fact]
    public void ApplyRepetitionPenalty_skips_excluded_tokens()
    {
        Dictionary<string, double> distribution = new(StringComparer.Ordinal)
        {
            [","] = 0.5,
            ["word"] = 0.5,
        };

        Dictionary<string, double> penalized = ProbabilityMath.ApplyRepetitionPenalty(
            distribution,
            [","],
            repetitionPenalty: 10.0,
            exclusions: new HashSet<string>(StringComparer.Ordinal) { "," });

        Assert.Equal(0.5, penalized[","], precision: 5);
        Assert.Equal(0.5, penalized["word"], precision: 5);
    }
}
