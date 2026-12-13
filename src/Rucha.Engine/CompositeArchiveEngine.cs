using Rucha.Core;

namespace Rucha.Engine;

/// <summary>
/// Routes ALZ/EGG to UnEGG; everything else to 7-Zip CLI.
/// </summary>
public sealed class CompositeArchiveEngine : IArchiveEngine
{
    private readonly SevenZipCliEngine _sevenZip = new();
    private readonly Lazy<UnEggArchiveEngine?> _unEgg = new(CreateUnEgg);

    public void Configure(int? zipCodePage = null) => _sevenZip.ZipCodePage = zipCodePage;

    public Task<IReadOnlyList<ArchiveEntry>> ListAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default) =>
        EngineFor(archivePath).ListAsync(archivePath, password, ct);

    public Task ExtractAsync(
        string archivePath,
        ExtractOptions options,
        CancellationToken ct = default) =>
        EngineFor(archivePath).ExtractAsync(archivePath, options, ct);

    public Task CompressAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        CompressOptions options,
        CancellationToken ct = default) =>
        _sevenZip.CompressAsync(archivePath, sourcePaths, options, ct);

    public Task TestAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default) =>
        EngineFor(archivePath).TestAsync(archivePath, password, ct);

    public Task AddAsync(
        string archivePath,
        IReadOnlyList<string> sourcePaths,
        string? password = null,
        CancellationToken ct = default) =>
        EngineFor(archivePath).AddAsync(archivePath, sourcePaths, password, ct);

    public Task DeleteAsync(
        string archivePath,
        IReadOnlyList<string> entryPaths,
        string? password = null,
        CancellationToken ct = default) =>
        EngineFor(archivePath).DeleteAsync(archivePath, entryPaths, password, ct);

    private IArchiveEngine EngineFor(string path)
    {
        if (!UnEggArchiveEngine.IsAlzOrEgg(path))
            return _sevenZip;

        return _unEgg.Value
            ?? throw new FileNotFoundException(
                "ALZ/EGG 지원에 UnEGG64.dll이 필요합니다. native/unegg/ 에 두세요.");
    }

    private static UnEggArchiveEngine? CreateUnEgg()
    {
        if (!OperatingSystem.IsWindows() || !UnEggArchiveEngine.IsAvailable())
            return null;
        try
        {
            return new UnEggArchiveEngine();
        }
        catch
        {
            return null;
        }
    }
}
