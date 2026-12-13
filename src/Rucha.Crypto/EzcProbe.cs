using System.Text;

namespace Rucha.Crypto;

/// <summary>
/// Best-effort header probe for EasyCrypt .ezc until full decrypt lands.
/// </summary>
public static class EzcProbe
{
    public static string Describe(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 16)
            return "Too small to be EasyCrypt 2.x";

        var hex = Convert.ToHexString(bytes.AsSpan(0, Math.Min(32, bytes.Length)));
        var ascii = Encoding.ASCII.GetString(bytes.AsSpan(0, Math.Min(16, bytes.Length))
            .ToArray()
            .Select(b => b is >= 32 and < 127 ? b : (byte)'.')
            .ToArray());

        return $"Size={bytes.Length}\nASCII[0..16]={ascii}\nHEX[0..32]={hex}\n\n" +
               "Save this output with a known-password sample to finish Phase 9a.";
    }
}
