using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Rucha.App.Services;

/// <summary>
/// Optional GitHub Releases check. Default OFF — no ads, no background polling.
/// </summary>
public static class UpdateChecker
{
    private const string Api = "https://api.github.com/repos/bossxor/RUCHA_Zip/releases/latest";

    public static async Task<string?> CheckLatestTagAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("RuchaZip");
        var release = await http.GetFromJsonAsync<GitHubRelease>(Api, ct);
        return release?.TagName;
    }

    private sealed class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }
    }
}
