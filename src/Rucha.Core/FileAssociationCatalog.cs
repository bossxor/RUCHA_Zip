namespace Rucha.Core;

public sealed record AssociationItem(string Extension, string Group, bool Essential = false);

public static class FileAssociationCatalog
{
    public static IReadOnlyList<AssociationItem> All { get; } =
    [
        // Archive
        new("zip", "압축 파일", true),
        new("zipx", "압축 파일"),
        new("rar", "압축 파일", true),
        new("7z", "압축 파일", true),
        new("alz", "압축 파일"),
        new("egg", "압축 파일"),
        new("cab", "압축 파일"),
        new("001", "압축 파일"),
        new("arj", "압축 파일"),
        new("lha", "압축 파일"),
        new("lzh", "압축 파일"),
        new("zpaq", "압축 파일"),
        new("zst", "압축 파일"),
        new("zstd", "압축 파일"),
        new("br", "압축 파일"),
        new("pea", "압축 파일"),
        // UNIX
        new("tar", "UNIX 계열 압축 파일", true),
        new("gz", "UNIX 계열 압축 파일", true),
        new("tgz", "UNIX 계열 압축 파일", true),
        new("bz", "UNIX 계열 압축 파일"),
        new("bz2", "UNIX 계열 압축 파일"),
        new("tbz", "UNIX 계열 압축 파일"),
        new("tbz2", "UNIX 계열 압축 파일"),
        new("xz", "UNIX 계열 압축 파일", true),
        new("txz", "UNIX 계열 압축 파일"),
        new("lzma", "UNIX 계열 압축 파일"),
        new("tlz", "UNIX 계열 압축 파일"),
        new("lz", "UNIX 계열 압축 파일"),
        new("lz4", "UNIX 계열 압축 파일"),
        new("z", "UNIX 계열 압축 파일"),
        // Other
        new("jar", "기타 압축 파일"),
        new("war", "기타 압축 파일"),
        new("apk", "기타 압축 파일"),
        new("ipa", "기타 압축 파일"),
        new("xpi", "기타 압축 파일"),
        new("deb", "기타 압축 파일"),
        new("asar", "기타 압축 파일"),
        // Images
        new("iso", "CD/DVD 이미지", true),
        new("img", "CD/DVD 이미지"),
        new("isz", "CD/DVD 이미지"),
        new("udf", "CD/DVD 이미지"),
        new("wim", "CD/DVD 이미지"),
        new("bin", "CD/DVD 이미지"),
        // Rucha crypto
        new("renc", "Rucha 암호화", true),
        new("ezc", "Rucha 암호화", true),
    ];

    public static IEnumerable<string> EssentialExtensions =>
        All.Where(a => a.Essential).Select(a => a.Extension);

    public static IEnumerable<IGrouping<string, AssociationItem>> ByGroup() =>
        All.GroupBy(a => a.Group);
}
