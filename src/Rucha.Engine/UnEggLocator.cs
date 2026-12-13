namespace Rucha.Engine;

public static class UnEggLocator
{
    public static string? FindDll()
    {
        var env = Environment.GetEnvironmentVariable("RUCHA_UNEGG");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env))
            return env;

        var name = Environment.Is64BitProcess ? "UnEGG64.dll" : "UnEGG32.dll";
        foreach (var candidate in CandidatePaths(name))
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static IEnumerable<string> CandidatePaths(string name)
    {
        yield return Path.Combine(AppContext.BaseDirectory, name);
        yield return Path.Combine(AppContext.BaseDirectory, "native", "unegg", name);

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
            yield return Path.Combine(dir.FullName, "native", "unegg", name);
    }
}
