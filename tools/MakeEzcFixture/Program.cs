using System.Text;
using Rucha.Crypto;
var outPath = @"f:\AI\tool\rucha_zip\tests\fixtures\hello.ezc";
Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
var plain = Encoding.UTF8.GetBytes("rucha-ezc-golden-v1");
var blob = EzcFile.EncryptWithCryptoApi(plain, "golden-password");
File.WriteAllBytes(outPath, blob);
Console.WriteLine(Encoding.UTF8.GetString(EzcFile.Decrypt(blob, "golden-password")));
Console.WriteLine(outPath + " " + blob.Length);
