namespace MarkovGen.Core;

public readonly record struct WeightedToken(string Token, double Weight = 1.0) {
    public static WeightedToken Parse(string value) {
        ArgumentNullException.ThrowIfNull(value);

        int separatorIndex = value.LastIndexOf('=');
        if (separatorIndex > 0 &&
            double.TryParse(
                value.AsSpan(separatorIndex + 1),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double weight)) {
            ValidateWeight(weight);
            return new WeightedToken(value[..separatorIndex], weight);
        }

        return new WeightedToken(value, 1.0);
    }

    public static IReadOnlyList<WeightedToken> ExpandTokenized(
        ITokenizer tokenizer,
        IReadOnlyList<string> entries) {
        ArgumentNullException.ThrowIfNull(tokenizer);
        ArgumentNullException.ThrowIfNull(entries);

        if (entries.Count == 0) {
            return [];
        }

        List<WeightedToken> weightedTokens = [];
        foreach (string entry in entries) {
            WeightedToken parsed = Parse(entry);
            foreach (string token in tokenizer.Tokenize(parsed.Token)) {
                if (token.Length == 0) {
                    continue;
                }

                weightedTokens.Add(new WeightedToken(token, parsed.Weight));
            }
        }

        return weightedTokens;
    }

    public static void ValidateWeight(double weight) {
        if (weight <= 0) {
            throw new ArgumentOutOfRangeException(nameof(weight), weight, "Weight must be positive.");
        }
    }
}
