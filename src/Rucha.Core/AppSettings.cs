namespace Rucha.Core;

public sealed class AppSettings
{
    public List<string> RecentFiles { get; set; } = [];
    public HashSet<string> AssociatedExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool OpenFolderAfterExtract { get; set; } = true;
    public string? LastExtractDirectory { get; set; }
    public string? LastCompressDirectory { get; set; }

    public static AppSettings CreateDefault()
    {
        var s = new AppSettings();
        foreach (var ext in FileAssociationCatalog.EssentialExtensions)
            s.AssociatedExtensions.Add(ext);
        return s;
    }
}
