using System.IO;
using System.IO.Compression;
using System.Text.Json;
using StardewModManager.Models;

namespace StardewModManager.Services;

public static class ModManagementService
{
    public static async Task<List<Mod>> ImportMod(string path, AppSettings settings)
    {
        var importedMods = new List<Mod>();
        var modsDir = settings.ModsDirectoryPath;

        if (string.IsNullOrEmpty(modsDir))
            throw new InvalidOperationException("Mods directory path is not configured.");

        Directory.CreateDirectory(modsDir);

        if (File.Exists(path) && Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            importedMods = await ImportFromZip(path, modsDir);
        }
        else if (Directory.Exists(path))
        {
            importedMods = await ImportFromFolder(path, modsDir);
        }
        else
        {
            throw new FileNotFoundException($"The path does not exist: {path}");
        }

        return importedMods;
    }

    private static async Task<List<Mod>> ImportFromZip(string zipPath, string modsDir)
    {
        var importedMods = new List<Mod>();
        var tempDir = Path.Combine(Path.GetTempPath(), "StardewModManager_Import_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);
            ZipFile.ExtractToDirectory(zipPath, tempDir);

            var manifestFiles = Directory.GetFiles(tempDir, "manifest.json", SearchOption.AllDirectories);

            if (manifestFiles.Length == 0)
                throw new InvalidOperationException("No manifest.json found in the ZIP file.");

            foreach (var manifestFile in manifestFiles)
            {
                var modFolder = Path.GetDirectoryName(manifestFile)!;
                var manifest = ManifestParser.Parse(manifestFile);

                if (manifest == null)
                    continue;

                var destFolderName = Path.GetFileName(modFolder);
                var destPath = Path.Combine(modsDir, destFolderName);

                if (Directory.Exists(destPath))
                {
                    Directory.Delete(destPath, true);
                }

                CopyDirectory(modFolder, destPath);

                var mod = new Mod
                {
                    Manifest = manifest,
                    FolderPath = destPath,
                    FolderName = destFolderName,
                    IsEnabled = true,
                    ModType = DetermineModType(manifest)
                };

                importedMods.Add(mod);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        return importedMods;
    }

    private static async Task<List<Mod>> ImportFromFolder(string folderPath, string modsDir)
    {
        var importedMods = new List<Mod>();

        var manifestPath = Path.Combine(folderPath, "manifest.json");
        if (File.Exists(manifestPath))
        {
            var manifest = ManifestParser.Parse(manifestPath);
            if (manifest != null)
            {
                var destFolderName = Path.GetFileName(folderPath);
                var destPath = Path.Combine(modsDir, destFolderName);

                if (Directory.Exists(destPath))
                {
                    Directory.Delete(destPath, true);
                }

                CopyDirectory(folderPath, destPath);

                importedMods.Add(new Mod
                {
                    Manifest = manifest,
                    FolderPath = destPath,
                    FolderName = destFolderName,
                    IsEnabled = true,
                    ModType = DetermineModType(manifest)
                });
            }
        }
        else
        {
            // Check subdirectories for manifest.json
            foreach (var subDir in Directory.GetDirectories(folderPath))
            {
                var subManifest = Path.Combine(subDir, "manifest.json");
                if (!File.Exists(subManifest))
                    continue;

                var manifest = ManifestParser.Parse(subManifest);
                if (manifest == null)
                    continue;

                var destFolderName = Path.GetFileName(subDir);
                var destPath = Path.Combine(modsDir, destFolderName);

                if (Directory.Exists(destPath))
                {
                    Directory.Delete(destPath, true);
                }

                CopyDirectory(subDir, destPath);

                importedMods.Add(new Mod
                {
                    Manifest = manifest,
                    FolderPath = destPath,
                    FolderName = destFolderName,
                    IsEnabled = true,
                    ModType = DetermineModType(manifest)
                });
            }
        }

        return importedMods;
    }

    public static void EnableMod(Mod mod, AppSettings settings)
    {
        var modsDir = settings.ModsDirectoryPath;
        var disabledDir = settings.DisabledModsDirectoryPath;

        if (string.IsNullOrEmpty(modsDir) || string.IsNullOrEmpty(disabledDir))
            throw new InvalidOperationException("Mods or disabled mods directory path is not configured.");

        var sourcePath = Path.Combine(disabledDir, mod.FolderName);
        var destPath = Path.Combine(modsDir, mod.FolderName);

        if (!Directory.Exists(sourcePath))
            throw new DirectoryNotFoundException($"Disabled mod folder not found: {sourcePath}");

        if (Directory.Exists(destPath))
        {
            Directory.Delete(destPath, true);
        }

        Directory.Move(sourcePath, destPath);
        mod.FolderPath = destPath;
        mod.IsEnabled = true;
    }

    public static void DisableMod(Mod mod, AppSettings settings)
    {
        var modsDir = settings.ModsDirectoryPath;
        var disabledDir = settings.DisabledModsDirectoryPath;

        if (string.IsNullOrEmpty(modsDir) || string.IsNullOrEmpty(disabledDir))
            throw new InvalidOperationException("Mods or disabled mods directory path is not configured.");

        Directory.CreateDirectory(disabledDir);

        var sourcePath = Path.Combine(modsDir, mod.FolderName);
        var destPath = Path.Combine(disabledDir, mod.FolderName);

        if (!Directory.Exists(sourcePath))
            throw new DirectoryNotFoundException($"Mod folder not found: {sourcePath}");

        if (Directory.Exists(destPath))
        {
            Directory.Delete(destPath, true);
        }

        Directory.Move(sourcePath, destPath);
        mod.FolderPath = destPath;
        mod.IsEnabled = false;
    }

    public static void DeleteMod(Mod mod)
    {
        if (Directory.Exists(mod.FolderPath))
        {
            Directory.Delete(mod.FolderPath, true);
        }
    }

    public static List<string> PeekModNames(string zipPath)
    {
        var names = new List<string>();
        var tempDir = Path.Combine(Path.GetTempPath(), "StardewModManager_Peek_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);
            ZipFile.ExtractToDirectory(zipPath, tempDir);

            var manifestFiles = Directory.GetFiles(tempDir, "manifest.json", SearchOption.AllDirectories);

            foreach (var manifestFile in manifestFiles)
            {
                var manifest = ManifestParser.Parse(manifestFile);
                if (manifest != null && !string.IsNullOrEmpty(manifest.Name))
                {
                    names.Add(manifest.Name);
                }
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        return names;
    }

    private static ModType DetermineModType(ModManifest manifest)
    {
        if (manifest.ContentPackFor != null)
            return ModType.ContentPack;
        if (!string.IsNullOrEmpty(manifest.EntryDll))
            return ModType.CodeMod;
        return ModType.Unknown;
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);

        foreach (var file in Directory.GetFiles(source))
        {
            var destFile = Path.Combine(destination, Path.GetFileName(file));
            File.Copy(file, destFile, true);
        }

        foreach (var dir in Directory.GetDirectories(source))
        {
            var destDir = Path.Combine(destination, Path.GetFileName(dir));
            CopyDirectory(dir, destDir);
        }
    }
}
