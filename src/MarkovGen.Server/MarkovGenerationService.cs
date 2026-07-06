using MarkovGen.Core;

namespace MarkovGen.Server;

public sealed class MarkovGenerationService {
    private readonly LoadedMarkovTagModel _loaded;
    private readonly ServerOptions _options;

    public MarkovGenerationService(LoadedMarkovTagModel loaded, ServerOptions options) {
        _loaded = loaded;
        _options = options;
    }

    public GenerateResponse Generate(GenerateRequest request) {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<WeightedToken> inputTokens = _loaded.Model.ResolveGuidanceTokens(
            ToWeightedTokens(request.Input));
        IReadOnlyList<WeightedToken> avoidTokens = _loaded.Model.ResolveGuidanceTokens(
            ToWeightedTokens(request.Avoid));
        double temperature = request.Temperature ?? _loaded.Temperature;
        if (temperature <= 0) {
            throw new ArgumentOutOfRangeException(
                nameof(request.Temperature),
                temperature,
                "Temperature must be positive.");
        }

        double repetitionPenalty = request.RepetitionPenalty ?? 1.0;
        if (repetitionPenalty < 1.0) {
            throw new ArgumentOutOfRangeException(
                nameof(request.RepetitionPenalty),
                repetitionPenalty,
                "Repetition penalty must be at least 1.0.");
        }

        TokenizerGrammar grammar = TokenizerGrammar.Parse(_loaded.Grammar);
        HashSet<string> repetitionExclusions = grammar.RepetitionExclusions
            .ToHashSet(StringComparer.Ordinal);

        TagGenerationOptions generationOptions = new() {
            Count = request.Count ?? _options.DefaultCount,
            Seed = request.Seed,
            Temperature = temperature,
            RepetitionPenalty = repetitionPenalty,
            RepetitionExclusions = repetitionExclusions,
            AvoidTokens = avoidTokens,
        };

        IReadOnlyList<string> generated = _loaded.Model.Generate(inputTokens, generationOptions);
        TagOutputFormat format = ResolveFormat(request.Format);

        return new GenerateResponse {
            Tokens = generated,
            Text = format.FormatTokens(generated),
            Temperature = temperature,
            RepetitionPenalty = repetitionPenalty,
        };
    }

    private static IReadOnlyList<WeightedToken> ToWeightedTokens(
        IReadOnlyList<WeightedTokenRequest> tokens) {
        if (tokens.Count == 0) {
            return [];
        }

        WeightedToken[] weighted = new WeightedToken[tokens.Count];
        for (int i = 0; i < tokens.Count; i++) {
            WeightedTokenRequest token = tokens[i];
            WeightedToken.ValidateWeight(token.Weight);
            weighted[i] = new WeightedToken(token.Token, token.Weight);
        }

        return weighted;
    }

    private TagOutputFormat ResolveFormat(string? format) {
        if (string.IsNullOrWhiteSpace(format)) {
            return _loaded.OutputFormat;
        }

        return TagOutputFormatExtensions.ParseMetaValue(format);
    }
}
