using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class TokenDisplayTests {
    [Fact]
    public void VisualizeWhitespace_renders_spaces_as_multiplication_dots() {
        Assert.Equal("⋅", TokenDisplay.VisualizeWhitespace(" "));
        Assert.Equal("⋅⋅", TokenDisplay.VisualizeWhitespace("  "));
    }

    [Fact]
    public void VisualizeWhitespace_renders_newlines_as_return_arrows() {
        Assert.Equal("↵", TokenDisplay.VisualizeWhitespace("\n"));
        Assert.Equal("↵↵", TokenDisplay.VisualizeWhitespace("\n\n"));
        Assert.Equal("↵", TokenDisplay.VisualizeWhitespace("\r\n"));
    }

    [Fact]
    public void VisualizeWhitespace_leaves_non_whitespace_characters_unchanged() {
        Assert.Equal("hello", TokenDisplay.VisualizeWhitespace("hello"));
        Assert.Equal("a⋅b↵c", TokenDisplay.VisualizeWhitespace("a b\nc"));
    }
}
