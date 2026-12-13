using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Rucha.Crypto;

/// <summary>
/// Open Rucha encrypted container (.renc). Not EasyCrypt .ezc.
/// Layout: magic "RENC" | ver u8=1 | iter u32 BE | salt16 | nonce12 | nameLen u16 BE | name utf8 | ciphertext+tag
/// </summary>
public static class RencFile
{
    private static readonly byte[] Magic = "RENC"u8.ToArray();
    private const byte Version = 1;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int KeySize = 32;
    private const int TagSize = 16;
    private const int DefaultIterations = 210_000;

    public static async Task EncryptFileAsync(string inputPath, string outputPath, string password, CancellationToken ct = default)
    {
        var plain = await File.ReadAllBytesAsync(inputPath, ct);
        var name = Path.GetFileName(inputPath);
        var blob = Encrypt(plain, name, password);
        await File.WriteAllBytesAsync(outputPath, blob, ct);
    }

    public static async Task<string> DecryptFileAsync(
        string inputPath,
        string outputDirectory,
        string password,
        CancellationToken ct = default,
        Func<string, string>? resolveCollision = null)
    {
        var blob = await File.ReadAllBytesAsync(inputPath, ct);
        var (name, plain) = Decrypt(blob, password);
        Directory.CreateDirectory(outputDirectory);
        var safeName = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(safeName))
            safeName = "decrypted.bin";
        var outPath = Path.Combine(outputDirectory, safeName);
        if (File.Exists(outPath) && resolveCollision is not null)
            outPath = resolveCollision(outPath);
        await File.WriteAllBytesAsync(outPath, plain, ct);
        return outPath;
    }

    public static byte[] Encrypt(byte[] plain, string originalFileName, string password, int iterations = DefaultIterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = DeriveKey(password, salt, iterations);
        var nameBytes = Encoding.UTF8.GetBytes(originalFileName);
        if (nameBytes.Length > ushort.MaxValue)
            throw new InvalidOperationException("File name too long.");

        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize))
            aes.Encrypt(nonce, plain, cipher, tag, nameBytes);

        using var ms = new MemoryStream();
        ms.Write(Magic);
        ms.WriteByte(Version);
        Span<byte> iterBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(iterBuf, (uint)iterations);
        ms.Write(iterBuf);
        ms.Write(salt);
        ms.Write(nonce);
        Span<byte> nameLen = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(nameLen, (ushort)nameBytes.Length);
        ms.Write(nameLen);
        ms.Write(nameBytes);
        ms.Write(cipher);
        ms.Write(tag);
        return ms.ToArray();
    }

    public static (string OriginalFileName, byte[] Plain) Decrypt(byte[] blob, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        if (blob.Length < Magic.Length + 1 + 4 + SaltSize + NonceSize + 2 + TagSize)
            throw new InvalidDataException("Not a valid .renc file.");

        var offset = 0;
        if (!blob.AsSpan(0, 4).SequenceEqual(Magic))
            throw new InvalidDataException("Not a .renc file (bad magic).");
        offset = 4;
        var ver = blob[offset++];
        if (ver != Version)
            throw new InvalidDataException($"Unsupported .renc version: {ver}");

        var iterations = (int)BinaryPrimitives.ReadUInt32BigEndian(blob.AsSpan(offset, 4));
        offset += 4;
        var salt = blob.AsSpan(offset, SaltSize).ToArray();
        offset += SaltSize;
        var nonce = blob.AsSpan(offset, NonceSize).ToArray();
        offset += NonceSize;
        var nameLen = BinaryPrimitives.ReadUInt16BigEndian(blob.AsSpan(offset, 2));
        offset += 2;
        if (offset + nameLen + TagSize > blob.Length)
            throw new InvalidDataException("Corrupt .renc header.");
        var nameBytes = blob.AsSpan(offset, nameLen).ToArray();
        offset += nameLen;
        var cipherLen = blob.Length - offset - TagSize;
        if (cipherLen < 0)
            throw new InvalidDataException("Corrupt .renc body.");
        var cipher = blob.AsSpan(offset, cipherLen).ToArray();
        offset += cipherLen;
        var tag = blob.AsSpan(offset, TagSize).ToArray();

        var key = DeriveKey(password, salt, iterations);
        var plain = new byte[cipherLen];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipher, tag, plain, nameBytes);
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException("Wrong password or corrupt file.", ex);
        }

        return (Encoding.UTF8.GetString(nameBytes), plain);
    }

    public static bool IsRenc(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            Span<byte> head = stackalloc byte[4];
            if (fs.Read(head) < 4)
                return false;
            return head.SequenceEqual(Magic);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] DeriveKey(string password, byte[] salt, int iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            KeySize);
    }
}
