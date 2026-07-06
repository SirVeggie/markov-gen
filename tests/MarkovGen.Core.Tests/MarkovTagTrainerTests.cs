using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class MarkovTagTrainerTests
{
    [Fact]
    public void Train_builds_sequential_and_cooccurrence_graphs()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera stars", "space travel galaxy"]);

        IReadOnlyDictionary<string, double> startDistribution = model.SequentialGraph.GetNormalized(MarkovTagModel.StartToken);
        Assert.Contains("space", startDistribution.Keys);

        IReadOnlyDictionary<string, double> spaceCooccurrence = model.CooccurrenceGraph.GetNormalized("space");
        Assert.Contains("opera", spaceCooccurrence.Keys);
        Assert.Contains("stars", spaceCooccurrence.Keys);
        Assert.Contains("travel", spaceCooccurrence.Keys);
        Assert.Contains("galaxy", spaceCooccurrence.Keys);
        Assert.Contains(MarkovTagModel.EndToken, spaceCooccurrence.Keys);
        Assert.Contains("space", spaceCooccurrence.Keys);

        IReadOnlyDictionary<string, double> endFromStars = model.SequentialGraph.GetNormalized("stars");
        Assert.Contains(MarkovTagModel.EndToken, endFromStars.Keys);
    }

    [Fact]
    public void TrainCooccurrence_includes_self_and_duplicate_occurrences()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["dragon dragon wolf"]);

        IReadOnlyDictionary<string, int> dragonCounts = model.CooccurrenceGraph.GetCounts("dragon");
        Assert.Equal(4, dragonCounts["dragon"]);
        Assert.Equal(2, dragonCounts["wolf"]);
        Assert.Equal(2, dragonCounts[MarkovTagModel.EndToken]);
    }

    [Fact]
    public void BuildBlockBias_includes_seed_token_from_self_cooccurrence()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["dragon scales"]);

        IReadOnlyDictionary<string, double> blockBias = model.BuildBlockBias([new WeightedToken("dragon")]);

        Assert.Contains("dragon", blockBias.Keys);
        Assert.True(blockBias["dragon"] > 0);
    }

    [Fact]
    public void BuildBlockBias_scales_seed_token_contribution_by_weight()
    {
        CountGraph cooccurrence = new();
        cooccurrence.Increment("strong", "target", 9);
        cooccurrence.Increment("strong", "other", 1);
        cooccurrence.Increment("weak", "target", 1);
        cooccurrence.Increment("weak", "other", 9);

        MarkovTagModel model = new(new CountGraph(), cooccurrence);

        IReadOnlyDictionary<string, double> balanced = model.BuildBlockBias([
            new WeightedToken("strong", 1.0),
            new WeightedToken("weak", 1.0),
        ]);
        IReadOnlyDictionary<string, double> weightedStrong = model.BuildBlockBias([
            new WeightedToken("strong", 2.0),
            new WeightedToken("weak", 1.0),
        ]);

        Assert.Equal(0.5, balanced["target"], precision: 5);
        Assert.True(weightedStrong["target"] > balanced["target"]);
        Assert.True(weightedStrong["other"] < balanced["other"]);
        Assert.Equal(1.0, weightedStrong.Values.Sum(), precision: 5);
    }

    [Fact]
    public void BuildBlockBias_sums_seed_token_cooccurrence_counts()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera stars", "space travel galaxy"]);

        IReadOnlyDictionary<string, double> blockBias = model.BuildBlockBias([
            new WeightedToken("space"),
            new WeightedToken("opera"),
        ]);

        Assert.Equal(
            [
                MarkovTagModel.EndToken,
                "galaxy",
                "opera",
                "space",
                "stars",
                "travel",
            ],
            blockBias.Keys.OrderBy(static key => key, StringComparer.Ordinal));
        Assert.Equal(1.0, blockBias.Values.Sum(), precision: 5);
    }

    [Fact]
    public void Train_reports_progress_for_each_block()
    {
        CollectingTrainingProgress progress = new();
        MarkovTagTrainer trainer = new();

        trainer.Train(["alpha beta", "gamma delta"], progress);

        Assert.Equal([new TrainingProgress(1, 2), new TrainingProgress(2, 2)], progress.Reports);
    }

    private sealed class CollectingTrainingProgress : IProgress<TrainingProgress>
    {
        public List<TrainingProgress> Reports { get; } = [];

        public void Report(TrainingProgress value) {
            Reports.Add(value);
        }
    }
}
