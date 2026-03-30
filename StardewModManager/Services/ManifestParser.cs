using System.IO;
using System.Text.Json;
using StardewModManager.Models;

namespace StardewModManager.Services;

public static class ManifestParser
{
    private static readonly JsonSerializerOptions LenientOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true
    };

    public static ModManifest? Parse(string manifestPath)
    {
        try
        {
            var json = File.ReadAllText(manifestPath);
            var manifest = JsonSerializer.Deserialize<ModManifest>(json, LenientOptions);
            return manifest;
        }
        catch
        {
            return null;
        }
    }
}
