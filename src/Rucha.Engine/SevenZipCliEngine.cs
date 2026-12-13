using System.Diagnostics;
using System.Globalization;
using System.Text;
using Rucha.Core;

namespace Rucha.Engine;

/// <summary>
/// Phase 1 engine: drive bundled/system 7z.exe. Swap to in-proc 7z.dll later if needed.
/// ponytail: CLI host is enough for smoke; DLL when shell in-proc requires it.
/// </summary>
public sealed class SevenZipCliEngine : IArchiveEngine
{
    private readonly string _sevenZipPath;

    /// <summary>Optional ZIP code page (e.g. 949 for CP949 Korean legacy names).</summary>
    public int? ZipCodePage { get; set; }

    public SevenZipCliEngine(string? sevenZipPath = null)
    {
        _sevenZipPath = sevenZipPath ?? SevenZipLocator.FindSevenZipExecutable();
    }

    public async Task<IReadOnlyList<ArchiveEntry>> ListAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default)
    {
        var args = BuildArgs(["l", "-slt", archivePath], password);
        var output = await RunAsync(args, ct);
        var entries = ParseTechnicalList(output);
        PathSafety.EnsureAllSafe(entries.Select(e => e.Path));
        return entries;
    }

    public async Task ExtractAsync(
        string archivePath,
        ExtractOptions options,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(options.DestinationDirectory);

        // Guard before extract
        var listing = await ListAsync(archivePath, options.Password, ct);
        if (options.Paths is { Count: > 0 })
            PathSafety.EnsureAllSafe(options.Paths);

        var args = new List<string> { "x", archivePath, $"-o{options.DestinationDirectory}" };
        args.Add(OverwriteSwitch(options.Overwrite));
        if (options.Paths is { Count: > 0 })
            args.AddRange(options.Paths);

        await RunAsync(BuildArgs(args, options.Password), ct);
        _ = listing;
    }

    public async Task CompressAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        CompressOptions options,
        CancellationToken ct = default)
    {
        if (sourcePaths.Count == 0)
            throw new ArgumentException("No source paths.", nameof(sourcePaths));

        var dir = Path.GetDirectoryName(archivePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        if (File.Exists(archivePath))
            File.Delete(archivePath);

        var type = options.Format switch
        {
            ArchiveFormat.Zip => "zip",
            ArchiveFormat.SevenZip => "7z",
            _ => throw new NotSupportedException($"Format {options.Format}"),
        };

        var level = Math.Clamp(options.Level, 0, 9);
        var args = new List<string>
        {
            "a",
            $"-t{type}",
            $"-mx={level}",
        };

        if (options.CreateSfx)
        {
            // 7z.exe -sfx uses module beside 7z.exe (7z.sfx)
            args.Add("-sfx");
            if (!archivePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                archivePath = Path.ChangeExtension(archivePath, ".exe");
            if (File.Exists(archivePath))
                File.Delete(archivePath);
        }

        if (!string.IsNullOrWhiteSpace(options.VolumeSize))
            args.Add($"-v{options.VolumeSize}");

        args.Add(archivePath);
        args.AddRange(sourcePaths);

        await RunAsync(BuildArgs(args, options.Password), ct);
    }

    public async Task TestAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default)
    {
        await RunAsync(BuildArgs(["t", archivePath], password), ct);
    }

    public async Task AddAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        string? password = null,
        CancellationToken ct = default)
    {
        if (!FormatCapabilities.SupportsModify(archivePath))
            throw new NotSupportedException($"이 포맷은 수정(추가)을 지원하지 않습니다: {Path.GetExtension(archivePath)}");
        if (sourcePaths.Count == 0)
            throw new ArgumentException("No source paths.", nameof(sourcePaths));

        var args = new List<string> { "a", archivePath };
        args.AddRange(sourcePaths);
        await RunAsync(BuildArgs(args, password), ct);
    }

    public async Task DeleteAsync(
        string archivePath,
        IReadOnlyList<string> entryPaths,
        string? password = null,
        CancellationToken ct = default)
    {
        if (!FormatCapabilities.SupportsModify(archivePath))
            throw new NotSupportedException($"이 포맷은 수정(삭제)을 지원하지 않습니다: {Path.GetExtension(archivePath)}");
        if (entryPaths.Count == 0)
            throw new ArgumentException("No entry paths.", nameof(entryPaths));

        PathSafety.EnsureAllSafe(entryPaths);
        var args = new List<string> { "d", archivePath };
        args.AddRange(entryPaths);
        await RunAsync(BuildArgs(args, password), ct);
    }

    private static string OverwriteSwitch(OverwritePolicy policy) => policy switch
    {
        OverwritePolicy.Overwrite => "-aoa",
        OverwritePolicy.Skip => "-aos",
        OverwritePolicy.Rename => "-aou",
        // Ask not available in non-interactive smoke; default overwrite
        _ => "-aoa",
    };

    private List<string> BuildArgs(IEnumerable<string> parts, string? password)
    {
        var args = new List<string> { "-y" };
        if (!string.IsNullOrEmpty(password))
            args.Add($"-p{password}");
        if (ZipCodePage is int cp and > 0)
            args.Add($"-mcp={cp}");
        args.AddRange(parts);
        return args;
    }

    private async Task<string> RunAsync(IReadOnlyList<string> args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _sevenZipPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args)
            psi.ArgumentList.Add(a);

        using var proc = new Process { StartInfo = psi };
        if (!proc.Start())
            throw new InvalidOperationException("Failed to start 7z.");

        ProcessControl.Current = proc;
        try
        {
            var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = proc.StandardError.ReadToEndAsync(ct);
            try
            {
                await proc.WaitForExitAsync(ct);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    if (!proc.HasExited)
                        proc.Kill(entireProcessTree: true);
                }
                catch { /* ignore */ }
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (proc.ExitCode != 0)
                throw new InvalidOperationException(
                    $"7z failed (exit {proc.ExitCode}): {stderr}\n{stdout}");

            return stdout;
        }
        finally
        {
            if (ReferenceEquals(ProcessControl.Current, proc))
                ProcessControl.Current = null;
        }
    }

    internal static List<ArchiveEntry> ParseTechnicalList(string output)
    {
        var entries = new List<ArchiveEntry>();
        string? path = null;
        long size = 0;
        long packed = 0;
        DateTime? modified = null;
        bool isDir = false;
        uint? crc = null;
        var inMembers = false;

        void Flush()
        {
            if (path is null)
                return;
            // Skip absolute archive self-path from header
            if (!Path.IsPathRooted(path))
                entries.Add(new ArchiveEntry(path, size, packed, modified, isDir, crc));
            path = null;
            size = 0;
            packed = 0;
            modified = null;
            isDir = false;
            crc = null;
        }

        using var reader = new StringReader(output);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith("----------", StringComparison.Ordinal))
            {
                inMembers = true;
                continue;
            }

            if (!inMembers)
                continue;

            if (line.Length == 0)
            {
                Flush();
                continue;
            }

            var idx = line.IndexOf('=');
            if (idx <= 0)
                continue;

            var key = line[..idx].Trim();
            var value = line[(idx + 1)..].Trim();
            switch (key)
            {
                case "Path":
                    Flush();
                    path = value.Replace('\\', '/');
                    break;
                case "Size":
                    _ = long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out size);
                    break;
                case "Packed Size":
                    _ = long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out packed);
                    break;
                case "Modified":
                    if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                        modified = dt.ToUniversalTime();
                    break;
                case "Attributes":
                    isDir = value.Contains('D', StringComparison.OrdinalIgnoreCase);
                    break;
                case "Folder":
                    isDir = value.Equals("+", StringComparison.Ordinal) ||
                            value.Equals("true", StringComparison.OrdinalIgnoreCase);
                    break;
                case "CRC":
                    if (uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var c))
                        crc = c;
                    break;
            }
        }

        Flush();
        return entries
            .Where(e => !string.IsNullOrWhiteSpace(e.Path))
            .ToList();
    }
}

