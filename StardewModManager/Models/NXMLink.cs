using System.Web;

namespace StardewModManager.Models;

public class NXMLink
{
    public int ModId { get; set; }
    public int FileId { get; set; }
    public string? Key { get; set; }
    public string? Expires { get; set; }

    public NXMLink() { }

    public NXMLink(string url)
    {
        // Parse nxm://stardewvalley/mods/{modId}/files/{fileId}?key=...&expires=...
        if (!url.StartsWith("nxm://", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid NXM link: must start with nxm://");

        var uri = new Uri(url);

        var segments = uri.AbsolutePath.Trim('/').Split('/');
        // Expected: mods/{modId}/files/{fileId}
        if (segments.Length < 4 || segments[0] != "mods" || segments[2] != "files")
            throw new ArgumentException("Invalid NXM link: unexpected path format");

        if (!int.TryParse(segments[1], out int modId))
            throw new ArgumentException("Invalid NXM link: could not parse mod ID");

        if (!int.TryParse(segments[3], out int fileId))
            throw new ArgumentException("Invalid NXM link: could not parse file ID");

        ModId = modId;
        FileId = fileId;

        var query = HttpUtility.ParseQueryString(uri.Query);
        Key = query["key"];
        Expires = query["expires"];
    }
}
