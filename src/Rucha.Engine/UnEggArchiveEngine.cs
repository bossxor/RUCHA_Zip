using System.Runtime.InteropServices;
using System.Text;
using Rucha.Core;

namespace Rucha.Engine;

/// <summary>
/// ALZ/EGG extract via ESTsoft UnEGG module (non-commercial redistributable; see native/unegg/license.txt).
/// </summary>
public sealed class UnEggArchiveEngine : IArchiveEngine
{
    private readonly IntPtr _module;
    private readonly UnEggNative.CreateEgg _create;
    private readonly UnEggNative.DestroyEgg _destroy;
    private readonly UnEggNative.IsValidArchive _isValid;
    private readonly UnEggNative.OpenArchive _open;
    private readonly UnEggNative.CloseArchive _close;
    private readonly UnEggNative.Extract _extract;
    private readonly UnEggNative.GetFileCount _getCount;
    private readonly UnEggNative.GetFileHeader _getHeader;
    private readonly UnEggNative.Test? _test;

    public UnEggArchiveEngine(string? dllPath = null)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("UnEGG is Windows-only.");

        var path = dllPath ?? UnEggLocator.FindDll()
            ?? throw new FileNotFoundException(
                "UnEGG DLL not found. Place UnEGG64.dll under native/unegg/ or set RUCHA_UNEGG.");

        if (!NativeLibrary.TryLoad(path, out _module))
            throw new DllNotFoundException("Failed to load " + path);

        _create = LoadFn<UnEggNative.CreateEgg>("EGG_CreateEgg");
        _destroy = LoadFn<UnEggNative.DestroyEgg>("EGG_DestroyEgg");
        _isValid = LoadFn<UnEggNative.IsValidArchive>("EGG_IsValidArchive");
        _open = LoadFn<UnEggNative.OpenArchive>("EGG_OpenArchive");
        _close = LoadFn<UnEggNative.CloseArchive>("EGG_CloseArchive");
        _extract = LoadFn<UnEggNative.Extract>("EGG_Extract");
        _getCount = LoadFn<UnEggNative.GetFileCount>("EGG_GetFileCount");
        _getHeader = LoadFn<UnEggNative.GetFileHeader>("EGG_GetFileHeader");
        if (NativeLibrary.TryGetExport(_module, "EGG_Test", out var testPtr))
            _test = Marshal.GetDelegateForFunctionPointer<UnEggNative.Test>(testPtr);
    }

    public static bool IsAlzOrEgg(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return ext is "alz" or "egg";
    }

    public static bool IsAvailable() => UnEggLocator.FindDll() is not null;

    public Task<IReadOnlyList<ArchiveEntry>> ListAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default) =>
        Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var session = new CallbackState(password, null, null, OverwritePolicy.Overwrite, () => ct.IsCancellationRequested);
            var proc = session.CreateProc();
            var handle = Create(proc);
            try
            {
                Open(handle, archivePath);
                if (_getCount(handle, out var count) != UnEggNative.ErrorSuccess)
                    throw new InvalidOperationException("EGG_GetFileCount failed.");

                var list = new List<ArchiveEntry>((int)Math.Min(count, int.MaxValue));
                for (nuint i = 0; i < count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    if (_getHeader(handle, i, out var hdr) != UnEggNative.ErrorSuccess)
                        continue;

                    var name = Marshal.PtrToStringUni(hdr.FileName) ?? $"#{i}";
                    PathSafety.EnsureSafe(name);
                    var isDir = (hdr.Attribute & UnEggNative.FileAttributeDirectory) != 0
                                || name.EndsWith('/') || name.EndsWith('\\');
                    DateTime? modified = hdr.LastModified > 0
                        ? DateTimeOffset.FromUnixTimeSeconds(hdr.LastModified).UtcDateTime
                        : null;
                    list.Add(new ArchiveEntry(
                        name.Replace('\\', '/'),
                        checked((long)hdr.UnpackedSize),
                        checked((long)hdr.PackedSize),
                        modified,
                        isDir,
                        hdr.Crc));
                }

                GC.KeepAlive(proc);
                return (IReadOnlyList<ArchiveEntry>)list;
            }
            finally
            {
                SafeClose(handle);
            }
        }, ct);

    public Task ExtractAsync(string archivePath, ExtractOptions options, CancellationToken ct = default) =>
        Task.Run(() =>
        {
            Directory.CreateDirectory(options.DestinationDirectory);
            var selected = options.Paths is { Count: > 0 }
                ? new HashSet<string>(options.Paths.Select(NormalizePath), StringComparer.OrdinalIgnoreCase)
                : null;

            ct.ThrowIfCancellationRequested();
            var session = new CallbackState(
                options.Password,
                Path.GetFullPath(options.DestinationDirectory),
                selected,
                options.Overwrite,
                () => ct.IsCancellationRequested);
            var proc = session.CreateProc();
            var handle = Create(proc);
            try
            {
                Open(handle, archivePath);
                var rc = _extract(handle);
                GC.KeepAlive(proc);
                if (rc == UnEggNative.ErrorCancel || ct.IsCancellationRequested)
                    throw new OperationCanceledException();
                if (rc == UnEggNative.ErrorWrongPassword)
                    throw new InvalidOperationException("Wrong password for ALZ/EGG archive.");
                if (rc != UnEggNative.ErrorSuccess)
                    throw new InvalidOperationException($"EGG_Extract failed ({rc}).");
            }
            finally
            {
                SafeClose(handle);
            }
        }, ct);

    public Task CompressAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        CompressOptions options,
        CancellationToken ct = default) =>
        throw new NotSupportedException("ALZ/EGG 쓰기는 UnEGG 모듈 라이선스로 금지됩니다. ZIP/7Z를 사용하세요.");

    public Task TestAsync(string archivePath, string? password = null, CancellationToken ct = default) =>
        Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var session = new CallbackState(password, null, null, OverwritePolicy.Overwrite, () => ct.IsCancellationRequested);
            var proc = session.CreateProc();
            var handle = Create(proc);
            try
            {
                Open(handle, archivePath);
                if (_test is not null)
                {
                    var rc = _test(handle);
                    if (rc != UnEggNative.ErrorSuccess)
                        throw new InvalidOperationException($"EGG_Test failed ({rc}).");
                }
                else
                {
                    if (_getCount(handle, out var count) != UnEggNative.ErrorSuccess)
                        throw new InvalidOperationException("EGG_GetFileCount failed.");
                    for (nuint i = 0; i < count; i++)
                    {
                        if (_getHeader(handle, i, out _) != UnEggNative.ErrorSuccess)
                            throw new InvalidOperationException($"EGG_GetFileHeader failed at {i}.");
                    }
                }

                GC.KeepAlive(proc);
            }
            finally
            {
                SafeClose(handle);
            }
        }, ct);

    public Task AddAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        string? password = null,
        CancellationToken ct = default) =>
        throw new NotSupportedException("ALZ/EGG에는 추가할 수 없습니다.");

    public Task DeleteAsync(
        string archivePath,
        IReadOnlyList<string> entryPaths,
        string? password = null,
        CancellationToken ct = default) =>
        throw new NotSupportedException("ALZ/EGG에서는 삭제할 수 없습니다.");

    private T LoadFn<T>(string name) where T : Delegate
    {
        if (!NativeLibrary.TryGetExport(_module, name, out var ptr))
            throw new EntryPointNotFoundException(name + " missing in UnEGG DLL.");
        return Marshal.GetDelegateForFunctionPointer<T>(ptr);
    }

    private nuint Create(UnEggNative.EventProc proc)
    {
        var rc = _create(out var handle, proc, IntPtr.Zero);
        if (rc != UnEggNative.ErrorSuccess || handle == 0)
            throw new InvalidOperationException("EGG_CreateEgg failed.");
        return handle;
    }

    private void Open(nuint handle, string archivePath)
    {
        if (_isValid(archivePath, out var type) != UnEggNative.ErrorSuccess
            || type is UnEggNative.TypeInvalid)
            throw new InvalidDataException("Not a valid ALZ/EGG archive.");

        var rc = _open(handle, archivePath);
        if (rc != UnEggNative.ErrorSuccess)
            throw new InvalidOperationException($"EGG_OpenArchive failed ({rc}).");
    }

    private void SafeClose(nuint handle)
    {
        if (handle == 0) return;
        try { _close(handle); } catch { /* ignore */ }
        var h = handle;
        try { _destroy(ref h); } catch { /* ignore */ }
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/').Trim('/');

    private sealed class CallbackState
    {
        private readonly string? _password;
        private readonly string? _destRoot;
        private readonly HashSet<string>? _selected;
        private readonly OverwritePolicy _overwrite;
        private readonly Func<bool> _canceled;

        public CallbackState(
            string? password,
            string? destRoot,
            HashSet<string>? selected,
            OverwritePolicy overwrite,
            Func<bool> canceled)
        {
            _password = password;
            _destRoot = destRoot;
            _selected = selected;
            _overwrite = overwrite;
            _canceled = canceled;
        }

        public UnEggNative.EventProc CreateProc() => OnEvent;

        private uint OnEvent(IntPtr user, uint code, IntPtr param)
        {
            if (_canceled())
                return UnEggNative.ErrorCancel;

            return code switch
            {
                UnEggNative.EventExtract when _destRoot is not null => OnExtract(param),
                UnEggNative.EventQueryPassword => FillPassword(param, _password),
                _ => UnEggNative.ErrorSuccess,
            };
        }

        private uint OnExtract(IntPtr param)
        {
            var namePtr = Marshal.ReadIntPtr(param, IntPtr.Size);
            var name = Marshal.PtrToStringUni(namePtr) ?? "file";
            var norm = NormalizePath(name);

            if (_selected is not null && !_selected.Contains(norm))
                return UnEggNative.ErrorSkip;

            PathSafety.EnsureSafe(name);
            var dest = Path.GetFullPath(Path.Combine(_destRoot!, name.Replace('/', Path.DirectorySeparatorChar)));
            if (!dest.StartsWith(_destRoot!, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Zip-slip blocked: " + name);

            if (File.Exists(dest))
            {
                if (_overwrite == OverwritePolicy.Skip)
                    return UnEggNative.ErrorSkip;
                if (_overwrite == OverwritePolicy.Rename)
                    dest = FileNameHelper.UniquePath(dest, 0);
            }

            var dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            WriteUnicode(param, IntPtr.Size * 2, dest, UnEggNative.MaxPath - 1);
            return UnEggNative.ErrorSuccess;
        }
    }

    private static uint FillPassword(IntPtr param, string? password)
    {
        if (string.IsNullOrEmpty(password))
            return UnEggNative.ErrorCancel;

        WriteUnicode(param, IntPtr.Size * 2, password, 1023);
        return UnEggNative.ErrorSuccess;
    }

    private static void WriteUnicode(IntPtr structPtr, int offset, string value, int maxChars)
    {
        if (value.Length > maxChars)
            throw new InvalidOperationException("Path/password too long for UnEGG buffer.");

        var bytes = Encoding.Unicode.GetBytes(value + "\0");
        Marshal.Copy(bytes, 0, structPtr + offset, bytes.Length);
    }
}
