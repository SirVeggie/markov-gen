namespace MarkovGen.Server;

public sealed class GenerateRequest {
    public IReadOnlyList<string> Input { get; init; } = [];
    public IReadOnlyList<string> Avoid { get; init; } = [];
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
