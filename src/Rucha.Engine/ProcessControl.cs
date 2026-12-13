using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rucha.Engine;

public static class ProcessControl
{
    public static Process? Current { get; set; }

    public static void SuspendCurrent()
    {
        var p = Current;
        if (p is null || p.HasExited) return;
        foreach (ProcessThread thread in p.Threads)
        {
            var h = OpenThread(0x0002, false, thread.Id); // THREAD_SUSPEND_RESUME
            if (h == IntPtr.Zero) continue;
            try { SuspendThread(h); }
            finally { CloseHandle(h); }
        }
    }

    public static void ResumeCurrent()
    {
        var p = Current;
        if (p is null || p.HasExited) return;
        foreach (ProcessThread thread in p.Threads)
        {
            var h = OpenThread(0x0002, false, thread.Id);
            if (h == IntPtr.Zero) continue;
            try
            {
                while (ResumeThread(h) > 1) { /* drain suspend count */ }
            }
            finally { CloseHandle(h); }
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenThread(int access, bool inherit, int threadId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SuspendThread(IntPtr hThread);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern int ResumeThread(IntPtr hThread);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}
