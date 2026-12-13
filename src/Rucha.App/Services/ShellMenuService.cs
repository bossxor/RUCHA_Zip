using Microsoft.Win32;

namespace Rucha.App.Services;

/// <summary>
/// Max HKCU Explorer verbs (no in-proc COM DLL). Covers open/extract/compress/encrypt.
/// </summary>
public static class ShellMenuService
{
    private static readonly string[] KeysToClear =
    [
        @"Software\Classes\*\shell\RuchaZipOpen",
        @"Software\Classes\*\shell\RuchaZipEncrypt",
        @"Software\Classes\*\shell\RuchaZipDecrypt",
        @"Software\Classes\*\shell\RuchaZipExtractHere",
        @"Software\Classes\*\shell\RuchaZipExtractSmart",
        @"Software\Classes\*\shell\RuchaZipCompress",
        @"Software\Classes\Directory\shell\RuchaZipCompress",
        @"Software\Classes\Directory\shell\RuchaZipExtractHere",
        @"Software\Classes\Directory\Background\shell\RuchaZipOpenHere",
    ];

    public static void Register(string exePath)
    {
        exePath = Path.GetFullPath(exePath);
        Unregister();

        RegisterVerb(@"Software\Classes\*\shell\RuchaZipOpen", "Rucha Zip으로 열기", $"\"{exePath}\" \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipExtractHere", "여기에 풀기 (Rucha)", $"\"{exePath}\" --extract-here \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipExtractSmart", "알아서 풀기 (Rucha)", $"\"{exePath}\" --extract-smart \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipCompress", "ZIP으로 압축 (Rucha)", $"\"{exePath}\" --compress \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipEncrypt", "파일 암호화 (Rucha)", $"\"{exePath}\" --encrypt \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\*\shell\RuchaZipDecrypt", "파일 복호화 (Rucha)", $"\"{exePath}\" --decrypt \"%1\"", exePath);

        RegisterVerb(@"Software\Classes\Directory\shell\RuchaZipCompress", "Rucha로 압축", $"\"{exePath}\" --compress \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\Directory\shell\RuchaZipExtractHere", "폴더에 아카이브 풀기…", $"\"{exePath}\" --extract-here \"%1\"", exePath);
        RegisterVerb(@"Software\Classes\Directory\Background\shell\RuchaZipOpenHere", "여기서 Rucha Zip 실행", $"\"{exePath}\"", exePath);
    }

    public static void Unregister()
    {
        foreach (var key in KeysToClear)
            Registry.CurrentUser.DeleteSubKeyTree(key, throwOnMissingSubKey: false);
    }

    private static void RegisterVerb(string keyPath, string label, string command, string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath);
        key.SetValue("", label);
        key.SetValue("Icon", $"\"{exePath}\"");
        key.SetValue("Position", "Top");
        key.SetValue("MultiSelectModel", "Player");
        using var cmd = key.CreateSubKey("command");
        cmd.SetValue("", command);
    }
}
