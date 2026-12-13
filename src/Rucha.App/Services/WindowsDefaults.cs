using System.Diagnostics;

namespace Rucha.App.Services;

public static class WindowsDefaults
{
    public static void OpenDefaultAppsSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-settings:defaultapps",
                UseShellExecute = true,
            });
        }
        catch
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "control.exe",
                Arguments = "/name Microsoft.DefaultPrograms",
                UseShellExecute = true,
            });
        }
    }
}
