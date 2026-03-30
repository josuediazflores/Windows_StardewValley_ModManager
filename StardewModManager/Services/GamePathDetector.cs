using System.IO;
using System.Text.RegularExpressions;

namespace StardewModManager.Services;

public static class GamePathDetector
{
    public static string? Detect()
    {
        // Check default Steam path
        var defaultSteamPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Steam", "steamapps", "common", "Stardew Valley"
        );
        if (IsValidGamePath(defaultSteamPath))
            return defaultSteamPath;

        // Parse Steam library folders for alternate install locations
        var steamLibraryPath = FindInSteamLibraries();
        if (steamLibraryPath != null)
            return steamLibraryPath;

        // Check GOG default path
        var gogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "GOG Galaxy", "Games", "Stardew Valley"
        );
        if (IsValidGamePath(gogPath))
            return gogPath;

        // Check Xbox/Microsoft Store common locations
        var xboxPath = FindXboxInstall();
        if (xboxPath != null)
            return xboxPath;

        return null;
    }

    private static string? FindInSteamLibraries()
    {
        var vdfPaths = new[]
        {
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Steam", "steamapps", "libraryfolders.vdf"
            ),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Steam", "steamapps", "libraryfolders.vdf"
            )
        };

        foreach (var vdfPath in vdfPaths)
        {
            if (!File.Exists(vdfPath))
                continue;

            try
            {
                var content = File.ReadAllText(vdfPath);
                var pathMatches = Regex.Matches(content, @"""path""\s+""([^""]+)""");

                foreach (Match match in pathMatches)
                {
                    var libraryPath = match.Groups[1].Value.Replace("\\\\", "\\");
                    var gamePath = Path.Combine(libraryPath, "steamapps", "common", "Stardew Valley");

                    if (IsValidGamePath(gamePath))
                        return gamePath;
                }
            }
            catch
            {
                // Skip unreadable VDF files
            }
        }

        return null;
    }

    private static string? FindXboxInstall()
    {
        // Common Xbox/MS Store installation paths
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        var xboxPaths = new[]
        {
            Path.Combine(programFiles, "ModifiableWindowsApps", "Stardew Valley"),
            Path.Combine(programFiles, "WindowsApps", "ConcernedApe.StardewValleyPC_*"),
        };

        foreach (var xboxPath in xboxPaths)
        {
            if (xboxPath.Contains('*'))
            {
                var dir = Path.GetDirectoryName(xboxPath);
                var pattern = Path.GetFileName(xboxPath);
                if (dir != null && Directory.Exists(dir))
                {
                    try
                    {
                        foreach (var match in Directory.GetDirectories(dir, pattern))
                        {
                            if (IsValidGamePath(match))
                                return match;
                        }
                    }
                    catch
                    {
                        // May not have access to WindowsApps
                    }
                }
            }
            else if (IsValidGamePath(xboxPath))
            {
                return xboxPath;
            }
        }

        // Also check all drives for XboxGames folder
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType != DriveType.Fixed)
                continue;

            var xgPath = Path.Combine(drive.RootDirectory.FullName, "XboxGames", "Stardew Valley", "Content");
            if (IsValidGamePath(xgPath))
                return xgPath;
        }

        return null;
    }

    private static bool IsValidGamePath(string path)
    {
        if (!Directory.Exists(path))
            return false;

        // Check for Stardew Valley executable
        return File.Exists(Path.Combine(path, "Stardew Valley.exe"))
            || File.Exists(Path.Combine(path, "StardewModdingAPI.exe"));
    }
}
