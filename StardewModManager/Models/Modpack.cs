using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public class Modpack
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("entries")]
    public List<ModpackEntry> Entries { get; set; } = new();

    [JsonPropertyName("source")]
    public ModpackSource Source { get; set; } = new() { Type = ModpackSourceType.Manual };

    [JsonPropertyName("includesFiles")]
    public bool IncludesFiles { get; set; }

    [JsonPropertyName("bundleFolderName")]
    public string? BundleFolderName { get; set; }

    [JsonPropertyName("currentProfile")]
    public bool CurrentProfile { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ModpackEntry
{
    [JsonPropertyName("uniqueID")]
    public string UniqueID { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("nexusModID")]
    public int? NexusModID { get; set; }

    [JsonPropertyName("nexusFileID")]
    public int? NexusFileID { get; set; }

    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; } = true;
}

public enum ModpackSourceType
{
    Manual,
    Imported,
    NexusCollection,
    ExternalURL
}

public class ModpackSource
{
    [JsonPropertyName("type")]
    public ModpackSourceType Type { get; set; } = ModpackSourceType.Manual;

    [JsonPropertyName("fileName")]
    public string? FileName { get; set; }

    [JsonPropertyName("collectionId")]
    public int? CollectionId { get; set; }

    [JsonPropertyName("urlString")]
    public string? UrlString { get; set; }
}

public enum ModFilter
{
    All,
    Enabled,
    Disabled,
    CodeMods,
    ContentPacks
}

public static class ModFilterExtensions
{
    public static string ShortLabel(this ModFilter filter) => filter switch
    {
        ModFilter.All => "All",
        ModFilter.Enabled => "Enabled",
        ModFilter.Disabled => "Disabled",
        ModFilter.CodeMods => "Code Mods",
        ModFilter.ContentPacks => "Content Packs",
        _ => "All"
    };
}
