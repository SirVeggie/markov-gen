namespace MarkovGen.Core;

public interface ITokenizer {
    TokenizationStrategy Strategy { get; }
    string PrepareText(string text);
    IReadOnlyList<string> Tokenize(string text);
    IReadOnlyList<string> TokenizePrepared(string preparedText);
    IReadOnlyList<string> SplitIntoBlocks(string text);
}
