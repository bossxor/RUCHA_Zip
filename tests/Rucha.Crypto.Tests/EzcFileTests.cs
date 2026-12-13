using System.Text;
using Rucha.Crypto;

namespace Rucha.Crypto.Tests;

public class EzcFileTests
{
    [Fact]
    public void IsEzc_Rejects_Renc()
    {
        var blob = RencFile.Encrypt(Encoding.UTF8.GetBytes("x"), "x.txt", "pw");
        var path = Path.GetTempFileName();
        File.WriteAllBytes(path, blob);
        try
        {
            Assert.False(EzcFile.IsEzc(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Decrypt_RoundTrip_CryptoApi()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var password = "test-password";
        var plain = Encoding.UTF8.GetBytes("hello rucha ezc test");
        var blob = EzcFile.EncryptWithCryptoApi(plain, password);

        Assert.Equal(new byte[] { 0x45, 0x5A, 0x43, 0x02, 0x04, 0x04, 0x08 }, blob[..7]);

        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ezc");
        await File.WriteAllBytesAsync(path, blob);
        try
        {
            Assert.True(EzcFile.IsEzc(path));
            var outDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(outDir);
            var outPath = await EzcFile.DecryptFileAsync(path, outDir, password);
            Assert.Equal(plain, await File.ReadAllBytesAsync(outPath));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
