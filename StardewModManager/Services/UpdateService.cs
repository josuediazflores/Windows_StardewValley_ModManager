using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StardewModManager.Services;

public static class UpdateService
{
    private const string GitHubReleasesUrl =
        "https://api.github.com/repos/josuediazflores/Windows_StardewValley_ModManager/releases/latest";

    private static readonly HttpClient HttpClient = new();

    public static string CurrentVersion
    {
        get
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            return version != null ? $"{version.Major}.{version.Minor}.{version.Build}" : "1.0.0";
        }
    }

    static UpdateService()
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "StardewModManager/1.0.0 (Windows)");
    }

    public static async Task<AppUpdate?> CheckForUpdate()
    {
        try
        {
            var response = await HttpClient.GetAsync(GitHubReleasesUrl);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var release = JsonSerializer.Deserialize<GitHubRelease>(json);

            if (release == null)
                return null;

            var latestVersion = release.TagName?.TrimStart('v') ?? "";

            if (!IsNewer(latestVersion, CurrentVersion))
                return null;

            string? downloadUrl = null;
            if (release.Assets != null)
            {
                var windowsAsset = release.Assets.FirstOrDefault(a =>
                    a.Name != null &&
                    a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                    a.Name.Contains("win", StringComparison.OrdinalIgnoreCase));

                downloadUrl = windowsAsset?.BrowserDownloadUrl
                              ?? release.Assets.FirstOrDefault(a =>
                                  a.Name != null &&
                                  a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))?.BrowserDownloadUrl;
            }

            return new AppUpdate
            {
                Version = latestVersion,
                ReleaseNotes = release.Body ?? "",
                DownloadUrl = downloadUrl ?? "",
                PublishedAt = release.PublishedAt
            };
        }
        catch
        {
            return null;
        }
    }

    public static async Task DownloadAndInstall(AppUpdate update)
    {
        if (string.IsNullOrEmpty(update.DownloadUrl))
            throw new InvalidOperationException("No download URL available for this update.");

        var tempDir = Path.Combine(Path.GetTempPath(), "StardewModManager_Update_" + Guid.NewGuid().ToString("N"));
        var zipPath = Path.Combine(tempDir, "update.zip");

        try
        {
            Directory.CreateDirectory(tempDir);

            // Download the update ZIP
            using (var response = await HttpClient.GetAsync(update.DownloadUrl))
            {
                response.EnsureSuccessStatusCode();
                using var stream = await response.Content.ReadAsStreamAsync();
                using var fileStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None);
                await stream.CopyToAsync(fileStream);
            }

            // Extract update
            var extractDir = Path.Combine(tempDir, "extracted");
            ZipFile.ExtractToDirectory(zipPath, extractDir);

            // Get current executable location
            var currentExe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (currentExe == null)
                throw new InvalidOperationException("Unable to determine current executable path.");

            var installDir = Path.GetDirectoryName(currentExe)!;

            // Create a batch script to replace files and relaunch
            var batchPath = Path.Combine(tempDir, "update.bat");
            var batchContent = $@"@echo off
timeout /t 2 /nobreak > nul
xcopy /s /y ""{extractDir}\*"" ""{installDir}\""
start """" ""{currentExe}""
del ""%~f0""
";
            File.WriteAllText(batchPath, batchContent);

            // Run the batch script and exit
            Process.Start(new ProcessStartInfo
            {
                FileName = batchPath,
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            Environment.Exit(0);
        }
        catch
        {
            // Clean up on failure
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
            throw;
        }
    }

    public static bool IsNewer(string latest, string current)
    {
        var latestParts = ParseVersion(latest);
        var currentParts = ParseVersion(current);

        for (int i = 0; i < Math.Max(latestParts.Length, currentParts.Length); i++)
        {
            var l = i < latestParts.Length ? latestParts[i] : 0;
            var c = i < currentParts.Length ? currentParts[i] : 0;

            if (l > c) return true;
            if (l < c) return false;
        }

        return false;
    }

    private static int[] ParseVersion(string version)
    {
        if (string.IsNullOrEmpty(version))
            return new[] { 0 };

        return version
            .Split('.', '-')
            .Select(part => int.TryParse(part, out var num) ? num : 0)
            .ToArray();
    }
}

public class AppUpdate
{
    public string Version { get; set; } = string.Empty;
    public string ReleaseNotes { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }
}

public class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("published_at")]
    public DateTime? PublishedAt { get; set; }

    [JsonPropertyName("assets")]
    public List<GitHubAsset>? Assets { get; set; }
}

public class GitHubAsset
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl { get; set; }

    [JsonPropertyName("size")]
    public long Size { get; set; }
}
