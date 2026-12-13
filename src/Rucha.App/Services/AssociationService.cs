using Microsoft.Win32;
using Rucha.Core;

namespace Rucha.App.Services;

/// <summary>
/// Registers ProgIDs / OpenWith for selected extensions. Win10+ may still require Default Apps UI.
/// </summary>
public static class AssociationService
{
    private const string ProgIdPrefix = "RuchaZip.";
    private const string AppName = "Rucha Zip";

    public static void Apply(IEnumerable<string> extensions, string exePath)
    {
        exePath = Path.GetFullPath(exePath);
        foreach (var ext in extensions.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var bare = ext.TrimStart('.');
            var progId = ProgIdPrefix + bare;
            using (var prog = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}"))
            {
                prog.SetValue("", $"{AppName} {bare.ToUpperInvariant()} Archive");
                using var icon = prog.CreateSubKey("DefaultIcon");
                icon.SetValue("", $"\"{exePath}\",0");
                using var open = prog.CreateSubKey(@"shell\open\command");
                open.SetValue("", $"\"{exePath}\" \"%1\"");
            }

            using var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\.{bare}");
            using var openWith = extKey.CreateSubKey("OpenWithProgids");
            openWith.SetValue(progId, Array.Empty<byte>(), RegistryValueKind.None);

            var current = extKey.GetValue("") as string;
            if (string.IsNullOrEmpty(current))
                extKey.SetValue("", progId);
        }
    }

    /// <summary>
    /// Re-apply selected associations + shell verbs. Clears stale ProgIDs for unchecked extensions.
    /// </summary>
    public static void Repair(IEnumerable<string> selectedExtensions, string exePath)
    {
        exePath = Path.GetFullPath(exePath);
        var selected = selectedExtensions
            .Select(e => e.TrimStart('.').ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var item in FileAssociationCatalog.All)
        {
            var bare = item.Extension.TrimStart('.').ToLowerInvariant();
            var progId = ProgIdPrefix + bare;
            if (!selected.Contains(bare))
            {
                Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{progId}", throwOnMissingSubKey: false);
                using var extKey = Registry.CurrentUser.OpenSubKey($@"Software\Classes\.{bare}", writable: true);
                if (extKey is null) continue;
                using var openWith = extKey.OpenSubKey("OpenWithProgids", writable: true);
                openWith?.DeleteValue(progId, throwOnMissingValue: false);
                if (string.Equals(extKey.GetValue("") as string, progId, StringComparison.OrdinalIgnoreCase))
                    extKey.DeleteValue("", throwOnMissingValue: false);
            }
        }

        Apply(selected, exePath);
        ShellMenuService.Register(exePath);
    }
}
