using System.Runtime.InteropServices;

namespace Rucha.Engine;

/// <summary>
/// P/Invoke surface for ESTsoft UnEGG64.dll (Unicode). See native/unegg/unegg.h + license.txt.
/// </summary>
internal static class UnEggNative
{
    public const uint ErrorSuccess = 1;
    public const uint ErrorFail = 0;
    public const uint ErrorSkip = 2;
    public const uint ErrorCancel = 3;
    public const uint ErrorWrongPassword = 9;

    public const uint EventExtract = 1;
    public const uint EventProgress = 2;
    public const uint EventQueryPassword = 7;
    public const uint EventError = 8;

    public const int TypeInvalid = 0;
    public const int TypeAlz = 1;
    public const int TypeEgg = 2;

    public const int FileAttributeDirectory = 0x10;
    public const int MaxPath = 260;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint EventProc(IntPtr user, uint code, IntPtr param);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public delegate uint CreateEgg(out nuint handle, EventProc eventProc, IntPtr user);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint DestroyEgg(ref nuint handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public delegate uint IsValidArchive([MarshalAs(UnmanagedType.LPWStr)] string fileName, out int result);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public delegate uint OpenArchive(nuint handle, [MarshalAs(UnmanagedType.LPWStr)] string fileName);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint CloseArchive(nuint handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint Extract(nuint handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint Test(nuint handle);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint GetFileCount(nuint handle, out nuint count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate uint GetFileHeader(nuint handle, nuint index, out EggFileHeader header);

    [StructLayout(LayoutKind.Sequential)]
    public struct EggFileHeader
    {
        public nuint Size;
        public IntPtr FileName;
        public IntPtr Comment;
        public ulong PackedSize;
        public ulong UnpackedSize;
        public uint Attribute;
        public uint Crc;
        public uint Method;
        public long LastModified;
        public int Encrypted;
    }
}
