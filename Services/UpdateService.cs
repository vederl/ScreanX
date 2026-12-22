using System;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace ScreanX.Services
{
    public sealed class UpdateCheckResult
    {
        public bool UpdateAvailable { get; init; }
        public string CurrentVersion { get; init; } = "1.0.0";
        public string LatestVersion { get; init; } = "1.0.0";
        public string ReleaseUrl { get; init; } = "https://github.com/vederl/ScreanX/releases";
        public string? Notes { get; init; }
        public string? Error { get; init; }
    }

    public static class UpdateService
    {
        private const string LatestReleaseApi = "https://api.github.com/repos/vederl/ScreanX/releases/latest";
        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(8)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ScreanX-Updater/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        public static string GetCurrentVersion()
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v != null ? $"{v.Major}.{v.Minor}.{v.Build}" : "1.0.0";
        }

        public static async Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            string currentStr = GetCurrentVersion();
            try
            {
                using var resp = await Http.GetAsync(LatestReleaseApi).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = currentStr,
                        LatestVersion = currentStr,
                        Error = $"GitHub HTTP {(int)resp.StatusCode}"
                    };
                }

                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? currentStr : currentStr;
                string htmlUrl = root.TryGetProperty("html_url", out var urlEl)
                    ? urlEl.GetString() ?? "https://github.com/vederl/ScreanX/releases"
                    : "https://github.com/vederl/ScreanX/releases";
                string? body = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() : null;

                string cleanLatest = tag.TrimStart('v', 'V');
                bool newer = Version.TryParse(cleanLatest, out var latestVer)
                    && Version.TryParse(currentStr, out var curVer)
                    && latestVer > curVer;

                return new UpdateCheckResult
                {
                    UpdateAvailable = newer,
                    CurrentVersion = currentStr,
                    LatestVersion = cleanLatest,
                    ReleaseUrl = htmlUrl,
                    Notes = body
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    CurrentVersion = currentStr,
                    LatestVersion = currentStr,
                    Error = ex.Message
                };
            }
        }
    }
}
