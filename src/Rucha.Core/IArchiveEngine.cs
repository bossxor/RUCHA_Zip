namespace Rucha.Core;

public interface IArchiveEngine
{
    Task<IReadOnlyList<ArchiveEntry>> ListAsync(string archivePath, string? password = null, CancellationToken ct = default);

    Task ExtractAsync(string archivePath, ExtractOptions options, CancellationToken ct = default);

    Task CompressAsync(string archivePath, IReadOnlyList<string> sourcePaths, CompressOptions options, CancellationToken ct = default);

    Task TestAsync(string archivePath, string? password = null, CancellationToken ct = default);

    Task AddAsync(string archivePath, IReadOnlyList<string> sourcePaths, string? password = null, CancellationToken ct = default);

    Task DeleteAsync(string archivePath, IReadOnlyList<string> entryPaths, string? password = null, CancellationToken ct = default);
}
