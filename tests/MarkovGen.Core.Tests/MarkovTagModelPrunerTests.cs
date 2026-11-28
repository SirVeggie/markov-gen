using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class MarkovTagModelPrunerTests
{
    [Fact]
    public void Prune_removes_rare_tokens_from_both_graphs()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera", "space opera", "space comet"]);

        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, 2);

        Assert.Equal(1, result.RareTokensRemoved);
        Assert.Equal(0, result.DeadEndTokensRemoved);
        Assert.DoesNotContain("comet", result.Model.SequentialGraph.GetCounts("space").Keys);
        Assert.DoesNotContain("comet", result.Model.SequentialGraph.Sources);
        Assert.DoesNotContain("comet", result.Model.CooccurrenceGraph.GetCounts("space").Keys);
        Assert.DoesNotContain("comet", result.Model.CooccurrenceGraph.Sources);
        Assert.Equal(2, result.Model.SequentialGraph.GetCounts("space")["opera"]);
        Assert.Equal(3, result.Model.SequentialGraph.GetCounts(MarkovTagModel.StartToken)["space"]);
        Assert.Equal(3, result.Model.CooccurrenceGraph.GetCounts("space")[MarkovTagModel.EndToken]);
    }

    [Fact]
    public void Prune_removes_tokens_left_without_successors()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train([
            "kuroi nyan",
            "kuroi susumu",
            "kuroi isao",
            "space opera",
            "space opera",
        ]);

        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, 2);

        Assert.Equal(3, result.RareTokensRemoved);
        Assert.Equal(1, result.DeadEndTokensRemoved);
        Assert.DoesNotContain("kuroi", result.Model.SequentialGraph.GetCounts(MarkovTagModel.StartToken).Keys);
        Assert.DoesNotContain("kuroi", result.Model.CooccurrenceGraph.Sources);
        foreach (string source in result.Model.SequentialGraph.Sources)
        {
            Assert.NotEmpty(result.Model.SequentialGraph.GetCounts(source));
        }
    }

    [Fact]
    public void Prune_removes_listed_tokens_whatever_their_count()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera", "space opera", "space comet"]);

        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, 1, ["opera", "nebula"]);

        Assert.Equal(0, result.RareTokensRemoved);
        Assert.Equal(1, result.ListedTokensRemoved);
        Assert.Equal(["nebula"], result.ListedTokensNotFound);
        Assert.DoesNotContain("opera", result.Model.SequentialGraph.GetCounts("space").Keys);
        Assert.DoesNotContain("opera", result.Model.CooccurrenceGraph.Sources);
        Assert.Equal(1, result.Model.SequentialGraph.GetCounts("space")["comet"]);
    }

    [Fact]
    public void Prune_removes_tokens_unreachable_from_start()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["gate nebula", "gate nebula", "space opera"]);

        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, 1, ["gate"]);

        Assert.Equal(1, result.ListedTokensRemoved);
        Assert.Equal(1, result.UnreachableTokensRemoved);
        Assert.DoesNotContain("nebula", result.Model.SequentialGraph.Sources);
        Assert.DoesNotContain("nebula", result.Model.CooccurrenceGraph.Sources);
        Assert.Contains("opera", result.Model.SequentialGraph.Sources);
    }

    [Fact]
    public void Prune_rejects_listed_special_tokens()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera"]);

        Assert.Throws<ArgumentException>(() => MarkovTagModelPruner.Prune(model, 1, [MarkovTagModel.EndToken]));
    }

    [Fact]
    public void Prune_keeps_start_and_end_tokens()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera", "space opera"]);

        MarkovTagModelPruneResult result = MarkovTagModelPruner.Prune(model, 2);

        Assert.Equal(0, result.RareTokensRemoved);
        Assert.Contains(MarkovTagModel.EndToken, result.Model.SequentialGraph.GetCounts("opera").Keys);
        Assert.Equal(
            ["space", "opera"],
            result.Model.Generate([], new TagGenerationOptions { Count = 5 }, new Random(1)));
    }

    [Fact]
    public void Prune_rejects_threshold_that_leaves_start_without_successors()
    {
        MarkovTagTrainer trainer = new();
        MarkovTagModel model = trainer.Train(["space opera"]);

        Assert.Throws<InvalidOperationException>(() => MarkovTagModelPruner.Prune(model, 2));
    }
}
