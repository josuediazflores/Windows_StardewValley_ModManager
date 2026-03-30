using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StardewModManager.Models;

public enum AppTheme
{
    Stardew,
    Pink
}

public class AppSettings : INotifyPropertyChanged
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StardewModManager");

    private static readonly string SettingsFilePath = Path.Combine(SettingsDirectory, "settings.json");

    private static readonly string DefaultGamePath = Path.Combine(
        "C:", "Program Files (x86)", "Steam", "steamapps", "common", "Stardew Valley");

    private string _gamePath = DefaultGamePath;
    private AppTheme _theme = AppTheme.Stardew;
    private string? _nexusAPIKey;
    private bool _isAPIKeyValidated;
    private string? _nexusUserName;
    private bool _isNexusPremium;

    [JsonPropertyName("gamePath")]
    public string GamePath
    {
        get => _gamePath;
        set => SetField(ref _gamePath, value);
    }

    [JsonPropertyName("theme")]
    public AppTheme Theme
    {
        get => _theme;
        set => SetField(ref _theme, value);
    }

    [JsonPropertyName("nexusAPIKey")]
    public string? NexusAPIKey
    {
        get => _nexusAPIKey;
        set => SetField(ref _nexusAPIKey, value);
    }

    [JsonPropertyName("isAPIKeyValidated")]
    public bool IsAPIKeyValidated
    {
        get => _isAPIKeyValidated;
        set => SetField(ref _isAPIKeyValidated, value);
    }

    [JsonPropertyName("nexusUserName")]
    public string? NexusUserName
    {
        get => _nexusUserName;
        set => SetField(ref _nexusUserName, value);
    }

    [JsonPropertyName("isNexusPremium")]
    public bool IsNexusPremium
    {
        get => _isNexusPremium;
        set => SetField(ref _isNexusPremium, value);
    }

    [JsonIgnore]
    public string ModsDirectoryPath => Path.Combine(GamePath, "Mods");

    [JsonIgnore]
    public string DisabledModsDirectoryPath => Path.Combine(GamePath, "DisabledMods");

    [JsonIgnore]
    public string ModpacksDirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StardewModManager", "Modpacks");

    [JsonIgnore]
    public string SmapiPath => Path.Combine(GamePath, "StardewModdingAPI.exe");

    [JsonIgnore]
    public bool IsSMAPIInstalled => File.Exists(SmapiPath);

    [JsonIgnore]
    public bool IsGamePathValid =>
        Directory.Exists(GamePath) &&
        File.Exists(Path.Combine(GamePath, "Stardew Valley.exe"));

    public void Save()
    {
        Directory.CreateDirectory(SettingsDirectory);
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(this, options);
        File.WriteAllText(SettingsFilePath, json);
    }

    public static AppSettings Load()
    {
        if (!File.Exists(SettingsFilePath))
            return new AppSettings();

        try
        {
            var json = File.ReadAllText(SettingsFilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
