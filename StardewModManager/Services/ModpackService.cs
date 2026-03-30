using System.IO;
using System.IO.Compression;
using System.Text.Json;
using StardewModManager.Models;

namespace StardewModManager.Services;

public static class ModpackService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static string GetModpacksFilePath(AppSettings settings)
    {
        Directory.CreateDirectory(settings.ModpacksDirectoryPath);
        return Path.Combine(settings.ModpacksDirectoryPath, "modpacks.json");
    }

    public static List<Modpack> LoadModpacks(AppSettings settings)
    {
        var filePath = GetModpacksFilePath(settings);
        if (!File.Exists(filePath))
            return new List<Modpack>();

        try
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<List<Modpack>>(json, JsonOptions) ?? new();
        }
        catch
        {
            return new List<Modpack>();
        }
    }

    public static void SaveModpacks(List<Modpack> modpacks, AppSettings settings)
    {
        var filePath = GetModpacksFilePath(settings);
        var json = JsonSerializer.Serialize(modpacks, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public static Modpack CreateModpack(string name, string description, List<Mod> mods)
    {
        var modpack = new Modpack
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Entries = mods.Select(m => new ModpackEntry
            {
                UniqueID = m.Manifest.UniqueID,
                Name = m.Manifest.Name,
                Version = m.Manifest.Version,
                NexusModID = m.NexusModID,
                IsEnabled = m.IsEnabled
            }).ToList()
        };

        return modpack;
    }

    public static void ApplyModpack(Modpack modpack, List<Mod> mods, AppSettings settings)
    {
        var modpackModIds = modpack.Entries
            .Where(e => e.IsEnabled)
            .Select(e => e.UniqueID)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var mod in mods)
        {
            if (mod.IsBuiltIn)
                continue;

            var shouldBeEnabled = modpackModIds.Contains(mod.Manifest.UniqueID);

            if (shouldBeEnabled && !mod.IsEnabled)
            {
                ModManagementService.EnableMod(mod, settings);
            }
            else if (!shouldBeEnabled && mod.IsEnabled)
            {
                ModManagementService.DisableMod(mod, settings);
            }
        }
    }

    public static void DeleteModpack(Modpack modpack, AppSettings settings)
    {
        var modpacks = LoadModpacks(settings);
        modpacks.RemoveAll(m => m.Id == modpack.Id);
        SaveModpacks(modpacks, settings);
    }

    public static void ExportAsJSON(Modpack modpack, string filePath)
    {
        var shareable = ShareableModpack.From(modpack);
        var json = shareable.ToJson();
        File.WriteAllText(filePath, json);
    }

    public static void ExportAsZIP(Modpack modpack, string zipPath)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "StardewModManager_Export_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);
            var jsonPath = Path.Combine(tempDir, $"{modpack.Name}.json");
            ExportAsJSON(modpack, jsonPath);

            if (File.Exists(zipPath))
                File.Delete(zipPath);

            ZipFile.CreateFromDirectory(tempDir, zipPath);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }

    public static Modpack? ImportFromJSON(string filePath)
    {
        try
        {
            var json = File.ReadAllText(filePath);
            var shareable = ShareableModpack.FromJson(json);
            return shareable?.ToModpack();
        }
        catch
        {
            return null;
        }
    }

    public static Modpack? ImportFromZIP(string zipPath)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "StardewModManager_ImportPack_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);
            ZipFile.ExtractToDirectory(zipPath, tempDir);

            var jsonFiles = Directory.GetFiles(tempDir, "*.json", SearchOption.AllDirectories);
            foreach (var jsonFile in jsonFiles)
            {
                var modpack = ImportFromJSON(jsonFile);
                if (modpack != null && !string.IsNullOrEmpty(modpack.Name))
                    return modpack;
            }

            return null;
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
