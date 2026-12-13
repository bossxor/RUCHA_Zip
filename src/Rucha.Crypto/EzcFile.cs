using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Rucha.Crypto;

/// <summary>
/// EasyCrypt 2.x (.ezc) reader.
/// Header (WriteFile 7 bytes): ASCII "EZC" + 0x02 + 0x04 0x04 0x08.
/// Key path: CryptoAPI SHA-512 hash of UTF-16LE password → CryptDeriveKey(CALG_AES_256).
/// </summary>
public static class EzcFile
{
    private static readonly byte[] Magic = [0x45, 0x5A, 0x43, 0x02, 0x04, 0x04, 0x08];

    private const uint ProvRsaAes = 24; // PROV_RSA_AES
    private const uint CryptVerifyContext = 0xF0000000;
    private const uint CalgSha512 = 0x0000800e;
    private const uint CalgAes256 = 0x00006610;
    private const uint CryptExportable = 1;
    private const int KpIv = 1;
    private const int KpMode = 4;
    private const int CryptModeCbc = 1;

    public static bool IsEzc(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            Span<byte> hdr = stackalloc byte[Magic.Length];
            if (fs.Read(hdr) < Magic.Length)
                return false;
            return hdr.SequenceEqual(Magic);
        }
        catch
        {
            return false;
        }
    }

    public static async Task<string> DecryptFileAsync(
        string inputPath,
        string outputDirectory,
        string password,
        CancellationToken ct = default,
        Func<string, string>? resolveCollision = null)
    {
        var blob = await File.ReadAllBytesAsync(inputPath, ct);
        var plain = Decrypt(blob, password);
        Directory.CreateDirectory(outputDirectory);

        var baseName = Path.GetFileName(inputPath);
        if (baseName.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase))
            baseName = baseName[..^4];
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "decrypted.bin";

        var outPath = Path.Combine(outputDirectory, baseName);
        if (File.Exists(outPath) && resolveCollision is not null)
            outPath = resolveCollision(outPath);

        await File.WriteAllBytesAsync(outPath, plain, ct);
        return outPath;
    }

    /// <summary>Build .ezc blob via CryptoAPI (same stack EasyCrypt uses). Write path for tests / interop checks only.</summary>
    public static byte[] EncryptWithCryptoApi(byte[] plain, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var cipher = CryptTransform(plain, password, encrypt: true);
        var blob = new byte[Magic.Length + cipher.Length];
        Magic.CopyTo(blob, 0);
        cipher.CopyTo(blob, Magic.Length);
        return blob;
    }

    public static byte[] Decrypt(byte[] blob, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        if (blob.Length <= Magic.Length)
            throw new InvalidDataException("Not a valid EasyCrypt 2.x .ezc file.");
        if (!blob.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException("Unsupported .ezc header (need EasyCrypt 2.x).");

        var cipher = blob.AsSpan(Magic.Length).ToArray();

        try
        {
            return CryptTransform(cipher, password, encrypt: false);
        }
        catch (CryptographicException)
        {
            // Managed fallbacks if CryptDeriveKey layout differs on some hosts.
        }

        var key = SHA512.HashData(Encoding.Unicode.GetBytes(password))[..32];
        Exception? last = null;
        foreach (var mode in new[] { CipherMode.CBC, CipherMode.ECB })
        {
            try
            {
                using var aes = Aes.Create();
                aes.Key = key;
                aes.Mode = mode;
                aes.Padding = PaddingMode.PKCS7;
                if (mode == CipherMode.CBC)
                    aes.IV = new byte[16];
                return aes.CreateDecryptor().TransformFinalBlock(cipher, 0, cipher.Length);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        throw new CryptographicException(
            "EasyCrypt 복호화 실패 (암호 오류 또는 미지원 변형). " + (last?.Message ?? ""));
    }

    private static byte[] CryptTransform(byte[] data, string password, bool encrypt)
    {
        if (!CryptAcquireContext(out var hProv, null, null, ProvRsaAes, CryptVerifyContext))
            throw new CryptographicException("CryptAcquireContext failed: " + Marshal.GetLastWin32Error());

        try
        {
            if (!CryptCreateHash(hProv, CalgSha512, IntPtr.Zero, 0, out var hHash))
                throw new CryptographicException("CryptCreateHash failed: " + Marshal.GetLastWin32Error());

            try
            {
                var pwd = Encoding.Unicode.GetBytes(password);
                if (!CryptHashData(hHash, pwd, (uint)pwd.Length, 0))
                    throw new CryptographicException("CryptHashData failed: " + Marshal.GetLastWin32Error());

                if (!CryptDeriveKey(hProv, CalgAes256, hHash, CryptExportable, out var hKey))
                    throw new CryptographicException("CryptDeriveKey failed: " + Marshal.GetLastWin32Error());

                try
                {
                    var mode = BitConverter.GetBytes(CryptModeCbc);
                    CryptSetKeyParam(hKey, KpMode, mode, 0);
                    CryptSetKeyParam(hKey, KpIv, new byte[16], 0);

                    // CryptEncrypt may grow buffer by one block for padding.
                    var buf = new byte[data.Length + (encrypt ? 32 : 0)];
                    Buffer.BlockCopy(data, 0, buf, 0, data.Length);
                    var len = (uint)data.Length;

                    var ok = encrypt
                        ? CryptEncrypt(hKey, IntPtr.Zero, true, 0, buf, ref len, (uint)buf.Length)
                        : CryptDecrypt(hKey, IntPtr.Zero, true, 0, buf, ref len);
                    if (!ok)
                        throw new CryptographicException(
                            (encrypt ? "CryptEncrypt" : "CryptDecrypt") + " failed: " + Marshal.GetLastWin32Error());

                    var result = new byte[len];
                    Buffer.BlockCopy(buf, 0, result, 0, (int)len);
                    return result;
                }
                finally
                {
                    CryptDestroyKey(hKey);
                }
            }
            finally
            {
                CryptDestroyHash(hHash);
            }
        }
        finally
        {
            CryptReleaseContext(hProv, 0);
        }
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptAcquireContext(out IntPtr hProv, string? container, string? provider, uint provType, uint flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptReleaseContext(IntPtr hProv, uint flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptCreateHash(IntPtr hProv, uint algId, IntPtr hKey, uint flags, out IntPtr hHash);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptHashData(IntPtr hHash, byte[] data, uint dataLen, uint flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptDestroyHash(IntPtr hHash);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptDeriveKey(IntPtr hProv, uint algId, IntPtr hBaseData, uint flags, out IntPtr hKey);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptDestroyKey(IntPtr hKey);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptSetKeyParam(IntPtr hKey, int param, byte[] pbData, uint flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptDecrypt(IntPtr hKey, IntPtr hHash, bool final, uint flags, byte[] data, ref uint dataLen);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CryptEncrypt(
        IntPtr hKey, IntPtr hHash, bool final, uint flags, byte[] data, ref uint dataLen, uint bufLen);
}
