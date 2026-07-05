using MarkovGen.Core;

namespace MarkovGen.Server;

public sealed class ServerOptions {
    public const string SectionName = "MarkovGen";

    public string ModelPath { get; init; } = MarkovTagModelStore.DefaultModelPath;
    public int DefaultCount { get; init; } = 5;
    public double DefaultTemperature { get; init; } = 1.0;
}
