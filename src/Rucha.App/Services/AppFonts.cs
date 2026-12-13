namespace Rucha.App.Services;

public static class AppFonts
{
    private static readonly string[] TitleCandidates =
    [
        "Pretendard ExtraBold",
        "Pretendard",
        "Segoe UI Variable Display",
        "Malgun Gothic",
        "Segoe UI",
    ];

    private static readonly string[] BodyCandidates =
    [
        "Pretendard SemiBold",
        "Pretendard",
        "Segoe UI Variable Text",
        "Malgun Gothic",
        "Segoe UI",
    ];

    public static string ResolvedFamily { get; private set; } = "Segoe UI";
    public static bool UsedPretendard { get; private set; }

    public static Font Title(float size) => new(Pick(TitleCandidates, bold: true), size, FontStyle.Bold);

    public static Font Body(float size) => new(Pick(BodyCandidates, bold: false), size, FontStyle.Regular);

    public static Font BodySemi(float size) => new(Pick(BodyCandidates, bold: true), size, FontStyle.Bold);

    private static string Pick(string[] names, bool bold)
    {
        foreach (var name in names)
        {
            try
            {
                using var probe = new Font(name, 10f, bold ? FontStyle.Bold : FontStyle.Regular);
                if (string.Equals(probe.Name, name, StringComparison.OrdinalIgnoreCase)
                    || probe.Name.Contains("Pretendard", StringComparison.OrdinalIgnoreCase)
                    || (name.StartsWith("Segoe", StringComparison.Ordinal) && probe.Name.StartsWith("Segoe", StringComparison.Ordinal)))
                {
                    ResolvedFamily = probe.Name;
                    UsedPretendard = probe.Name.Contains("Pretendard", StringComparison.OrdinalIgnoreCase);
                    return probe.Name;
                }
            }
            catch
            {
                // try next
            }
        }

        ResolvedFamily = SystemFonts.MessageBoxFont?.FontFamily.Name ?? "Segoe UI";
        UsedPretendard = false;
        return ResolvedFamily;
    }
}
