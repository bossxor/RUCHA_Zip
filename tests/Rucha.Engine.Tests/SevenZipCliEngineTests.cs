using Rucha.Core;
using Rucha.Engine;

namespace Rucha.Engine.Tests;

public class SevenZipCliEngineTests
{
    private static SevenZipCliEngine CreateEngine() => new();

    [Fact]
    public async Task Zip_roundtrip_list_extract_test()
    {
        var root = CreateTempDir();
        try
        {
            var src = Path.Combine(root, "src");
            Directory.CreateDirectory(src);
            var hello = Path.Combine(src, "hello.txt");
            await File.WriteAllTextAsync(hello, "rucha");

            var archive = Path.Combine(root, "a.zip");
            var engine = CreateEngine();
            await engine.CompressAsync(archive, [hello], new CompressOptions
            {
                Format = ArchiveFormat.Zip,
                Level = 5,
            });

            var entries = await engine.ListAsync(archive);
            Assert.Contains(entries, e => e.Path.Replace('\\', '/').EndsWith("hello.txt", StringComparison.Ordinal));

            await engine.TestAsync(archive);

            var outDir = Path.Combine(root, "out");
            await engine.ExtractAsync(archive, new ExtractOptions
            {
                DestinationDirectory = outDir,
                Overwrite = OverwritePolicy.Overwrite,
            });

            var extracted = Directory.GetFiles(outDir, "hello.txt", SearchOption.AllDirectories).Single();
            Assert.Equal("rucha", await File.ReadAllTextAsync(extracted));
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public async Task SevenZip_password_roundtrip()
    {
        var root = CreateTempDir();
        try
        {
            var src = Path.Combine(root, "src");
            Directory.CreateDirectory(src);
            var hello = Path.Combine(src, "secret.txt");
            await File.WriteAllTextAsync(hello, "secret-data");

            var archive = Path.Combine(root, "a.7z");
            var engine = CreateEngine();
            await engine.CompressAsync(archive, [hello], new CompressOptions
            {
                Format = ArchiveFormat.SevenZip,
                Level = 5,
                Password = "pass-123",
            });

            await engine.TestAsync(archive, "pass-123");

            var outDir = Path.Combine(root, "out");
            await engine.ExtractAsync(archive, new ExtractOptions
            {
                DestinationDirectory = outDir,
                Password = "pass-123",
                Overwrite = OverwritePolicy.Overwrite,
            });

            var extracted = Directory.GetFiles(outDir, "secret.txt", SearchOption.AllDirectories).Single();
            Assert.Equal("secret-data", await File.ReadAllTextAsync(extracted));
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public async Task List_rejects_zip_slip_path()
    {
        // Unit-level: PathSafety used by list parser path
        Assert.Throws<InvalidOperationException>(() =>
            PathSafety.EnsureAllSafe(new[] { "../escape.txt" }));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Zip_add_and_delete()
    {
        var root = CreateTempDir();
        try
        {
            var src = Path.Combine(root, "src");
            Directory.CreateDirectory(src);
            var a = Path.Combine(src, "a.txt");
            var b = Path.Combine(src, "b.txt");
            await File.WriteAllTextAsync(a, "A");
            await File.WriteAllTextAsync(b, "B");

            var archive = Path.Combine(root, "m.zip");
            var engine = CreateEngine();
            await engine.CompressAsync(archive, [a], new CompressOptions { Format = ArchiveFormat.Zip });
            await engine.AddAsync(archive, [b]);
            var listed = await engine.ListAsync(archive);
            Assert.Equal(2, listed.Count(e => e.Path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)));

            await engine.DeleteAsync(archive, ["b.txt"]);
            listed = await engine.ListAsync(archive);
            Assert.DoesNotContain(listed, e => e.Path.EndsWith("b.txt", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TryDelete(root);
        }
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rucha-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // ignore cleanup races
        }
    }
}
