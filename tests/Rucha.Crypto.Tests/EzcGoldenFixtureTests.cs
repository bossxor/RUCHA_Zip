using System.Text;
using Rucha.Crypto;

namespace Rucha.Crypto.Tests;

public class EzcGoldenFixtureTests
{
    [Fact]
    public async Task Golden_Fixture_Decrypts()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var path = FindFixture("hello.ezc");
        Assert.True(File.Exists(path), "Missing tests/fixtures/hello.ezc");
        Assert.True(EzcFile.IsEzc(path));

        var outDir = Path.Combine(Path.GetTempPath(), "rucha-ezc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outDir);
        try
        {
            var outPath = await EzcFile.DecryptFileAsync(path, outDir, "golden-password");
            Assert.Equal("rucha-ezc-golden-v1", await File.ReadAllTextAsync(outPath));
        }
        finally
        {
            try { Directory.Delete(outDir, true); } catch { }
        }
    }

    private static string FindFixture(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "tests", "fixtures", name);
            if (File.Exists(candidate))
                return candidate;
        }

        return Path.Combine(AppContext.BaseDirectory, name);
    }
}
