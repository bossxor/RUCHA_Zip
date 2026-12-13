using Rucha.Crypto;

namespace Rucha.Crypto.Tests;

public class RencFileTests
{
    [Fact]
    public async Task Roundtrip_file()
    {
        var root = Path.Combine(Path.GetTempPath(), "rucha-renc", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var src = Path.Combine(root, "note.txt");
            await File.WriteAllTextAsync(src, "hello-renc");
            var enc = Path.Combine(root, "note.txt.renc");
            await RencFile.EncryptFileAsync(src, enc, "pw-1234");
            Assert.True(RencFile.IsRenc(enc));

            var outDir = Path.Combine(root, "out");
            var dec = await RencFile.DecryptFileAsync(enc, outDir, "pw-1234");
            Assert.Equal("note.txt", Path.GetFileName(dec));
            Assert.Equal("hello-renc", await File.ReadAllTextAsync(dec));
        }
        finally
        {
            try { Directory.Delete(root, true); } catch { }
        }
    }

    [Fact]
    public void Wrong_password_fails()
    {
        var blob = RencFile.Encrypt("data"u8.ToArray(), "a.bin", "good");
        Assert.Throws<InvalidOperationException>(() => RencFile.Decrypt(blob, "bad"));
    }
}
