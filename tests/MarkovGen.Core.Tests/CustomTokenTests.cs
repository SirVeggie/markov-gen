using MarkovGen.Core;

namespace MarkovGen.Core.Tests;

public class TokenizerGrammarTests {
    [Fact]
    public void Parse_reads_cleanup_and_custom_token_sections() {
        const string grammar = """
            [CLEANUP_TEXT]
            style\([^)]*\) *
            {[\d.:]*} =>  
            [CUSTOM_TOKENS]
            :\d(\.\d+)?\)
            \n\n
            """;

        TokenizerGrammar parsed = TokenizerGrammar.Parse(grammar);

        Assert.Equal(2, parsed.CleanupRules.Count);
        Assert.Equal(@"style\([^)]*\) *", parsed.CleanupRules[0].Pattern);
        Assert.Equal(string.Empty, parsed.CleanupRules[0].Replacement);
        Assert.Equal("{[\\d.:]*}", parsed.CleanupRules[1].Pattern);
        Assert.Equal(" ", parsed.CleanupRules[1].Replacement);
        Assert.Equal([
            @":\d(\.\d+)?\)",
            @"\n\n",
        ], parsed.CustomTokenPatterns);
        Assert.Empty(parsed.RepetitionExclusions);
    }

    [Fact]
    public void Parse_reads_repetition_exclusions_with_escape_sequences() {
        const string grammar = """
            [REPETITION_EXCLUSIONS]
            ,
            the
            \n\n
            """;

        TokenizerGrammar parsed = TokenizerGrammar.Parse(grammar);

        Assert.Equal([",", "the", "\n\n"], parsed.RepetitionExclusions);
    }

    [Fact]
    public void Parse_repetition_exclusions_support_literal_backslash_sequences() {
        const string grammar = """
            [REPETITION_EXCLUSIONS]
            \\n
            """;

        TokenizerGrammar parsed = TokenizerGrammar.Parse(grammar);

        Assert.Equal(["\\n"], parsed.RepetitionExclusions);
    }

    [Fact]
    public void ParseCleanupLine_treats_first_space_after_arrow_as_separator() {
        CleanupRule rule = TokenizerGrammar.ParseCleanupLine("{[\\d.:]*} =>  ");

        Assert.Equal("{[\\d.:]*}", rule.Pattern);
        Assert.Equal(" ", rule.Replacement);
    }

    [Fact]
    public void ParseCleanupLine_supports_explicit_replacement_values() {
        CleanupRule rule = TokenizerGrammar.ParseCleanupLine("[\\s,]+ => ,");

        Assert.Equal("[\\s,]+", rule.Pattern);
        Assert.Equal(",", rule.Replacement);
    }

    [Fact]
    public void ParseCleanupLine_defaults_to_empty_replacement_without_arrow() {
        CleanupRule rule = TokenizerGrammar.ParseCleanupLine("^#.*\\n?");

        Assert.Equal("^#.*\\n?", rule.Pattern);
        Assert.Equal(string.Empty, rule.Replacement);
    }

    [Fact]
    public void ParseCleanupLine_unescapes_replacement_sequences() {
        CleanupRule newlineRule = TokenizerGrammar.ParseCleanupLine(@"[\s,]*,[\s,]* => \n");
        CleanupRule literalRule = TokenizerGrammar.ParseCleanupLine("comma => \\\\n");

        Assert.Equal("\n", newlineRule.Replacement);
        Assert.Equal("\\n", literalRule.Replacement);
    }

    [Fact]
    public void LoadFromFile_reads_data_grammar() {
        string grammarPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..", "data", "grammar.txt");

        TokenizerGrammar grammar = TokenizerGrammar.LoadFromFile(grammarPath);

        Assert.True(grammar.CleanupRules.Count > 0);
        Assert.True(grammar.CustomTokenPatterns.Count > 0);
        Assert.Equal(" ", grammar.CleanupRules.Single(rule => rule.Pattern == "{[\\d.:]*}").Replacement);
    }
}

public class CustomTokenTokenizerTests {
    [Fact]
    public void Tokenize_matches_custom_patterns_before_standard_tokens() {
        const string grammar = """
            [CUSTOM_TOKENS]
            <lora:\d\.\d+>
            \-\-\w+
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("hello <lora:0.8> --tag world");

        Assert.Equal(["hello", "<lora:0.8>", "--tag", "world"], tokens);
    }

    [Fact]
    public void Tokenize_applies_custom_patterns_in_order() {
        const string grammar = """
            [CUSTOM_TOKENS]
            abc
            ab
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("abc xyz");

        Assert.Equal(["abc", "xyz"], tokens);
    }
}

public class CleanupRuleTests {
    [Fact]
    public void Tokenize_removes_cleanup_matches_by_default() {
        const string grammar = """
            [CLEANUP_TEXT]
            style\([^)]*\)
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("hello STYLE(comfy++) world");

        Assert.Equal(["hello", "world"], tokens);
    }

    [Fact]
    public void Tokenize_removes_cleanup_matches_without_inserting_spaces() {
        const string grammar = """
            [CLEANUP_TEXT]
            style\([^)]*\)
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("hellostyle(comfy++)world");

        Assert.Equal(["helloworld"], tokens);
    }

    [Fact]
    public void Tokenize_leaves_surrounding_whitespace_when_cleanup_match_is_removed() {
        const string grammar = """
            [CLEANUP_TEXT]
            style\([^)]*\)
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("hello style(comfy++)world");

        Assert.Equal(["hello", "world"], tokens);
    }

    [Fact]
    public void Clean_applies_patterns_in_order() {
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([
            new CleanupRule("foo", string.Empty),
            new CleanupRule("bar", string.Empty),
        ]);

        string result = TextMatchCleaner.Clean("fooXbarY", patterns);

        Assert.Equal("XY", result);
    }

    [Fact]
    public void Clean_supports_regex_group_replacements() {
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([
            new CleanupRule("(\\w+)-(\\w+)", "$2 $1"),
        ]);

        string result = TextMatchCleaner.Clean("alpha-beta", patterns);

        Assert.Equal("beta alpha", result);
    }

    [Fact]
    public void PrepareForTokenization_trims_leading_and_trailing_whitespace() {
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([
            new CleanupRule(@"style\([^)]*\) *", string.Empty),
        ]);

        string result = TokenizerPreprocessor.PrepareForTokenization(
            "  hello style(comfy++) world  ",
            patterns);

        Assert.Equal("hello world", result);
    }

    [Fact]
    public void Clean_removes_comments_without_leaving_replacement_spaces() {
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([
            new CleanupRule("#comment", string.Empty),
        ]);

        string result = TextMatchCleaner.Clean("alpha\n#comment\nbeta", patterns);

        Assert.Equal("alpha\n\nbeta", result);
    }

    [Fact]
    public void Clean_replaces_whitespace_runs_when_arrow_rule_is_provided() {
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([
            new CleanupRule("[\\s,]+", ","),
        ]);

        string result = TextMatchCleaner.Clean("hello ,  world", patterns);

        Assert.Equal("hello,world", result);
    }

    [Fact]
    public void Clean_replaces_with_newline_when_grammar_uses_backslash_n() {
        CleanupRule rule = TokenizerGrammar.ParseCleanupLine(@"[\s,]*,[\s,]* => \n");
        IReadOnlyList<CleanupRulePattern> patterns = CleanupRulePattern.CompileAll([rule]);

        string result = TextMatchCleaner.Clean("foo, bar, baz", patterns);

        Assert.Equal("foo\nbar\nbaz", result);
    }

    [Fact]
    public void Tokenize_splits_on_newlines_inserted_by_cleanup_rule() {
        const string grammar = """
            [CLEANUP_TEXT]
            [\s,]*,[\s,]* => \n
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("foo, bar, baz");

        Assert.Equal(["foo", "bar", "baz"], tokens);
    }

    [Fact]
    public void Tokenize_treats_crlf_paragraph_break_as_double_newline_token() {
        const string grammar = """
            [CUSTOM_TOKENS]
            \n\n
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.WordBoundary,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("1girl, yaigi\r\n1girl, 3d\r\n\r\ntesting");

        Assert.Equal(["1girl", "yaigi", "1girl", "3d", "\n\n", "testing"], tokens);
    }

    [Fact]
    public void Tokenize_does_not_split_crlf_into_separate_newline_tokens() {
        const string grammar = """
            [CUSTOM_TOKENS]
            \n\n
            """;

        ITokenizer tokenizer = TokenizerFactory.Create(
            TokenizationStrategy.Symbolic,
            grammar);

        IReadOnlyList<string> tokens = tokenizer.Tokenize("1girl, yaigi\r\n1girl, 3d\r\n\r\ntesting");

        Assert.Equal(["1girl", ",", " ", "yaigi", "\n", "1girl", ",", " ", "3d", "\n\n", "testing"], tokens);
    }
}
