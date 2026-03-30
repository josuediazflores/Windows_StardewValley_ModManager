using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public class ModManifest
{
    [JsonPropertyName("UniqueID")]
    public string UniqueID { get; set; } = string.Empty;

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("Author")]
    public string Author { get; set; } = string.Empty;

    [JsonPropertyName("Version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("Description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("EntryDll")]
    public string? EntryDll { get; set; }

    [JsonPropertyName("ContentPackFor")]
    public ContentPackReference? ContentPackFor { get; set; }

    [JsonPropertyName("Dependencies")]
    public List<ManifestDependency>? Dependencies { get; set; }

    [JsonPropertyName("UpdateKeys")]
    public List<string>? UpdateKeys { get; set; }
}

public class ContentPackReference
{
    [JsonPropertyName("UniqueID")]
    public string UniqueID { get; set; } = string.Empty;
}

public class ManifestDependency
{
    [JsonPropertyName("UniqueID")]
    public string UniqueID { get; set; } = string.Empty;

    [JsonPropertyName("MinimumVersion")]
    public string? MinimumVersion { get; set; }

    [JsonPropertyName("IsRequired")]
    public bool IsRequired { get; set; } = true;
}
