using Rucha.Engine;

namespace Rucha.Engine.Tests;

public class UnEggArchiveEngineTests
{
    [Fact]
    public void IsAlzOrEgg_Detects_Extensions()
    {
        Assert.True(UnEggArchiveEngine.IsAlzOrEgg(@"C:\a\b.alz"));
        Assert.True(UnEggArchiveEngine.IsAlzOrEgg(@"C:\a\b.EGG"));
        Assert.False(UnEggArchiveEngine.IsAlzOrEgg(@"C:\a\b.zip"));
    }

    [Fact]
    public void Locator_Finds_Bundled_Dll()
    {
        Assert.True(UnEggArchiveEngine.IsAvailable());
        Assert.NotNull(UnEggLocator.FindDll());
    }

    [Fact]
    public async Task Rejects_Zip_As_Invalid_AlzEgg()
    {
        if (!OperatingSystem.IsWindows() || !UnEggArchiveEngine.IsAvailable())
            return;

        var zip = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".alz");
        await File.WriteAllBytesAsync(zip, [0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0x00, 0x00]);
        try
        {
            var engine = new UnEggArchiveEngine();
            await Assert.ThrowsAnyAsync<Exception>(() => engine.ListAsync(zip));
        }
        finally
        {
            File.Delete(zip);
        }
    }
}
