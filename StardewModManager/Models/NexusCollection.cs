using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public class NexusCollectionInfo
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("slug")]
    public string Slug { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("modCount")]
    public int? ModCount { get; set; }

    [JsonPropertyName("endorsements")]
    public int? Endorsements { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }
}

public class NexusCollectionMod
{
    [JsonPropertyName("modId")]
    public int ModId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("fileId")]
    public int? FileId { get; set; }

    [JsonPropertyName("optional")]
    public bool? Optional { get; set; }
}
