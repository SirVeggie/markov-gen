using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class WeightedSamplerTests
{
    [Fact]
    public void Sample_returns_only_weighted_outcomes()
    {
        Dictionary<string, double> distribution = new(StringComparer.Ordinal)
        {
            ["always"] = 1.0,
            ["never"] = 0.0,
        };

        Random random = new(123);

        for (int i = 0; i < 10; i++)
        {
            Assert.Equal("always", WeightedSampler.Sample(distribution, random));
        }
    }

    [Fact]
    public void Sample_returns_null_for_empty_distribution()
    {
        Dictionary<string, double> distribution = new(StringComparer.Ordinal);

        Assert.Null(WeightedSampler.Sample(distribution, new Random(1)));
    }
}
