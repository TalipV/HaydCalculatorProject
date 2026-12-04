using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NodaTime;

namespace HaydCalculator.Updates;

/// <summary>
/// Looks up the newest build in the rolling <c>latest</c> release on GitHub and remembers the
/// version it found, so the update dialog can be shown right at the next start.
/// </summary>
public partial class UpdateChecker(IPreferences preferences, IAppInfo appInfo, IClock clock, ILogger<UpdateChecker> logger)
{
    // from "git remote get-url origin"
    private const string Repository = "TalipV/HaydCalculatorProject";
    private const string ReleaseApiUrl = $"https://api.github.com/repos/{Repository}/releases/tags/latest";

    private const string LatestVersionKey = "UpdateCheck.LatestVersion";
    private const string SkippedVersionKey = "UpdateCheck.SkippedVersion";
    private const string LastCheckKey = "UpdateCheck.LastCheckUnixSeconds";

    // GitHub allows only 60 anonymous requests per hour and IP
    private static readonly Duration s_minCheckInterval = Duration.FromMinutes(5);

    private static readonly HttpClient s_httpClient = CreateHttpClient();

    private bool _isChecking;

    public static Uri DownloadPage { get; } = new($"https://github.com/{Repository}/releases/tag/latest");

    public string InstalledVersion => appInfo.VersionString;

    [GeneratedRegex(@"\d+(\.\d+)+")]
    private static partial Regex VersionPattern { get; }

    /// <summary>
    /// Compares two versions number by number; a missing number counts as 0 ("1.2" equals "1.2.0").
    /// </summary>
    public static int CompareVersions(string left, string right)
    {
        long[] leftParts = ParseVersion(left);
        long[] rightParts = ParseVersion(right);

        for (int i = 0; i < Math.Max(leftParts.Length, rightParts.Length); i++)
        {
            long leftPart = i < leftParts.Length ? leftParts[i] : 0;
            long rightPart = i < rightParts.Length ? rightParts[i] : 0;

            if (leftPart != rightPart)
            {
                return leftPart.CompareTo(rightPart);
            }
        }

        return 0;
    }

    /// <summary>
    /// The version from the last successful check, if the user has to be told about it: it is newer
    /// than the installed version and the user has not skipped it (or a later one).
    /// </summary>
    public string? GetVersionToAnnounce()
    {
        string? latestVersion = preferences.Get<string?>(LatestVersionKey, null);
        if (latestVersion is null || CompareVersions(latestVersion, InstalledVersion) <= 0)
        {
            return null;
        }

        string? skippedVersion = preferences.Get<string?>(SkippedVersionKey, null);
        return skippedVersion is not null && CompareVersions(latestVersion, skippedVersion) <= 0 ? null : latestVersion;
    }

    public void SkipVersion(string version)
    {
        preferences.Set(SkippedVersionKey, version);
    }

    /// <summary>
    /// Asks GitHub for the latest release, at most once per <see cref="s_minCheckInterval"/>.
    /// Failures (offline, HTTP error, unexpected answer) are only logged.
    /// </summary>
    /// <returns>
    /// Whether a release version was read and stored.
    /// </returns>
    public async Task<bool> CheckAsync()
    {
        if (_isChecking || !IsCheckDue())
        {
            return false;
        }

        _isChecking = true;
        try
        {
            preferences.Set(LastCheckKey, clock.GetCurrentInstant().ToUnixTimeSeconds());

            string? latestVersion = await FetchLatestVersionAsync();
            if (latestVersion is null)
            {
                return false;
            }

            logger.LogInformation("Update check: latest release is {LatestVersion}, installed is {InstalledVersion}", latestVersion, InstalledVersion);
            preferences.Set(LatestVersionKey, latestVersion);
            return true;
        }
        catch (Exception ex)
        {
            // offline, timeout, broken answer: never bother the user with it
            logger.LogWarning(ex, "Update check failed");
            return false;
        }
        finally
        {
            _isChecking = false;
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("HaydCalculator", null));
        return httpClient;
    }

    private static long[] ParseVersion(string version)
    {
        return [.. version.Split('.').Select(x => long.TryParse(x, out long number) ? number : 0)];
    }

    private bool IsCheckDue()
    {
        long lastCheck = preferences.Get(LastCheckKey, 0L);
        Instant now = clock.GetCurrentInstant();

        // a last check in the future means the device clock was changed; then it does not count
        return lastCheck == 0
            || Instant.FromUnixTimeSeconds(lastCheck) > now
            || now - Instant.FromUnixTimeSeconds(lastCheck) >= s_minCheckInterval;
    }

    private async Task<string?> FetchLatestVersionAsync()
    {
        using HttpResponseMessage response = await s_httpClient.GetAsync(ReleaseApiUrl);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Update check: GitHub answered with HTTP {StatusCode}", (int)response.StatusCode);
            return null;
        }

        await using Stream content = await response.Content.ReadAsStreamAsync();
        using JsonDocument release = await JsonDocument.ParseAsync(content);

        // the release exists for a moment without its APK while CI replaces it
        if (!release.RootElement.TryGetProperty("assets", out JsonElement assets)
            || assets.ValueKind != JsonValueKind.Array
            || assets.GetArrayLength() == 0)
        {
            logger.LogInformation("Update check: release has no assets, ignored");
            return null;
        }

        // the release title looks like "1.2.3 (build 45, 2026-12-04 10:15 CET)"
        string title = release.RootElement.TryGetProperty("name", out JsonElement name) ? name.GetString() ?? "" : "";
        Match match = VersionPattern.Match(title);
        if (!match.Success)
        {
            logger.LogWarning("Update check: no version in release title '{Title}'", title);
            return null;
        }

        return match.Value;
    }
}
