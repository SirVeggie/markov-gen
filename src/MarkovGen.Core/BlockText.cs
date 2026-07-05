namespace MarkovGen.Core;

internal static class BlockText {
    public static IReadOnlyList<string> SplitIntoBlocks(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            return [];
        }

        return text
            .Split(["\r\n\r\n", "\n\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(block => !string.IsNullOrWhiteSpace(block))
            .ToList();
    }
}
