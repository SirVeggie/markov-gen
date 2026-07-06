namespace MarkovGen.Core;

public sealed class TagGenerationOptions {
    private static readonly HashSet<string> EmptyRepetitionExclusions = new(StringComparer.Ordinal);

    /// <summary>Maximum number of tokens to generate. Generation may stop earlier when <see cref="MarkovTagModel.EndToken"/> is sampled.</summary>
    public int Count { get; init; } = 5;
    public long? Seed { get; init; }
    public double Temperature { get; init; } = 1.0;
    /// <summary>Divide weights of already-generated tokens by this factor. 1.0 disables repetition penalty.</summary>
    public double RepetitionPenalty { get; init; } = 1.0;
    public IReadOnlySet<string> RepetitionExclusions { get; init; } = EmptyRepetitionExclusions;
    public IReadOnlyList<WeightedToken> AvoidTokens { get; init; } = [];
}
