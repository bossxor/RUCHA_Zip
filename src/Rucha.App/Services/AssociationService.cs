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
            // Do not forcibly steal UserChoice; set OpenWithProgids so Rucha appears.
            using var openWith = extKey.CreateSubKey("OpenWithProgids");
            openWith.SetValue(progId, new byte[0], RegistryValueKind.None);

            // Soft default for HKCU when no stronger association exists
            var current = extKey.GetValue("") as string;
            if (string.IsNullOrEmpty(current))
                extKey.SetValue("", progId);
        }
    }
}
