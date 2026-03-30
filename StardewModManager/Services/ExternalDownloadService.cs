using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace StardewModManager.Services;

public static class ExternalDownloadService
{
    private static readonly HttpClient HttpClient = new();

    static ExternalDownloadService()
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "StardewModManager/1.0.0 (Windows)");
    }

    public static async Task<string> DownloadFile(string url, string destDir)
    {
        Directory.CreateDirectory(destDir);

        // Handle Google Drive URLs
        var resolvedUrl = ResolveGoogleDriveUrl(url);

        var response = await HttpClient.GetAsync(resolvedUrl, HttpCompletionOption.ResponseHeadersRead);

        // Google Drive may return an intermediate confirmation page for large files
        if (IsGoogleDriveUrl(url))
        {
            var confirmUrl = await HandleGoogleDriveConfirmation(response, resolvedUrl);
            if (confirmUrl != null)
            {
                response.Dispose();
                response = await HttpClient.GetAsync(confirmUrl, HttpCompletionOption.ResponseHeadersRead);
            }
        }

        response.EnsureSuccessStatusCode();

        // Determine filename from Content-Disposition header, URL, or fallback
        var fileName = GetFileNameFromResponse(response, url);
        var filePath = Path.Combine(destDir, fileName);

        using var stream = await response.Content.ReadAsStreamAsync();
        using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await stream.CopyToAsync(fileStream);

        return filePath;
    }

    private static string ResolveGoogleDriveUrl(string url)
    {
        // Convert Google Drive share URLs to direct download URLs
        // Format: https://drive.google.com/file/d/{fileId}/view
        var match = Regex.Match(url, @"drive\.google\.com/file/d/([^/]+)");
        if (match.Success)
        {
            var fileId = match.Groups[1].Value;
            return $"https://drive.google.com/uc?export=download&id={fileId}";
        }

        // Format: https://drive.google.com/open?id={fileId}
        match = Regex.Match(url, @"drive\.google\.com/open\?id=([^&]+)");
        if (match.Success)
        {
            var fileId = match.Groups[1].Value;
            return $"https://drive.google.com/uc?export=download&id={fileId}";
        }

        return url;
    }

    private static bool IsGoogleDriveUrl(string url)
    {
        return url.Contains("drive.google.com", StringComparison.OrdinalIgnoreCase) ||
               url.Contains("docs.google.com", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string?> HandleGoogleDriveConfirmation(HttpResponseMessage response, string url)
    {
        // Google Drive shows a virus scan warning for large files, requiring a confirmation token
        if (response.Content.Headers.ContentType?.MediaType?.Contains("text/html") == true)
        {
            var html = await response.Content.ReadAsStringAsync();

            // Look for the confirmation token
            var confirmMatch = Regex.Match(html, @"confirm=([0-9A-Za-z_-]+)");
            if (confirmMatch.Success)
            {
                var confirm = confirmMatch.Groups[1].Value;
                return url + $"&confirm={confirm}";
            }

            // Newer Google Drive format uses a UUID token
            var uuidMatch = Regex.Match(html, @"uuid=([0-9A-Za-z_-]+)");
            if (uuidMatch.Success)
            {
                var uuid = uuidMatch.Groups[1].Value;
                return url + $"&confirm=t&uuid={uuid}";
            }
        }

        return null;
    }

    private static string GetFileNameFromResponse(HttpResponseMessage response, string originalUrl)
    {
        // Try Content-Disposition header first
        var contentDisposition = response.Content.Headers.ContentDisposition;
        if (contentDisposition != null)
        {
            var fileName = contentDisposition.FileNameStar ?? contentDisposition.FileName;
            if (!string.IsNullOrEmpty(fileName))
            {
                return fileName.Trim('"').Trim();
            }
        }

        // Try to extract from URL
        try
        {
            var uri = new Uri(originalUrl);
            var urlFileName = Path.GetFileName(uri.LocalPath);
            if (!string.IsNullOrEmpty(urlFileName) && urlFileName.Contains('.'))
            {
                return urlFileName;
            }
        }
        catch
        {
            // Ignore URL parsing errors
        }

        // Fallback
        return "download.zip";
    }
}
