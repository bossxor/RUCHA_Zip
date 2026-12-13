using Microsoft.Win32;

namespace Rucha.App.Services;

/// <summary>
/// Thin Explorer verbs via HKCU (no in-proc shell DLL yet).
/// </summary>
public static class ShellMenuService
{
    public static void Register(string exePath)
    {
        exePath = Path.GetFullPath(exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipEncrypt", "Rucha로 파일 암호화", $"\"{exePath}\" --encrypt \"%1\"");
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipOpen", "Rucha Zip으로 열기", $"\"{exePath}\" \"%1\"");
        RegisterVerb(@"Software\Classes\Directory\shell\RuchaZipCompress", "Rucha로 압축", $"\"{exePath}\" --compress \"%1\"");
    }

    public static void Unregister()
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\*\shell\RuchaZipEncrypt", throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\*\shell\RuchaZipOpen", throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Directory\shell\RuchaZipCompress", throwOnMissingSubKey: false);
    }

    private static void RegisterVerb(string keyPath, string label, string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath);
        key.SetValue("", label);
        using var cmd = key.CreateSubKey("command");
        cmd.SetValue("", command);
    }
}
