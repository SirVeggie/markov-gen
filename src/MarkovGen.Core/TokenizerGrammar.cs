using System.Text.RegularExpressions;

namespace MarkovGen.Core;

public sealed record CleanupRule(string Pattern, string Replacement);

public sealed class TokenizerGrammar {
    private const string CleanupSectionHeader = "[CLEANUP_TEXT]";
    private const string CustomTokensSectionHeader = "[CUSTOM_TOKENS]";
    private const string RepetitionExclusionsSectionHeader = "[REPETITION_EXCLUSIONS]";
    private const string CleanupReplacementSeparator = " => ";

    public static TokenizerGrammar Empty { get; } = new([], [], []);

    public TokenizerGrammar(
        IReadOnlyList<CleanupRule> cleanupRules,
        IReadOnlyList<string> customTokenPatterns,
        IReadOnlyList<string> repetitionExclusions) {
        CleanupRules = cleanupRules;
        CustomTokenPatterns = customTokenPatterns;
        RepetitionExclusions = repetitionExclusions;
    }

    public IReadOnlyList<CleanupRule> CleanupRules { get; }
    public IReadOnlyList<string> CustomTokenPatterns { get; }
    public IReadOnlyList<string> RepetitionExclusions { get; }

    public static TokenizerGrammar Parse(string? grammarText) {
        if (string.IsNullOrWhiteSpace(grammarText)) {
            return Empty;
        }

        List<CleanupRule> cleanupRules = [];
        List<string> customTokenPatterns = [];
        List<string> repetitionExclusions = [];
        GrammarSection section = GrammarSection.None;

        foreach (string rawLine in grammarText.Split('\n')) {
            string line = rawLine.TrimEnd('\r');
            if (line.Length == 0) {
                continue;
            }

            if (line.Equals(CleanupSectionHeader, StringComparison.Ordinal)) {
                section = GrammarSection.Cleanup;
                continue;
            }

            if (line.Equals(CustomTokensSectionHeader, StringComparison.Ordinal)) {
                section = GrammarSection.CustomTokens;
                continue;
            }

            if (line.Equals(RepetitionExclusionsSectionHeader, StringComparison.Ordinal)) {
                section = GrammarSection.RepetitionExclusions;
                continue;
            }

            switch (section) {
            case GrammarSection.Cleanup:
                cleanupRules.Add(ParseCleanupLine(line));
                break;
            case GrammarSection.CustomTokens:
                customTokenPatterns.Add(line);
                break;
            case GrammarSection.RepetitionExclusions:
                repetitionExclusions.Add(UnescapeGrammarLiteral(line));
                break;
            case GrammarSection.None:
                break;
            default:
                throw new InvalidOperationException($"Unhandled grammar section: {section}.");
            }
        }

        return new TokenizerGrammar(cleanupRules, customTokenPatterns, repetitionExclusions);
    }

    public static TokenizerGrammar LoadFromFile(string path) {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Parse(File.ReadAllText(path));
    }

    internal static CleanupRule ParseCleanupLine(string line) {
        int separatorIndex = line.IndexOf(CleanupReplacementSeparator, StringComparison.Ordinal);
        if (separatorIndex < 0) {
            return new CleanupRule(line, string.Empty);
        }

        string pattern = line[..separatorIndex];
        string replacement = UnescapeGrammarLiteral(
            line[(separatorIndex + CleanupReplacementSeparator.Length)..]);
        return new CleanupRule(pattern, replacement);
    }

    internal static string UnescapeGrammarLiteral(string value) {
        if (value.Length == 0) {
            return value;
        }

        return Regex.Unescape(value);
    }

    private enum GrammarSection {
        None,
        Cleanup,
        CustomTokens,
        RepetitionExclusions,
    }
}
