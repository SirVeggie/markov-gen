namespace MarkovGen.Core;

public sealed class MarkovTagModel {
    internal const string StartToken = "<START>";
    internal const string EndToken = "<END>";

    internal MarkovTagModel(CountGraph sequentialGraph, CountGraph cooccurrenceGraph) {
        SequentialGraph = sequentialGraph;
        CooccurrenceGraph = cooccurrenceGraph;
    }

    internal CountGraph SequentialGraph { get; }
    internal CountGraph CooccurrenceGraph { get; }

    private CorpusTokenResolver? _inputTokenResolver;

    public IReadOnlyList<WeightedToken> ResolveGuidanceTokens(IReadOnlyList<WeightedToken> guidanceTokens) {
        ArgumentNullException.ThrowIfNull(guidanceTokens);

        if (guidanceTokens.Count == 0) {
            return [];
        }

        CorpusTokenResolver resolver = _inputTokenResolver ??=
            CorpusTokenResolver.Create(CooccurrenceGraph);

        WeightedToken[] resolved = new WeightedToken[guidanceTokens.Count];
        for (int i = 0; i < guidanceTokens.Count; i++) {
            WeightedToken weighted = guidanceTokens[i];
            WeightedToken.ValidateWeight(weighted.Weight);
            resolved[i] = new WeightedToken(resolver.Resolve(weighted.Token), weighted.Weight);
        }

        return resolved;
    }

    public IReadOnlyList<string> Generate(
        IReadOnlyList<WeightedToken> inputTokens,
        TagGenerationOptions options,
        Random? random = null) {
        ArgumentNullException.ThrowIfNull(inputTokens);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Count <= 0) {
            return [];
        }

        Random rng = random ?? (options.Seed.HasValue ? SeededRandom.Create(options.Seed.Value) : Random.Shared);
        IReadOnlyDictionary<string, double> blockBias = BuildBlockBias(inputTokens);
        IReadOnlyDictionary<string, double> avoidanceBias = BuildBlockBias(options.AvoidTokens);

        List<string> generated = new(options.Count);
        string? currentToken = null;

        for (int i = 0; i < options.Count; i++) {
            IReadOnlyDictionary<string, double> markovDistribution = currentToken is null
                ? SequentialGraph.GetNormalized(StartToken)
                : SequentialGraph.GetNormalized(currentToken);

            markovDistribution = ApplyTemperature(markovDistribution, options.Temperature);

            IReadOnlyDictionary<string, double> merged =
                ProbabilityMath.Merge(markovDistribution, blockBias);
            merged = ProbabilityMath.ApplyAvoidancePenalty(merged, avoidanceBias);
            merged = ProbabilityMath.ApplyRepetitionPenalty(
                merged,
                generated,
                options.RepetitionPenalty,
                options.RepetitionExclusions);
            string? nextToken = WeightedSampler.Sample(merged, rng);

            if (nextToken is null || string.Equals(nextToken, EndToken, StringComparison.Ordinal)) {
                break;
            }

            generated.Add(nextToken);
            currentToken = nextToken;
        }

        return generated;
    }

    internal IReadOnlyDictionary<string, double> BuildBlockBias(IReadOnlyList<WeightedToken> inputTokens) {
        if (inputTokens.Count == 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        IEnumerable<(IReadOnlyDictionary<string, int> Counts, double Weight)> weightedCountMaps = inputTokens
            .Select(weighted => (CooccurrenceGraph.GetCounts(weighted.Token), weighted.Weight))
            .Where(entry => entry.Item1.Count > 0);

        return ProbabilityMath.Normalize(ProbabilityMath.AddWeightedCounts(weightedCountMaps));
    }

    private static Dictionary<string, double> ApplyTemperature(
        IReadOnlyDictionary<string, double> distribution,
        double temperature) {
        if (temperature <= 0) {
            throw new ArgumentOutOfRangeException(nameof(temperature), "Temperature must be positive.");
        }

        if (Math.Abs(temperature - 1.0) < double.Epsilon) {
            return distribution.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }

        Dictionary<string, double> adjusted = distribution.ToDictionary(
            pair => pair.Key,
            pair => Math.Pow(pair.Value, 1.0 / temperature),
            StringComparer.Ordinal);

        return ProbabilityMath.Normalize(adjusted);
    }
}
