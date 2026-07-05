namespace MarkovGen.Core;

public enum TagOutputFormat {
    Plain,
    Lines,
    CommaSeparated,
    Concat,
}

public static class TagOutputFormatExtensions {
    public static string ToMetaValue(this TagOutputFormat format) {
        return format switch {
            TagOutputFormat.Plain => "plain",
            TagOutputFormat.Lines => "lines",
            TagOutputFormat.CommaSeparated => "csv",
            TagOutputFormat.Concat => "concat",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unhandled output format."),
        };
    }

    public static TagOutputFormat ParseMetaValue(string value) {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.ToLowerInvariant() switch {
            "plain" => TagOutputFormat.Plain,
            "lines" => TagOutputFormat.Lines,
            "csv" => TagOutputFormat.CommaSeparated,
            "concat" => TagOutputFormat.Concat,
            _ => throw new ArgumentException($"Unknown output format: {value}", nameof(value)),
        };
    }

    public static string FormatTokens(this TagOutputFormat format, IReadOnlyList<string> tokens) {
        return format switch {
            TagOutputFormat.Plain => string.Join(' ', tokens),
            TagOutputFormat.Lines => string.Join('\n', tokens),
            TagOutputFormat.CommaSeparated => string.Join(", ", tokens),
            TagOutputFormat.Concat => string.Concat(tokens),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unhandled output format."),
        };
    }
}
