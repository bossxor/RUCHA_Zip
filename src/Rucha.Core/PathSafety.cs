namespace Rucha.Core;

public static class PathSafety
{
    /// <summary>
    /// Reject zip-slip style paths that escape the extract root.
    /// </summary>
    public static bool IsSafeArchivePath(string entryPath)
    {
        if (string.IsNullOrWhiteSpace(entryPath))
            return false;

        var normalized = entryPath.Replace('\\', '/');
        if (Path.IsPathRooted(normalized))
            return false;

        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var depth = 0;
        foreach (var part in parts)
        {
            if (part == ".")
                continue;
            if (part == "..")
            {
                depth--;
                if (depth < 0)
                    return false;
                continue;
            }
            depth++;
        }

        return true;
    }

    public static void EnsureSafe(string entryPath)
    {
        if (!IsSafeArchivePath(entryPath))
            throw new InvalidOperationException($"Unsafe archive path blocked: {entryPath}");
    }

    public static void EnsureAllSafe(IEnumerable<string> entryPaths)
    {
        foreach (var path in entryPaths)
            EnsureSafe(path);
    }
}
