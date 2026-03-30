namespace StardewModManager.Models;

public class ModUpdateInfo
{
    public string ModID { get; set; } = string.Empty;
    public string CurrentVersion { get; set; } = string.Empty;
    public string NewVersion { get; set; } = string.Empty;
    public string? UpdateURL { get; set; }
}
