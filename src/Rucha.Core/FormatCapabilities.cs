namespace Rucha.Core;

public static class FormatCapabilities
{
    public static string Describe(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return ext switch
        {
            "zip" or "zipx" or "jar" or "war" or "apk" or "ipa" or "xpi" =>
                "ZIP 계열 — 읽기/쓰기(ZIP) 지원",
            "7z" => "7Z — 읽기/쓰기/SFX 지원",
            "rar" or "001" => "RAR/분할 — 읽기 위주 (쓰기는 미지원)",
            "tar" or "gz" or "tgz" or "bz2" or "xz" or "txz" or "lzma" or "lz4" or "z" =>
                "UNIX 계열 — 7-Zip으로 읽기, 일부 쓰기",
            "iso" or "wim" or "udf" or "img" or "isz" =>
                "디스크 이미지 — 읽기 위주",
            "alz" or "egg" =>
                "ALZ/EGG — UnEGG 모듈로 읽기/풀기 (쓰기 미지원, 비상업 배포)",
            "renc" => "Rucha 암호화 컨테이너 — 암/복호화 지원",
            "ezc" => "EasyCrypt 2.x — AES-256/SHA-512 기반 복호화 시도",
            _ => "포맷에 따라 7-Zip 읽기 시도 (쓰기 제한 가능)",
        };
    }

    public static bool SupportsModify(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return ext is "zip" or "7z";
    }
}
