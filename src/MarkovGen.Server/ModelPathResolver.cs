namespace MarkovGen.Server;

internal static class ModelPathResolver {
    public static string Resolve(string configuredPath, string contentRootPath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(configuredPath);

        if (Path.IsPathRooted(configuredPath)) {
            return configuredPath;
        }

        IEnumerable<string> candidates = [
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), configuredPath)),
            Path.GetFullPath(Path.Combine(contentRootPath, configuredPath)),
            Path.GetFullPath(Path.Combine(contentRootPath, "..", "..", configuredPath)),
        ];

        foreach (string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase)) {
            if (File.Exists(candidate)) {
                return candidate;
            }
        }

        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), configuredPath));
    }
}
