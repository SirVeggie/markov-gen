namespace MarkovGen.Core;

public sealed class CorpusTokenResolver {
    private readonly HashSet<string> _vocabulary;
    private readonly Dictionary<string, List<string>> _strippedLookup;

    private CorpusTokenResolver(
        HashSet<string> vocabulary,
        Dictionary<string, List<string>> strippedLookup) {
        _vocabulary = vocabulary;
        _strippedLookup = strippedLookup;
    }

    public static CorpusTokenResolver Create(CountGraph cooccurrenceGraph) {
        ArgumentNullException.ThrowIfNull(cooccurrenceGraph);

        HashSet<string> vocabulary = new(StringComparer.Ordinal);
        foreach (string source in cooccurrenceGraph.Sources) {
            if (!string.Equals(source, MarkovTagModel.StartToken, StringComparison.Ordinal)) {
                vocabulary.Add(source);
            }
        }

        Dictionary<string, List<string>> strippedLookup = new(StringComparer.OrdinalIgnoreCase);
        foreach (string token in vocabulary) {
            string stripped = StripWhitespace(token);
            if (!strippedLookup.TryGetValue(stripped, out List<string>? matches)) {
                matches = [];
                strippedLookup[stripped] = matches;
            }

            matches.Add(token);
        }

        return new CorpusTokenResolver(vocabulary, strippedLookup);
    }

    public string Resolve(string input) {
        ArgumentNullException.ThrowIfNull(input);

        if (_vocabulary.Contains(input)) {
            return input;
        }

        string strippedInput = StripWhitespace(input);
        if (strippedInput.Length > 0 &&
            _strippedLookup.TryGetValue(strippedInput, out List<string>? candidates)) {
            return PickBestMatch(input, candidates);
        }

        if (strippedInput.Length == 0 || _vocabulary.Count == 0) {
            return input;
        }

        return FindClosestByEditDistance(strippedInput);
    }

    public IReadOnlyList<string> ResolveAll(IReadOnlyList<string> inputs) {
        ArgumentNullException.ThrowIfNull(inputs);

        if (inputs.Count == 0) {
            return [];
        }

        List<string> resolved = new(inputs.Count);
        foreach (string input in inputs) {
            resolved.Add(Resolve(input));
        }

        return resolved;
    }

    private string PickBestMatch(string input, IReadOnlyList<string> candidates) {
        string best = candidates[0];
        int bestDistance = LevenshteinDistance(input, best);

        for (int i = 1; i < candidates.Count; i++) {
            string candidate = candidates[i];
            int distance = LevenshteinDistance(input, candidate);
            if (distance < bestDistance ||
                (distance == bestDistance &&
                 string.Compare(candidate, best, StringComparison.Ordinal) < 0)) {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private string FindClosestByEditDistance(string strippedInput) {
        string normalizedInput = strippedInput.ToLowerInvariant();
        string best = _vocabulary.First();
        int bestDistance = LevenshteinDistance(
            normalizedInput,
            StripWhitespace(best).ToLowerInvariant());

        foreach (string candidate in _vocabulary) {
            int distance = LevenshteinDistance(
                normalizedInput,
                StripWhitespace(candidate).ToLowerInvariant());
            if (distance < bestDistance ||
                (distance == bestDistance &&
                 string.Compare(candidate, best, StringComparison.Ordinal) < 0)) {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    internal static string StripWhitespace(string value) {
        if (value.Length == 0) {
            return value;
        }

        return string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
    }

    internal static int LevenshteinDistance(string left, string right) {
        if (left.Length == 0) {
            return right.Length;
        }

        if (right.Length == 0) {
            return left.Length;
        }

        int[] previous = new int[right.Length + 1];
        int[] current = new int[right.Length + 1];

        for (int j = 0; j <= right.Length; j++) {
            previous[j] = j;
        }

        for (int i = 1; i <= left.Length; i++) {
            current[0] = i;

            for (int j = 1; j <= right.Length; j++) {
                int substitutionCost = left[i - 1] == right[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + substitutionCost);
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }
}
