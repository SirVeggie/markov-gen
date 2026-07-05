namespace MarkovGen.Core;

internal static class TextMatchCleaner {
    public static string Clean(string text, IReadOnlyList<CleanupRulePattern> cleanupRules) {
        if (cleanupRules.Count == 0 || text.Length == 0) {
            return text;
        }

        string result = text;
        foreach (CleanupRulePattern rule in cleanupRules) {
            result = rule.Regex.Replace(result, rule.Replacement);
        }

        return result;
    }
}

internal static class TokenizerPreprocessor {
    public static string PrepareForTokenization(
        string text,
        IReadOnlyList<CleanupRulePattern> cleanupRules) {
        if (string.IsNullOrEmpty(text)) {
            return text;
        }

        string normalized = NormalizeLineEndings(text);
        string lowercased = normalized.ToLowerInvariant();
        string prepared = TextMatchCleaner.Clean(lowercased, cleanupRules);
        return prepared.Trim();
    }

    internal static string NormalizeLineEndings(string text) {
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }
}
