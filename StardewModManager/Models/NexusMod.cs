using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public class NexusModInfo
{
    [JsonPropertyName("mod_id")]
    public int ModId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("picture_url")]
    public string? PictureUrl { get; set; }

    [JsonPropertyName("endorsement_count")]
    public int? EndorsementCount { get; set; }

    [JsonPropertyName("mod_downloads")]
    public int? ModDownloads { get; set; }

    [JsonPropertyName("mod_unique_downloads")]
    public int? ModUniqueDownloads { get; set; }

    [JsonPropertyName("category_id")]
    public int? CategoryId { get; set; }

    [JsonPropertyName("available")]
    public bool? Available { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("uploaded_by")]
    public string? UploadedBy { get; set; }

    public string DisplayName => Name ?? $"Mod {ModId}";
}

public class NexusModFileInfo
{
    [JsonPropertyName("file_id")]
    public int FileId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("category_name")]
    public string? CategoryName { get; set; }

    [JsonPropertyName("is_primary")]
    public bool? IsPrimary { get; set; }

    [JsonPropertyName("size_kb")]
    public long? SizeKb { get; set; }

    [JsonPropertyName("file_name")]
    public string? FileName { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public class NexusModFilesResponse
{
    [JsonPropertyName("files")]
    public List<NexusModFileInfo> Files { get; set; } = new();
}

public class NexusDownloadLink
{
    [JsonPropertyName("URI")]
    public string Uri { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("short_name")]
    public string? ShortName { get; set; }
}

public class NexusUser
{
    [JsonPropertyName("user_id")]
    public int? UserId { get; set; }

    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("is_premium")]
    public bool? IsPremium { get; set; }

    [JsonPropertyName("is_supporter")]
    public bool? IsSupporter { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }
}
