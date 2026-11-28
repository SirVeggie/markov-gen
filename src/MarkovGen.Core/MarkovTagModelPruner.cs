namespace MarkovGen.Core;

public sealed record MarkovTagModelPruneResult(
    MarkovTagModel Model,
    int RareTokensRemoved,
    int DeadEndTokensRemoved,
    int ListedTokensRemoved = 0,
    IReadOnlyList<string>? ListedTokensNotFound = null,
    int UnreachableTokensRemoved = 0);

public static class MarkovTagModelPruner {
    /// <summary>
    /// Removes tokens that occur fewer than <paramref name="minCount"/> times, along with every edge
    /// touching them in both graphs. Kept tokens whose only successors were removed would become dead
    /// ends (generation would stop mid-sequence without sampling &lt;END&gt;), so they are removed as well,
    /// repeating until no dead ends remain. &lt;START&gt; and &lt;END&gt; are never removed.
    /// Tokens in <paramref name="removeTokens"/> are removed whatever their count. Finally, tokens that
    /// can no longer be reached from &lt;START&gt; are removed, since generation can never produce them.
    /// </summary>
    public static MarkovTagModelPruneResult Prune(
        MarkovTagModel model,
        int minCount,
        IEnumerable<string>? removeTokens = null) {
        ArgumentNullException.ThrowIfNull(model);
        if (minCount < 1) {
            throw new ArgumentOutOfRangeException(nameof(minCount), "Minimum count must be at least 1.");
        }

        CountGraph sequential = model.SequentialGraph;
        Dictionary<string, int> occurrences = CountOccurrences(sequential);

        HashSet<string> removed = new(StringComparer.Ordinal);
        foreach ((string token, int count) in occurrences) {
            if (count < minCount && !IsSpecial(token)) {
                removed.Add(token);
            }
        }

        int rareTokensRemoved = removed.Count;
        int listedTokensRemoved = 0;
        List<string> listedTokensNotFound = [];
        foreach (string token in removeTokens ?? []) {
            if (IsSpecial(token)) {
                throw new ArgumentException($"{token} cannot be removed.", nameof(removeTokens));
            }

            if (!occurrences.ContainsKey(token)) {
                listedTokensNotFound.Add(token);
            } else if (removed.Add(token)) {
                listedTokensRemoved++;
            }
        }

        int removedBeforeDeadEnds = removed.Count;
        bool changed = removed.Count > 0;
        while (changed) {
            changed = false;
            foreach (string source in sequential.Sources) {
                if (removed.Contains(source)) {
                    continue;
                }

                IReadOnlyDictionary<string, int> targets = sequential.GetCounts(source);
                if (targets.Count == 0 || targets.Keys.Any(target => !removed.Contains(target))) {
                    continue;
                }

                if (IsSpecial(source)) {
                    throw new InvalidOperationException(
                        $"Pruning with minimum count {minCount} would leave {source} without successors.");
                }

                removed.Add(source);
                changed = true;
            }
        }

        int removedBeforeUnreachable = removed.Count;
        HashSet<string> reachable = FindReachable(sequential, removed);
        foreach (string token in occurrences.Keys) {
            if (!reachable.Contains(token) && !IsSpecial(token)) {
                removed.Add(token);
            }
        }

        MarkovTagModel pruned = new(
            Filter(sequential, removed),
            Filter(model.CooccurrenceGraph, removed));
        return new MarkovTagModelPruneResult(
            pruned,
            rareTokensRemoved,
            removedBeforeUnreachable - removedBeforeDeadEnds,
            listedTokensRemoved,
            listedTokensNotFound,
            removed.Count - removedBeforeUnreachable);
    }

    /// <summary>
    /// Tokens the generator can reach by walking kept sequential edges from &lt;START&gt;. Removing the
    /// rest cannot create dead ends: a reachable token with an edge to a token makes that token reachable.
    /// </summary>
    private static HashSet<string> FindReachable(CountGraph sequential, HashSet<string> removed) {
        HashSet<string> reachable = new(StringComparer.Ordinal) { MarkovTagModel.StartToken };
        Stack<string> pending = new([MarkovTagModel.StartToken]);
        while (pending.Count > 0) {
            foreach (string target in sequential.GetCounts(pending.Pop()).Keys) {
                if (!removed.Contains(target) && reachable.Add(target)) {
                    pending.Push(target);
                }
            }
        }

        return reachable;
    }

    /// <summary>
    /// A token's occurrence count is the sum of its outgoing sequential edges. Tokens with no outgoing
    /// edges (only &lt;END&gt;) use their incoming edges instead.
    /// </summary>
    private static Dictionary<string, int> CountOccurrences(CountGraph sequential) {
        Dictionary<string, int> outgoing = new(StringComparer.Ordinal);
        Dictionary<string, int> incoming = new(StringComparer.Ordinal);
        foreach ((string source, string target, int count) in sequential.EnumerateEdges()) {
            outgoing.TryGetValue(source, out int currentOut);
            outgoing[source] = currentOut + count;
            incoming.TryGetValue(target, out int currentIn);
            incoming[target] = currentIn + count;
        }

        foreach ((string token, int count) in incoming) {
            outgoing.TryAdd(token, count);
        }

        return outgoing;
    }

    private static CountGraph Filter(CountGraph graph, HashSet<string> removed) {
        return CountGraph.FromEdges(graph.EnumerateEdges()
            .Where(edge => !removed.Contains(edge.Source) && !removed.Contains(edge.Target)));
    }

    private static bool IsSpecial(string token) {
        return string.Equals(token, MarkovTagModel.StartToken, StringComparison.Ordinal) ||
            string.Equals(token, MarkovTagModel.EndToken, StringComparison.Ordinal);
    }
}
