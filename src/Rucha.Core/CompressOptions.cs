namespace Rucha.Core;

public sealed class CompressOptions
{
    public required ArchiveFormat Format { get; init; }
    public int Level { get; init; } = 5; // 0..9
    public string? Password { get; init; }
}
