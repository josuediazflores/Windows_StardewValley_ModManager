using StardewModManager.Models;

namespace StardewModManager.Services;

public static class DependencyResolver
{
    public static Dictionary<string, List<DependencyIssue>> ResolveAll(List<Mod> mods)
    {
        var issues = new Dictionary<string, List<DependencyIssue>>();
        var modLookup = mods.ToDictionary(m => m.Manifest.UniqueID, StringComparer.OrdinalIgnoreCase);

        foreach (var mod in mods)
        {
            var modIssues = new List<DependencyIssue>();

            if (mod.Manifest.Dependencies == null)
                continue;

            foreach (var dep in mod.Manifest.Dependencies)
            {
                if (string.IsNullOrEmpty(dep.UniqueID))
                    continue;

                if (!modLookup.TryGetValue(dep.UniqueID, out var depMod))
                {
                    if (dep.IsRequired)
                    {
                        modIssues.Add(new DependencyIssue
                        {
                            ModId = mod.Manifest.UniqueID,
                            ModName = mod.Manifest.Name,
                            DependencyId = dep.UniqueID,
                            IssueType = DependencyIssueType.Missing,
                            Message = $"Required dependency '{dep.UniqueID}' is not installed."
                        });
                    }
                }
                else if (!depMod.IsEnabled && mod.IsEnabled)
                {
                    if (dep.IsRequired)
                    {
                        modIssues.Add(new DependencyIssue
                        {
                            ModId = mod.Manifest.UniqueID,
                            ModName = mod.Manifest.Name,
                            DependencyId = dep.UniqueID,
                            DependencyName = depMod.Manifest.Name,
                            IssueType = DependencyIssueType.Disabled,
                            Message = $"Required dependency '{depMod.Manifest.Name}' is disabled."
                        });
                    }
                }
                else if (depMod != null && dep.MinimumVersion != null)
                {
                    if (IsVersionLower(depMod.Manifest.Version, dep.MinimumVersion))
                    {
                        modIssues.Add(new DependencyIssue
                        {
                            ModId = mod.Manifest.UniqueID,
                            ModName = mod.Manifest.Name,
                            DependencyId = dep.UniqueID,
                            DependencyName = depMod.Manifest.Name,
                            IssueType = DependencyIssueType.VersionTooLow,
                            Message = $"'{depMod.Manifest.Name}' version {depMod.Manifest.Version} is below required minimum {dep.MinimumVersion}."
                        });
                    }
                }
            }

            // Check ContentPackFor dependency
            if (mod.Manifest.ContentPackFor != null && !string.IsNullOrEmpty(mod.Manifest.ContentPackFor.UniqueID))
            {
                var frameworkId = mod.Manifest.ContentPackFor.UniqueID;

                if (!modLookup.TryGetValue(frameworkId, out var frameworkMod))
                {
                    modIssues.Add(new DependencyIssue
                    {
                        ModId = mod.Manifest.UniqueID,
                        ModName = mod.Manifest.Name,
                        DependencyId = frameworkId,
                        IssueType = DependencyIssueType.Missing,
                        Message = $"Content pack framework '{frameworkId}' is not installed."
                    });
                }
                else if (!frameworkMod.IsEnabled && mod.IsEnabled)
                {
                    modIssues.Add(new DependencyIssue
                    {
                        ModId = mod.Manifest.UniqueID,
                        ModName = mod.Manifest.Name,
                        DependencyId = frameworkId,
                        DependencyName = frameworkMod.Manifest.Name,
                        IssueType = DependencyIssueType.Disabled,
                        Message = $"Content pack framework '{frameworkMod.Manifest.Name}' is disabled."
                    });
                }
            }

            if (modIssues.Count > 0)
            {
                issues[mod.Manifest.UniqueID] = modIssues;
            }
        }

        return issues;
    }

    public static List<DependencyIssue> CheckDisableImpact(Mod mod, List<Mod> allMods)
    {
        var issues = new List<DependencyIssue>();

        foreach (var otherMod in allMods)
        {
            if (!otherMod.IsEnabled)
                continue;

            if (otherMod.Manifest.UniqueID.Equals(mod.Manifest.UniqueID, StringComparison.OrdinalIgnoreCase))
                continue;

            // Check direct dependencies
            if (otherMod.Manifest.Dependencies != null)
            {
                foreach (var dep in otherMod.Manifest.Dependencies)
                {
                    if (dep.IsRequired &&
                        dep.UniqueID.Equals(mod.Manifest.UniqueID, StringComparison.OrdinalIgnoreCase))
                    {
                        issues.Add(new DependencyIssue
                        {
                            ModId = otherMod.Manifest.UniqueID,
                            ModName = otherMod.Manifest.Name,
                            DependencyId = mod.Manifest.UniqueID,
                            DependencyName = mod.Manifest.Name,
                            IssueType = DependencyIssueType.WouldBreak,
                            Message = $"'{otherMod.Manifest.Name}' requires '{mod.Manifest.Name}'."
                        });
                    }
                }
            }

            // Check ContentPackFor
            if (otherMod.Manifest.ContentPackFor != null &&
                otherMod.Manifest.ContentPackFor.UniqueID.Equals(mod.Manifest.UniqueID, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new DependencyIssue
                {
                    ModId = otherMod.Manifest.UniqueID,
                    ModName = otherMod.Manifest.Name,
                    DependencyId = mod.Manifest.UniqueID,
                    DependencyName = mod.Manifest.Name,
                    IssueType = DependencyIssueType.WouldBreak,
                    Message = $"'{otherMod.Manifest.Name}' is a content pack for '{mod.Manifest.Name}'."
                });
            }
        }

        return issues;
    }

    public static List<DependencyIssue> CheckEnableRequirements(Mod mod, List<Mod> allMods)
    {
        var issues = new List<DependencyIssue>();
        var modLookup = allMods.ToDictionary(m => m.Manifest.UniqueID, StringComparer.OrdinalIgnoreCase);

        if (mod.Manifest.Dependencies != null)
        {
            foreach (var dep in mod.Manifest.Dependencies)
            {
                if (!dep.IsRequired || string.IsNullOrEmpty(dep.UniqueID))
                    continue;

                if (!modLookup.TryGetValue(dep.UniqueID, out var depMod))
                {
                    issues.Add(new DependencyIssue
                    {
                        ModId = mod.Manifest.UniqueID,
                        ModName = mod.Manifest.Name,
                        DependencyId = dep.UniqueID,
                        IssueType = DependencyIssueType.Missing,
                        Message = $"Required dependency '{dep.UniqueID}' is not installed."
                    });
                }
                else if (!depMod.IsEnabled)
                {
                    issues.Add(new DependencyIssue
                    {
                        ModId = mod.Manifest.UniqueID,
                        ModName = mod.Manifest.Name,
                        DependencyId = dep.UniqueID,
                        DependencyName = depMod.Manifest.Name,
                        IssueType = DependencyIssueType.Disabled,
                        Message = $"Required dependency '{depMod.Manifest.Name}' is disabled."
                    });
                }
            }
        }

        if (mod.Manifest.ContentPackFor != null && !string.IsNullOrEmpty(mod.Manifest.ContentPackFor.UniqueID))
        {
            var frameworkId = mod.Manifest.ContentPackFor.UniqueID;

            if (!modLookup.TryGetValue(frameworkId, out var frameworkMod))
            {
                issues.Add(new DependencyIssue
                {
                    ModId = mod.Manifest.UniqueID,
                    ModName = mod.Manifest.Name,
                    DependencyId = frameworkId,
                    IssueType = DependencyIssueType.Missing,
                    Message = $"Content pack framework '{frameworkId}' is not installed."
                });
            }
            else if (!frameworkMod.IsEnabled)
            {
                issues.Add(new DependencyIssue
                {
                    ModId = mod.Manifest.UniqueID,
                    ModName = mod.Manifest.Name,
                    DependencyId = frameworkId,
                    DependencyName = frameworkMod.Manifest.Name,
                    IssueType = DependencyIssueType.Disabled,
                    Message = $"Content pack framework '{frameworkMod.Manifest.Name}' is disabled."
                });
            }
        }

        return issues;
    }

    private static bool IsVersionLower(string currentVersion, string minimumVersion)
    {
        var current = ParseVersion(currentVersion);
        var minimum = ParseVersion(minimumVersion);

        for (int i = 0; i < Math.Max(current.Length, minimum.Length); i++)
        {
            var c = i < current.Length ? current[i] : 0;
            var m = i < minimum.Length ? minimum[i] : 0;

            if (c < m) return true;
            if (c > m) return false;
        }

        return false;
    }

    private static int[] ParseVersion(string version)
    {
        if (string.IsNullOrEmpty(version))
            return new[] { 0 };

        return version
            .Split('.', '-')
            .Select(part => int.TryParse(part, out var num) ? num : 0)
            .ToArray();
    }
}

public enum DependencyIssueType
{
    Missing,
    Disabled,
    VersionTooLow,
    WouldBreak
}

public class DependencyIssue
{
    public string ModId { get; set; } = string.Empty;
    public string ModName { get; set; } = string.Empty;
    public string DependencyId { get; set; } = string.Empty;
    public string? DependencyName { get; set; }
    public DependencyIssueType IssueType { get; set; }
    public string Message { get; set; } = string.Empty;
}
