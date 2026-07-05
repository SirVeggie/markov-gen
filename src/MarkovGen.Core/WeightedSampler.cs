namespace MarkovGen.Core;

public static class WeightedSampler {
    public static string? Sample(IReadOnlyDictionary<string, double> distribution, Random random) {
        ArgumentNullException.ThrowIfNull(random);

        if (distribution.Count == 0) {
            return null;
        }

        double total = distribution.Values.Sum();
        if (total <= 0) {
            return null;
        }

        double threshold = random.NextDouble() * total;
        double cumulative = 0;

        foreach (KeyValuePair<string, double> entry in distribution.OrderBy(static pair => pair.Key, StringComparer.Ordinal)) {
            cumulative += entry.Value;
            if (threshold <= cumulative) {
                return entry.Key;
            }
        }

        return distribution.Keys.Last();
    }
}
