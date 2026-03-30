using System.IO;
using StardewModManager.Models;

namespace StardewModManager.Services;

public static class ModDiscoveryService
{
    private static readonly HashSet<string> BuiltInModIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "SMAPI.ConsoleCommands",
        "SMAPI.SaveBackup",
        "SMAPI.ErrorHandler"
    };

    public static List<Mod> DiscoverMods(AppSettings settings)
    {
        var mods = new List<Mod>();

        // Scan enabled mods directory
        if (!string.IsNullOrEmpty(settings.ModsDirectoryPath) && Directory.Exists(settings.ModsDirectoryPath))
        {
            var enabledMods = ScanDirectory(settings.ModsDirectoryPath, isEnabled: true);
            mods.AddRange(enabledMods);
        }

        // Scan disabled mods directory
        if (!string.IsNullOrEmpty(settings.DisabledModsDirectoryPath) && Directory.Exists(settings.DisabledModsDirectoryPath))
        {
            var disabledMods = ScanDirectory(settings.DisabledModsDirectoryPath, isEnabled: false);
            mods.AddRange(disabledMods);
        }

        return mods;
    }

    private static List<Mod> ScanDirectory(string directoryPath, bool isEnabled)
    {
        var mods = new List<Mod>();

        foreach (var subDir in Directory.GetDirectories(directoryPath))
        {
            var manifestPath = Path.Combine(subDir, "manifest.json");
            if (!File.Exists(manifestPath))
                continue;

            var manifest = ManifestParser.Parse(manifestPath);
            if (manifest == null)
                continue;

            var folderName = Path.GetFileName(subDir);

            var mod = new Mod
            {
                Manifest = manifest,
                FolderPath = subDir,
                FolderName = folderName,
                IsEnabled = isEnabled,
                IsBuiltIn = BuiltInModIds.Contains(manifest.UniqueID),
                ModType = DetermineModType(manifest),
                NexusModID = ExtractNexusModId(manifest)
            };

            mods.Add(mod);
        }

        return mods;
    }

    private static ModType DetermineModType(ModManifest manifest)
    {
        if (manifest.ContentPackFor != null)
            return ModType.ContentPack;
        if (!string.IsNullOrEmpty(manifest.EntryDll))
            return ModType.CodeMod;
        return ModType.Unknown;
    }

    private static int? ExtractNexusModId(ModManifest manifest)
    {
        if (manifest.UpdateKeys == null)
            return null;

        foreach (var key in manifest.UpdateKeys)
        {
            if (key.StartsWith("Nexus:", StringComparison.OrdinalIgnoreCase))
            {
                var idStr = key.Substring("Nexus:".Length).Trim();
                if (int.TryParse(idStr, out var id))
                    return id;
            }
        }

        return null;
    }
}
