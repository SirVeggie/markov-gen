using System.Text.RegularExpressions;

namespace MarkovGen.Core;

public sealed class CleanupRulePattern {
    private CleanupRulePattern(string pattern, string replacement, Regex regex) {
        Pattern = pattern;
        Replacement = replacement;
        Regex = regex;
    }

    public string Pattern { get; }
    public string Replacement { get; }
    public Regex Regex { get; }

    public static CleanupRulePattern Compile(CleanupRule rule) {
        ArgumentException.ThrowIfNullOrWhiteSpace(rule.Pattern);

        try {
            return new CleanupRulePattern(
                rule.Pattern,
                rule.Replacement,
                new Regex(rule.Pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant));
        } catch (RegexParseException ex) {
            throw new ArgumentException($"Invalid cleanup regex: {rule.Pattern}", nameof(rule), ex);
        }
    }

    public static IReadOnlyList<CleanupRulePattern> CompileAll(IEnumerable<CleanupRule> rules) {
        ArgumentNullException.ThrowIfNull(rules);
        return rules.Select(Compile).ToList();
    }
}
