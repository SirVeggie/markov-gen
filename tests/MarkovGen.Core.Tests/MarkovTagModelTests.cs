using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class MarkovTagModelTests
{
    [Fact]
    public void Generate_with_large_seed_is_deterministic() {
        const long seed = 949127913226173L;
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train([
            "space opera stars",
            "space travel galaxy",
            "opera drama stage",
        ]);

        TagGenerationOptions options = new() {
            Count = 5,
            Seed = seed,
        };

        IReadOnlyList<string> first = model.Generate([new WeightedToken("space")], options);
        IReadOnlyList<string> second = model.Generate([new WeightedToken("space")], options);

        Assert.Equal(first, second);
        Assert.NotEmpty(first);
    }

    [Fact]
    public void Generate_with_seed_is_deterministic()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(
        [
            "space opera stars",
            "space travel galaxy",
            "opera drama stage",
        ]);

        TagGenerationOptions options = new()
        {
            Count = 5,
            Seed = 42,
        };

        Random random = new(42);
        IReadOnlyList<string> first = model.Generate([new WeightedToken("space")], options, random);
        IReadOnlyList<string> second = model.Generate([new WeightedToken("space")], options, new Random(42));

        Assert.Equal(first, second);
        Assert.NotEmpty(first);
    }

    [Fact]
    public void Generate_biases_toward_block_cooccurrence()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(
        [
            "space opera stars",
            "space travel galaxy",
            "opera drama stage",
        ]);

        HashSet<string> postOperaTokens = ["stars", "drama", "stage", "travel", "galaxy"];
        TagGenerationOptions options = new() { Count = 1, Seed = 7 };

        for (int i = 0; i < 100; i++)
        {
            IReadOnlyList<string> generated = model.Generate([new WeightedToken("opera")], options, new Random(i));
            if (generated.Count == 0)
            {
                continue;
            }

            Assert.DoesNotContain(generated[0], postOperaTokens);
        }
    }

    [Fact]
    public void Generate_avoids_negative_block_cooccurrence_with_weighted_tokens()
    {
        CountGraph sequential = new();
        sequential.Increment(MarkovTagModel.StartToken, "near", 100);
        sequential.Increment(MarkovTagModel.StartToken, "far", 100);

        CountGraph cooccurrence = new();
        cooccurrence.Increment("near-anchor", "near", 9);
        cooccurrence.Increment("near-anchor", "far", 1);
        cooccurrence.Increment("far-anchor", "near", 1);
        cooccurrence.Increment("far-anchor", "far", 9);

        MarkovTagModel model = new(sequential, cooccurrence);
        TagGenerationOptions balancedAvoid = new() {
            Count = 1,
            AvoidTokens = [
                new WeightedToken("near-anchor", 1.0),
                new WeightedToken("far-anchor", 1.0),
            ],
        };
        TagGenerationOptions nearHeavyAvoid = new() {
            Count = 1,
            AvoidTokens = [
                new WeightedToken("near-anchor", 2.0),
                new WeightedToken("far-anchor", 1.0),
            ],
        };

        double balancedNearRate = MeasureNearRate(model, balancedAvoid);
        double nearHeavyNearRate = MeasureNearRate(model, nearHeavyAvoid);

        Assert.True(nearHeavyNearRate < balancedNearRate);
    }

    [Fact]
    public void Generate_avoids_negative_block_cooccurrence()
    {
        CountGraph sequential = new();
        sequential.Increment(MarkovTagModel.StartToken, "near", 100);
        sequential.Increment(MarkovTagModel.StartToken, "far", 100);

        CountGraph cooccurrence = new();
        cooccurrence.Increment("avoid", "near", 9);
        cooccurrence.Increment("avoid", "far", 1);

        MarkovTagModel model = new(sequential, cooccurrence);
        TagGenerationOptions options = new() {
            Count = 1,
            AvoidTokens = [new WeightedToken("avoid", 1.0)],
        };

        int near = 0;
        int far = 0;
        for (int trial = 0; trial < 500; trial++) {
            IReadOnlyList<string> generated = model.Generate([], options, new Random(trial));
            if (generated.Count == 0) {
                continue;
            }

            if (string.Equals(generated[0], "near", StringComparison.Ordinal)) {
                near++;
            } else if (string.Equals(generated[0], "far", StringComparison.Ordinal)) {
                far++;
            }
        }

        Assert.True(near < far);
    }

    [Fact]
    public void Generate_stops_when_end_token_is_sampled()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["alpha beta", "alpha beta", "alpha beta"]);

        IReadOnlyList<string> generated = model.Generate(
            [],
            new TagGenerationOptions { Count = 100, Seed = 1 },
            new Random(1));

        Assert.Equal(["alpha", "beta"], generated);
    }

    [Fact]
    public void Generate_returns_empty_when_count_is_zero()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera"]);

        IReadOnlyList<string> generated = model.Generate([new WeightedToken("space")], new TagGenerationOptions { Count = 0 });

        Assert.Empty(generated);
    }

    [Fact]
    public void Generate_with_repetition_penalty_reduces_adjacent_repeats()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train([
            "tag tag tag tag tag tag tag tag",
            "tag tag tag tag tag tag tag tag",
            "tag tag tag tag tag tag tag tag",
            "tag tag tag tag tag tag tag tag",
        ]);

        int repeatsWithout = 0;
        int repeatsWith = 0;
        for (int trial = 0; trial < 200; trial++) {
            IReadOnlyList<string> without = model.Generate(
                [],
                new TagGenerationOptions { Count = 6, RepetitionPenalty = 1.0 },
                new Random(trial));
            IReadOnlyList<string> with = model.Generate(
                [],
                new TagGenerationOptions { Count = 6, RepetitionPenalty = 3.0 },
                new Random(trial));

            repeatsWithout += CountAdjacentRepeats(without);
            repeatsWith += CountAdjacentRepeats(with);
        }

        Assert.True(repeatsWith < repeatsWithout);
    }

    [Fact]
    public void Generate_repetition_penalty_skips_excluded_tokens()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train([
            "a a a a a a",
            "a a a a a a",
            "a a a a a a",
            "a a a a a a",
        ]);

        int repeatsExcluded = 0;
        int repeatsPenalized = 0;
        for (int trial = 0; trial < 200; trial++) {
            IReadOnlyList<string> excluded = model.Generate(
                [],
                new TagGenerationOptions {
                    Count = 6,
                    RepetitionPenalty = 5.0,
                    RepetitionExclusions = new HashSet<string>(StringComparer.Ordinal) { "a" },
                },
                new Random(trial));
            IReadOnlyList<string> penalized = model.Generate(
                [],
                new TagGenerationOptions { Count = 6, RepetitionPenalty = 5.0 },
                new Random(trial));

            repeatsExcluded += CountAdjacentRepeats(excluded);
            repeatsPenalized += CountAdjacentRepeats(penalized);
        }

        Assert.True(repeatsPenalized < repeatsExcluded);
    }

    private static double MeasureNearRate(MarkovTagModel model, TagGenerationOptions options) {
        int near = 0;
        int total = 0;
        for (int trial = 0; trial < 500; trial++) {
            IReadOnlyList<string> generated = model.Generate([], options, new Random(trial));
            if (generated.Count == 0) {
                continue;
            }

            total++;
            if (string.Equals(generated[0], "near", StringComparison.Ordinal)) {
                near++;
            }
        }

        Assert.True(total > 0);
        return (double)near / total;
    }

    private static int CountAdjacentRepeats(IReadOnlyList<string> tokens) {
        int count = 0;
        for (int i = 1; i < tokens.Count; i++) {
            if (string.Equals(tokens[i], tokens[i - 1], StringComparison.Ordinal)) {
                count++;
            }
        }

        return count;
    }
}
