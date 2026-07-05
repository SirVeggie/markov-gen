using System.Text.RegularExpressions;

namespace MarkovGen.Core;

internal static partial class GreedyTokenizerEngine {
    public static IReadOnlyList<string> Tokenize(
        string text,
        IReadOnlyList<CustomTokenPattern> customTokens,
        TokenizationStrategy strategy) {
        if (string.IsNullOrEmpty(text)) {
            return [];
        }

        if (customTokens.Count == 0) {
            return TokenizeStandard(text, strategy);
        }

        string source = text.ToLowerInvariant();
        List<string> tokens = [];
        int index = 0;

        while (index < source.Length) {
            if (TryReadCustom(source, index, customTokens, out string customToken, out int customLength)) {
                tokens.Add(customToken);
                index += customLength;
                continue;
            }

            if (TryReadStandard(source, ref index, strategy, out string standardToken)) {
                tokens.Add(standardToken);
                continue;
            }

            index++;
        }

        return tokens;
    }

    private static IReadOnlyList<string> TokenizeStandard(string text, TokenizationStrategy strategy) {
        return strategy switch {
            TokenizationStrategy.WordBoundary => TokenizeWordBoundary(text),
            TokenizationStrategy.WordSplit => TokenizeWordSplit(text),
            TokenizationStrategy.Symbolic => TokenizeSymbolic(text),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Unhandled tokenization strategy."),
        };
    }

    private static IReadOnlyList<string> TokenizeWordBoundary(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            return [];
        }

        return WordPattern()
            .Matches(text.ToLowerInvariant())
            .Select(match => match.Value)
            .Where(token => token.Length > 0)
            .ToList();
    }

    private static IReadOnlyList<string> TokenizeWordSplit(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            return [];
        }

        return text
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static IReadOnlyList<string> TokenizeSymbolic(string text) {
        List<string> tokens = [];
        int index = 0;
        string source = text.ToLowerInvariant();

        while (index < source.Length) {
            if (TryReadSymbolic(source, ref index, out string token)) {
                tokens.Add(token);
            } else {
                index++;
            }
        }

        return tokens;
    }

    private static bool TryReadCustom(
        string text,
        int index,
        IReadOnlyList<CustomTokenPattern> customTokens,
        out string token,
        out int length) {
        foreach (CustomTokenPattern customToken in customTokens) {
            Match match = customToken.Regex.Match(text, index);
            if (match.Success && match.Index == index && match.Length > 0) {
                token = match.Value;
                length = match.Length;
                return true;
            }
        }

        token = string.Empty;
        length = 0;
        return false;
    }

    private static bool TryReadStandard(
        string text,
        ref int index,
        TokenizationStrategy strategy,
        out string token) {
        return strategy switch {
            TokenizationStrategy.WordBoundary => TryReadWordBoundary(text, ref index, out token),
            TokenizationStrategy.WordSplit => TryReadWordSplit(text, ref index, out token),
            TokenizationStrategy.Symbolic => TryReadSymbolic(text, ref index, out token),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Unhandled tokenization strategy."),
        };
    }

    private static bool TryReadWordBoundary(string text, ref int index, out string token) {
        if (index >= text.Length) {
            token = string.Empty;
            return false;
        }

        Match match = WordPattern().Match(text, index);
        if (!match.Success || match.Index != index) {
            token = string.Empty;
            return false;
        }

        token = match.Value;
        index = match.Index + match.Length;
        return true;
    }

    private static bool TryReadWordSplit(string text, ref int index, out string token) {
        if (index >= text.Length) {
            token = string.Empty;
            return false;
        }

        if (text[index] == ' ') {
            token = string.Empty;
            return false;
        }

        int start = index;
        while (index < text.Length && text[index] != ' ') {
            index++;
        }

        token = text[start..index];
        return true;
    }

    private static bool TryReadSymbolic(string text, ref int index, out string token) {
        if (index >= text.Length) {
            token = string.Empty;
            return false;
        }

        char character = text[index];
        if (char.IsLetterOrDigit(character)) {
            int start = index;
            index++;

            while (index < text.Length && char.IsLetterOrDigit(text[index])) {
                index++;
            }

            token = text[start..index];
            return true;
        }

        token = character.ToString();
        index++;
        return true;
    }

    [GeneratedRegex(@"\b[\w']+\b", RegexOptions.CultureInvariant)]
    private static partial Regex WordPattern();
}
