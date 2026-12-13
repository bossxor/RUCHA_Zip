namespace Rucha.Engine;

public static class SevenZipLocator
{
    public static string FindSevenZipExecutable()
    {
        var env = Environment.GetEnvironmentVariable("RUCHA_7Z");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env))
            return env;

        foreach (var candidate in CandidatePaths())
        {
            if (File.Exists(candidate))
                return candidate;
        }

        throw new FileNotFoundException(
            "7z.exe not found. Set RUCHA_7Z or place 7z.exe under native/7z/.");
    }

    private static IEnumerable<string> CandidatePaths()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "7z.exe");
        yield return Path.Combine(AppContext.BaseDirectory, "native", "7z", "7z.exe");

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
        {
            yield return Path.Combine(dir.FullName, "native", "7z", "7z.exe");
        }

        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "7-Zip", "7z.exe");
    }
}
