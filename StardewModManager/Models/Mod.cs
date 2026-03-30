namespace StardewModManager.Models;

public enum ModType
{
    CodeMod,
    ContentPack,
    Unknown
}

public class Mod
{
    public string Id => Manifest.UniqueID;

    public ModManifest Manifest { get; set; } = new();

    public string FolderPath { get; set; } = string.Empty;

    public string FolderName { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public bool IsBuiltIn { get; set; }

    public ModType ModType { get; set; } = ModType.Unknown;

    public int? NexusModID { get; set; }

    public List<Mod> ResolvedDependencies { get; set; } = new();
}
