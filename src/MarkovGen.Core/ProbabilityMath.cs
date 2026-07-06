namespace MarkovGen.Core;

public static class ProbabilityMath {
    public static Dictionary<string, double> Normalize(IReadOnlyDictionary<string, int> counts) {
        if (counts.Count == 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        double total = counts.Values.Sum();
        if (total <= 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        return counts.ToDictionary(
            pair => pair.Key,
            pair => pair.Value / total,
            StringComparer.Ordinal);
    }

    public static Dictionary<string, double> Normalize(IReadOnlyDictionary<string, double> weights) {
        if (weights.Count == 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        double total = weights.Values.Sum();
        if (total <= 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        return weights.ToDictionary(
            pair => pair.Key,
            pair => pair.Value / total,
            StringComparer.Ordinal);
    }

    public static Dictionary<string, int> AddCounts(
        IEnumerable<IReadOnlyDictionary<string, int>> countMaps) {
        Dictionary<string, int> combined = new(StringComparer.Ordinal);

        foreach (IReadOnlyDictionary<string, int> counts in countMaps) {
            if (counts.Count == 0) {
                continue;
            }

            foreach ((string key, int value) in counts) {
                combined.TryGetValue(key, out int current);
                combined[key] = current + value;
            }
        }

        return combined;
    }

    public static Dictionary<string, double> AddWeightedCounts(
        IEnumerable<(IReadOnlyDictionary<string, int> Counts, double Weight)> weightedCountMaps) {
        Dictionary<string, double> combined = new(StringComparer.Ordinal);

        foreach ((IReadOnlyDictionary<string, int> counts, double weight) in weightedCountMaps) {
            if (counts.Count == 0 || weight <= 0) {
                continue;
            }

            foreach ((string key, int value) in counts) {
                combined.TryGetValue(key, out double current);
                combined[key] = current + value * weight;
            }
        }

        return combined;
    }

    public static Dictionary<string, double> Multiply(
        IEnumerable<IReadOnlyDictionary<string, double>> distributions) {
        Dictionary<string, double>? combined = null;

        foreach (IReadOnlyDictionary<string, double> distribution in distributions) {
            if (distribution.Count == 0) {
                continue;
            }

            if (combined is null) {
                combined = distribution.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.Ordinal);
                continue;
            }

            HashSet<string> keys = combined.Keys
                .Intersect(distribution.Keys, StringComparer.Ordinal)
                .ToHashSet(StringComparer.Ordinal);

            Dictionary<string, double> next = new(StringComparer.Ordinal);
            foreach (string key in keys) {
                next[key] = combined[key] * distribution[key];
            }

            combined = next;
        }

        return combined ?? new Dictionary<string, double>(StringComparer.Ordinal);
    }

    public static Dictionary<string, double> Merge(
        IReadOnlyDictionary<string, double> left,
        IReadOnlyDictionary<string, double> right) {
        if (left.Count == 0) {
            return right.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }

        if (right.Count == 0) {
            return left.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }

        return Normalize(Multiply([left, right]));
    }

    public static Dictionary<string, double> ApplyAvoidancePenalty(
        IReadOnlyDictionary<string, double> distribution,
        IReadOnlyDictionary<string, double> avoidanceBias) {
        if (distribution.Count == 0) {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        if (avoidanceBias.Count == 0) {
            return distribution.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }

        Dictionary<string, double> adjusted = new(StringComparer.Ordinal);
        foreach ((string key, double value) in distribution) {
            if (avoidanceBias.TryGetValue(key, out double avoidanceWeight)) {
                adjusted[key] = value / Math.Pow(2.0, avoidanceWeight);
            } else {
                adjusted[key] = value;
            }
        }

        return Normalize(adjusted);
    }

    public static Dictionary<string, double> ApplyRepetitionPenalty(
        IReadOnlyDictionary<string, double> distribution,
        IReadOnlyList<string> generatedTokens,
        double repetitionPenalty,
        IReadOnlySet<string> exclusions) {
        if (repetitionPenalty <= 1.0 + double.Epsilon || generatedTokens.Count == 0) {
            return distribution.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }

        Dictionary<string, int> occurrenceCounts = new(StringComparer.Ordinal);
        foreach (string token in generatedTokens) {
            occurrenceCounts.TryGetValue(token, out int count);
            occurrenceCounts[token] = count + 1;
        }

        Dictionary<string, double> adjusted = new(StringComparer.Ordinal);
        foreach ((string key, double value) in distribution) {
            if (occurrenceCounts.TryGetValue(key, out int occurrences) && !exclusions.Contains(key)) {
                adjusted[key] = value / Math.Pow(repetitionPenalty, occurrences);
            } else {
                adjusted[key] = value;
            }
        }

        return Normalize(adjusted);
    }
}
