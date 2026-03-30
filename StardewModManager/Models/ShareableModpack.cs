using System.Text.Json;
using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public class ShareableModpack
{
    [JsonPropertyName("formatVersion")]
    public int FormatVersion { get; set; } = 1;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("modCount")]
    public int ModCount { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("mods")]
    public List<ShareableModpackMod> Mods { get; set; } = new();

    public static ShareableModpack From(Modpack modpack)
    {
        var enabledEntries = modpack.Entries.Where(e => e.IsEnabled).ToList();

        return new ShareableModpack
        {
            FormatVersion = 1,
            Name = modpack.Name,
            Description = modpack.Description,
            ModCount = enabledEntries.Count,
            CreatedAt = modpack.CreatedAt,
            Mods = enabledEntries.Select(e => new ShareableModpackMod
            {
                UniqueID = e.UniqueID,
                Name = e.Name,
                Version = e.Version,
                NexusModID = e.NexusModID
            }).ToList()
        };
    }

    public Modpack ToModpack()
    {
        return new Modpack
        {
            Name = Name,
            Description = Description,
            Source = new ModpackSource { Type = ModpackSourceType.Imported },
            CreatedAt = CreatedAt,
            UpdatedAt = DateTime.UtcNow,
            Entries = Mods.Select(m => new ModpackEntry
            {
                UniqueID = m.UniqueID,
                Name = m.Name,
                Version = m.Version,
                NexusModID = m.NexusModID,
                IsEnabled = true
            }).ToList()
        };
    }

    public string ToJson()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        return JsonSerializer.Serialize(this, options);
    }

    public static ShareableModpack? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ShareableModpack>(json);
        }
        catch
        {
            return null;
        }
    }
}

public class ShareableModpackMod
{
    [JsonPropertyName("uniqueID")]
    public string UniqueID { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("nexusModID")]
    public int? NexusModID { get; set; }
}
