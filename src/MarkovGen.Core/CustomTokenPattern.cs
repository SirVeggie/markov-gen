using System.Text.RegularExpressions;

namespace MarkovGen.Core;

public sealed class CustomTokenPattern {
    private CustomTokenPattern(string pattern, Regex regex) {
        Pattern = pattern;
        Regex = regex;
    }

    public string Pattern { get; }
    public Regex Regex { get; }

    public static CustomTokenPattern Compile(string pattern) {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        try {
            return new CustomTokenPattern(
                pattern,
                new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant));
        } catch (RegexParseException ex) {
            throw new ArgumentException($"Invalid custom token regex: {pattern}", nameof(pattern), ex);
        }
    }

    public static IReadOnlyList<CustomTokenPattern> CompileAll(IEnumerable<string> patterns) {
        ArgumentNullException.ThrowIfNull(patterns);

        return patterns.Select(Compile).ToList();
    }
}
