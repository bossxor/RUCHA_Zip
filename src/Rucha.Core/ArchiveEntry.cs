namespace Rucha.Core;

public sealed record ArchiveEntry(
    string Path,
    long Size,
    long CompressedSize,
    DateTime? ModifiedUtc,
    bool IsDirectory,
    uint? Crc);
