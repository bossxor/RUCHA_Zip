namespace Rucha.Core;

public static class TempCleaner
{
    public static string Root => Path.Combine(Path.GetTempPath(), "rucha-zip");

    public static string CreateJobDir(string prefix)
    {
        var dir = Path.Combine(Root, prefix + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void CleanupOlderThan(TimeSpan age)
    {
        if (!Directory.Exists(Root))
            return;
        var cutoff = DateTime.UtcNow - age;
        foreach (var dir in Directory.EnumerateDirectories(Root))
        {
            try
            {
                if (Directory.GetCreationTimeUtc(dir) < cutoff)
                    Directory.Delete(dir, recursive: true);
            }
            catch
            {
                // ignore locked temps
            }
        }
    }
}
