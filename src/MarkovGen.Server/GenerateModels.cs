namespace MarkovGen.Server;

public sealed class WeightedTokenRequest {
    public required string Token { get; init; }
    public double Weight { get; init; } = 1.0;
}

public sealed class GenerateRequest {
    public IReadOnlyList<WeightedTokenRequest> Input { get; init; } = [];
    public IReadOnlyList<WeightedTokenRequest> Avoid { get; init; } = [];
    public int? Count { get; init; }
    public long? Seed { get; init; }
    public double? Temperature { get; init; }
    public double? RepetitionPenalty { get; init; }
    public string? Format { get; init; }
}

public sealed class GenerateResponse {
    public required IReadOnlyList<string> Tokens { get; init; }
    public required string Text { get; init; }
    public required double Temperature { get; init; }
    public required double RepetitionPenalty { get; init; }
}
