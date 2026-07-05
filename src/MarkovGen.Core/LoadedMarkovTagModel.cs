namespace MarkovGen.Core;

public sealed record LoadedMarkovTagModel(
    MarkovTagModel Model,
    TokenizationStrategy TokenizationStrategy,
    string Grammar = "",
    TagOutputFormat OutputFormat = TagOutputFormat.Plain,
    double Temperature = 1.0);
