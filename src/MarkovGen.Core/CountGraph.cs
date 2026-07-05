namespace MarkovGen.Core;

public sealed class CountGraph {
    private readonly Dictionary<string, Dictionary<string, int>> _counts = new(StringComparer.Ordinal);

    public void Increment(string source, string target, int amount = 1) {
        if (amount <= 0) {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");
        }

        if (!_counts.TryGetValue(source, out Dictionary<string, int>? targets)) {
            targets = new Dictionary<string, int>(StringComparer.Ordinal);
            _counts[source] = targets;
        }

        targets.TryGetValue(target, out int current);
        targets[target] = current + amount;
    }

    public IReadOnlyDictionary<string, int> GetCounts(string source) {
        if (_counts.TryGetValue(source, out Dictionary<string, int>? targets)) {
            return targets;
        }

        return EmptyCounts;
    }

    public IReadOnlyDictionary<string, double> GetNormalized(string source) {
        return ProbabilityMath.Normalize(GetCounts(source));
    }

    public IEnumerable<string> Sources => _counts.Keys;

    public IEnumerable<(string Source, string Target, int Count)> EnumerateEdges() {
        foreach ((string source, Dictionary<string, int> targets) in _counts) {
            foreach ((string target, int count) in targets) {
                yield return (source, target, count);
            }
        }
    }

    public static CountGraph FromEdges(IEnumerable<(string Source, string Target, int Count)> edges) {
        ArgumentNullException.ThrowIfNull(edges);

        CountGraph graph = new();
        foreach ((string source, string target, int count) in edges) {
            graph.Increment(source, target, count);
        }

        return graph;
    }

    private static readonly IReadOnlyDictionary<string, int> EmptyCounts =
        new Dictionary<string, int>(StringComparer.Ordinal);
}
