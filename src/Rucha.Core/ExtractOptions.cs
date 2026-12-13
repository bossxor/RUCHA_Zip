namespace Rucha.Core;

public sealed class ExtractOptions
{
    public required string DestinationDirectory { get; init; }
    public string? Password { get; init; }
    public OverwritePolicy Overwrite { get; init; } = OverwritePolicy.Overwrite;
    public IReadOnlyList<string>? Paths { get; init; }
}
