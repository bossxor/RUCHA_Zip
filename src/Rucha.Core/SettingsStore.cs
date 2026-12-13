using System.Text.Json;

namespace Rucha.Core;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static string GetSettingsPath(bool portable)
    {
        if (portable)
            return Path.Combine(AppContext.BaseDirectory, "settings.json");

        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RuchaZip");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "settings.json");
    }

    public static bool IsPortable() =>
        File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ||
        File.Exists(Path.Combine(AppContext.BaseDirectory, "settings.json"));

    public static AppSettings Load()
    {
        var path = GetSettingsPath(IsPortable());
        if (!File.Exists(path))
            return AppSettings.CreateDefault();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? AppSettings.CreateDefault();
        }
        catch
        {
            return AppSettings.CreateDefault();
        }
    }

    public static void Save(AppSettings settings)
    {
        var path = GetSettingsPath(IsPortable());
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
