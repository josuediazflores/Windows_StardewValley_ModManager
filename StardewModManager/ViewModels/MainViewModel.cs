using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using StardewModManager.Models;
using StardewModManager.Services;

namespace StardewModManager.ViewModels;

public enum SidebarItem
{
    Modpacks,
    InstalledMods,
    BrowseNexus
}

public enum NexusBrowseTab
{
    Trending,
    Latest,
    Search
}

public class MainViewModel : ViewModelBase
{
    // ── Core state ──────────────────────────────────────────────────

    private AppSettings _settings = new();
    public AppSettings Settings
    {
        get => _settings;
        set => SetProperty(ref _settings, value);
    }

    private ObservableCollection<Mod> _mods = new();
    public ObservableCollection<Mod> Mods
    {
        get => _mods;
        set => SetProperty(ref _mods, value);
    }

    private ObservableCollection<Modpack> _modpacks = new();
    public ObservableCollection<Modpack> Modpacks
    {
        get => _modpacks;
        set => SetProperty(ref _modpacks, value);
    }

    private SidebarItem _sidebarSelection = SidebarItem.Modpacks;
    public SidebarItem SidebarSelection
    {
        get => _sidebarSelection;
        set
        {
            if (SetProperty(ref _sidebarSelection, value))
            {
                OnPropertyChanged(nameof(IsModpacksSelected));
                OnPropertyChanged(nameof(IsModsSelected));
                OnPropertyChanged(nameof(IsNexusSelected));
            }
        }
    }

    public bool IsModpacksSelected => SidebarSelection == SidebarItem.Modpacks;
    public bool IsModsSelected => SidebarSelection == SidebarItem.InstalledMods;
    public bool IsNexusSelected => SidebarSelection == SidebarItem.BrowseNexus;

    private string? _selectedModID;
    public string? SelectedModID
    {
        get => _selectedModID;
        set
        {
            if (SetProperty(ref _selectedModID, value))
                OnPropertyChanged(nameof(SelectedMod));
        }
    }

    public Mod? SelectedMod => SelectedModID != null
        ? Mods.FirstOrDefault(m => m.Id == SelectedModID)
        : null;

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(FilteredMods));
                OnPropertyChanged(nameof(FilteredModpacks));
            }
        }
    }

    private ModFilter _filterMode = ModFilter.All;
    public ModFilter FilterMode
    {
        get => _filterMode;
        set
        {
            if (SetProperty(ref _filterMode, value))
            {
                OnPropertyChanged(nameof(FilteredMods));
                OnPropertyChanged(nameof(FilteredModpacks));
            }
        }
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    private AppUpdate? _availableUpdate;
    public AppUpdate? AvailableUpdate
    {
        get => _availableUpdate;
        set
        {
            if (SetProperty(ref _availableUpdate, value))
                OnPropertyChanged(nameof(HasAvailableUpdate));
        }
    }

    public bool HasAvailableUpdate => AvailableUpdate != null;

    // ── Modpack state ───────────────────────────────────────────────

    private Guid? _expandedModpackID;
    public Guid? ExpandedModpackID
    {
        get => _expandedModpackID;
        set
        {
            if (SetProperty(ref _expandedModpackID, value))
            {
                OnPropertyChanged(nameof(HasExpandedModpack));
                SearchText = string.Empty;
                FilterMode = ModFilter.All;
            }
        }
    }

    public bool HasExpandedModpack => ExpandedModpackID != null;

    private Guid? _activeModpackID;
    public Guid? ActiveModpackID
    {
        get => _activeModpackID;
        set => SetProperty(ref _activeModpackID, value);
    }

    private bool _isModpackLoading;
    public bool IsModpackLoading
    {
        get => _isModpackLoading;
        set => SetProperty(ref _isModpackLoading, value);
    }

    private string? _modpackError;
    public string? ModpackError
    {
        get => _modpackError;
        set => SetProperty(ref _modpackError, value);
    }

    // ── Nexus state ─────────────────────────────────────────────────

    private ObservableCollection<NexusModInfo> _trendingMods = new();
    public ObservableCollection<NexusModInfo> TrendingMods
    {
        get => _trendingMods;
        set => SetProperty(ref _trendingMods, value);
    }

    private ObservableCollection<NexusModInfo> _latestMods = new();
    public ObservableCollection<NexusModInfo> LatestMods
    {
        get => _latestMods;
        set => SetProperty(ref _latestMods, value);
    }

    private ObservableCollection<NexusModInfo> _searchResults = new();
    public ObservableCollection<NexusModInfo> SearchResults
    {
        get => _searchResults;
        set => SetProperty(ref _searchResults, value);
    }

    private string _nexusSearchText = string.Empty;
    public string NexusSearchText
    {
        get => _nexusSearchText;
        set => SetProperty(ref _nexusSearchText, value);
    }

    private bool _isNexusLoading;
    public bool IsNexusLoading
    {
        get => _isNexusLoading;
        set => SetProperty(ref _isNexusLoading, value);
    }

    private string? _nexusError;
    public string? NexusError
    {
        get => _nexusError;
        set
        {
            if (SetProperty(ref _nexusError, value))
                OnPropertyChanged(nameof(HasNexusError));
        }
    }

    public bool HasNexusError => !string.IsNullOrEmpty(NexusError);

    private bool _nexusHasMore = true;
    public bool NexusHasMore
    {
        get => _nexusHasMore;
        set => SetProperty(ref _nexusHasMore, value);
    }

    private bool _isNexusLoadingMore;
    public bool IsNexusLoadingMore
    {
        get => _isNexusLoadingMore;
        set => SetProperty(ref _isNexusLoadingMore, value);
    }

    private NexusBrowseTab _selectedNexusTab = NexusBrowseTab.Trending;
    public NexusBrowseTab SelectedNexusTab
    {
        get => _selectedNexusTab;
        set => SetProperty(ref _selectedNexusTab, value);
    }

    // ── Computed properties ─────────────────────────────────────────

    public int UserModCount => Mods.Count(m => !m.IsBuiltIn);
    public int EnabledCount => Mods.Count(m => m.IsEnabled);
    public int DisabledCount => Mods.Count(m => !m.IsEnabled);

    public IEnumerable<Mod> FilteredMods
    {
        get
        {
            var result = Mods.AsEnumerable();

            if (!string.IsNullOrEmpty(SearchText))
            {
                var query = SearchText.ToLowerInvariant();
                result = result.Where(m =>
                    m.Manifest.Name.ToLowerInvariant().Contains(query) ||
                    m.Manifest.Author.ToLowerInvariant().Contains(query) ||
                    (m.Manifest.Description?.ToLowerInvariant().Contains(query) ?? false));
            }

            result = FilterMode switch
            {
                ModFilter.Enabled => result.Where(m => m.IsEnabled),
                ModFilter.Disabled => result.Where(m => !m.IsEnabled),
                ModFilter.CodeMods => result.Where(m => m.ModType == ModType.CodeMod),
                ModFilter.ContentPacks => result.Where(m => m.ModType == ModType.ContentPack),
                _ => result
            };

            return result;
        }
    }

    public IEnumerable<Modpack> FilteredModpacks
    {
        get
        {
            var result = Modpacks.AsEnumerable();
            if (!string.IsNullOrEmpty(SearchText) && ExpandedModpackID == null)
            {
                var query = SearchText.ToLowerInvariant();
                result = result.Where(mp =>
                    mp.Name.ToLowerInvariant().Contains(query) ||
                    mp.Description.ToLowerInvariant().Contains(query));
            }
            return result;
        }
    }

    public IEnumerable<ModpackEntry> FilteredEntriesForModpack(Modpack modpack)
    {
        var existingIDs = new HashSet<string>(modpack.Entries.Select(e => e.UniqueID));
        var result = new List<ModpackEntry>(modpack.Entries);

        foreach (var mod in Mods)
        {
            if (!existingIDs.Contains(mod.Id))
            {
                result.Add(new ModpackEntry
                {
                    UniqueID = mod.Id,
                    Name = mod.Manifest.Name,
                    Version = mod.Manifest.Version,
                    NexusModID = mod.NexusModID,
                    IsEnabled = false
                });
            }
        }

        if (!string.IsNullOrEmpty(SearchText))
        {
            var query = SearchText.ToLowerInvariant();
            result = result.Where(e => e.Name.ToLowerInvariant().Contains(query)).ToList();
        }

        var codeModIDs = new HashSet<string>(Mods.Where(m => m.ModType == ModType.CodeMod).Select(m => m.Id));
        var cpIDs = new HashSet<string>(Mods.Where(m => m.ModType == ModType.ContentPack).Select(m => m.Id));

        IEnumerable<ModpackEntry> filtered = FilterMode switch
        {
            ModFilter.Enabled => result.Where(e => e.IsEnabled),
            ModFilter.Disabled => result.Where(e => !e.IsEnabled),
            ModFilter.CodeMods => result.Where(e => codeModIDs.Contains(e.UniqueID)),
            ModFilter.ContentPacks => result.Where(e => cpIDs.Contains(e.UniqueID)),
            _ => result
        };

        return filtered;
    }

    // ── Commands ────────────────────────────────────────────────────

    public ICommand LoadModsCommand { get; }
    public ICommand LaunchGameCommand { get; }
    public ICommand ImportModsCommand { get; }
    public ICommand CheckForUpdatesCommand { get; }
    public ICommand SelectSidebarCommand { get; }
    public ICommand ToggleModCommand { get; }
    public ICommand DeleteModCommand { get; }
    public ICommand CreateModpackCommand { get; }
    public ICommand ApplyModpackCommand { get; }
    public ICommand DeleteModpackCommand { get; }
    public ICommand ToggleModpackEntryCommand { get; }
    public ICommand ToggleExpandModpackCommand { get; }
    public ICommand ApplyVanillaCommand { get; }
    public ICommand SearchNexusCommand { get; }
    public ICommand LoadTrendingCommand { get; }
    public ICommand LoadLatestCommand { get; }
    public ICommand RefreshNexusCommand { get; }
    public ICommand LoadMoreNexusCommand { get; }
    public ICommand OpenNexusModPageCommand { get; }
    public ICommand ValidateAPIKeyCommand { get; }
    public ICommand DisconnectNexusCommand { get; }
    public ICommand CheckForAppUpdateCommand { get; }
    public ICommand ClearErrorCommand { get; }
    public ICommand ImportModpackFromFileCommand { get; }
    public ICommand ImportModpackFromClipboardCommand { get; }
    public ICommand ExportModpackCommand { get; }
    public ICommand ShareModpackAsSMMCommand { get; }
    public ICommand CopyModpackToClipboardCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand BrowseGamePathCommand { get; }
    public ICommand AutoDetectGamePathCommand { get; }
    public ICommand ImportFromNexusURLCommand { get; }

    // ── Constructor ─────────────────────────────────────────────────

    public MainViewModel()
    {
        LoadModsCommand = new RelayCommand(LoadMods);
        LaunchGameCommand = new RelayCommand(LaunchGame, () => Settings.IsSMAPIInstalled);
        ImportModsCommand = new RelayCommand<string[]>(ImportMods);
        CheckForUpdatesCommand = new AsyncRelayCommand(CheckForUpdates);
        SelectSidebarCommand = new RelayCommand<SidebarItem>(item => SidebarSelection = item);
        ToggleModCommand = new RelayCommand<Mod>(ToggleMod);
        DeleteModCommand = new RelayCommand<Mod>(DeleteMod);
        CreateModpackCommand = new RelayCommand<string>(name => CreateModpack(name, string.Empty));
        ApplyModpackCommand = new RelayCommand<Modpack>(ApplyModpack);
        DeleteModpackCommand = new RelayCommand<Modpack>(DeleteModpack);
        ToggleModpackEntryCommand = new RelayCommand<(Guid, string)>(t => ToggleModpackEntry(t.Item1, t.Item2));
        ToggleExpandModpackCommand = new RelayCommand<Guid?>(ToggleExpandModpack);
        ApplyVanillaCommand = new RelayCommand(ApplyVanilla);
        SearchNexusCommand = new AsyncRelayCommand(async () => await SearchNexusMods(NexusSearchText));
        LoadTrendingCommand = new AsyncRelayCommand(LoadTrendingMods);
        LoadLatestCommand = new AsyncRelayCommand(LoadLatestMods);
        RefreshNexusCommand = new AsyncRelayCommand(RefreshCurrentNexusTab);
        LoadMoreNexusCommand = new AsyncRelayCommand(async () => await LoadMoreMods(SelectedNexusTab));
        OpenNexusModPageCommand = new RelayCommand<int>(OpenNexusModPage);
        ValidateAPIKeyCommand = new AsyncRelayCommand<string>(ValidateAPIKey);
        DisconnectNexusCommand = new RelayCommand(DisconnectNexus);
        CheckForAppUpdateCommand = new AsyncRelayCommand(CheckForAppUpdate);
        ClearErrorCommand = new RelayCommand(() => ErrorMessage = null);
        ImportModpackFromFileCommand = new RelayCommand<string>(ImportModpackFromFile);
        ImportModpackFromClipboardCommand = new RelayCommand(ImportModpackFromClipboard);
        ExportModpackCommand = new RelayCommand<(Modpack, bool, string)>(t => ExportModpack(t.Item1, t.Item2, t.Item3));
        ShareModpackAsSMMCommand = new RelayCommand<(Modpack, string)>(t => ShareModpackAsSMM(t.Item1, t.Item2));
        CopyModpackToClipboardCommand = new RelayCommand<Modpack>(CopyModpackToClipboard);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        BrowseGamePathCommand = new RelayCommand(BrowseGamePath);
        AutoDetectGamePathCommand = new RelayCommand(AutoDetectGamePath);
        ImportFromNexusURLCommand = new AsyncRelayCommand<string>(ImportFromNexusURL);

        // Initialize on startup
        Settings = AppSettings.Load();
        LoadMods();
        RevalidateAPIKeyIfNeeded();
        _ = CheckForAppUpdate();
    }

    // ── Mod Operations ──────────────────────────────────────────────

    public void LoadMods()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var discovered = ModDiscoveryService.DiscoverMods(Settings);
            Mods = new ObservableCollection<Mod>(discovered.OrderBy(m => m.Manifest.Name, StringComparer.OrdinalIgnoreCase));
            DependencyResolver.ResolveAll(Mods.ToList());
            LoadModpacks();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }

        IsLoading = false;
        RefreshModCounts();
    }

    public void ToggleMod(Mod? mod)
    {
        if (mod == null) return;
        try
        {
            if (mod.IsEnabled)
                ModManagementService.DisableMod(mod, Settings);
            else
                ModManagementService.EnableMod(mod, Settings);

            mod.IsEnabled = !mod.IsEnabled;
            DependencyResolver.ResolveAll(Mods.ToList());
            RefreshModCounts();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void DeleteMod(Mod? mod)
    {
        if (mod == null) return;
        try
        {
            ModManagementService.DeleteMod(mod);
            Mods.Remove(mod);
            if (SelectedModID == mod.Id) SelectedModID = null;
            DependencyResolver.ResolveAll(Mods.ToList());
            RefreshModCounts();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void ImportMods(string[]? paths)
    {
        if (paths == null || paths.Length == 0) return;
        try
        {
            foreach (var path in paths)
            {
                var imported = ModManagementService.ImportMod(path, Settings);
                foreach (var newMod in imported)
                {
                    var existing = Mods.FirstOrDefault(m => m.Id == newMod.Id);
                    if (existing != null) Mods.Remove(existing);
                    Mods.Add(newMod);
                }
            }
            DependencyResolver.ResolveAll(Mods.ToList());
            RefreshModCounts();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public async Task ImportFromNexusURL(string? urlString)
    {
        if (string.IsNullOrEmpty(urlString)) return;

        var modId = ParseNexusModURL(urlString);
        if (modId == null)
        {
            ErrorMessage = "Invalid Nexus Mods URL. Expected format: nexusmods.com/stardewvalley/mods/1234";
            return;
        }

        if (string.IsNullOrEmpty(Settings.NexusAPIKey) || !Settings.IsAPIKeyValidated)
        {
            ErrorMessage = "Nexus API key required. Set it up in Settings.";
            return;
        }

        IsNexusLoading = true;
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            var files = await api.GetModFiles(modId.Value);
            var file = files.FirstOrDefault(f => f.IsPrimary == true)
                       ?? files.FirstOrDefault(f => f.CategoryName == "MAIN")
                       ?? files.FirstOrDefault();

            if (file == null)
            {
                ErrorMessage = "No downloadable files found for this mod.";
                IsNexusLoading = false;
                return;
            }

            if (Settings.IsNexusPremium)
            {
                var links = await api.GetDownloadLinks(modId.Value, file.FileId);
                if (links.Count == 0) { ErrorMessage = "No download links available."; IsNexusLoading = false; return; }
                var tempPath = await api.DownloadFile(links[0].Uri);
                var imported = ModManagementService.ImportMod(tempPath, Settings);
                try { System.IO.File.Delete(tempPath); } catch { }
                foreach (var newMod in imported)
                {
                    var existing = Mods.FirstOrDefault(m => m.Id == newMod.Id);
                    if (existing != null) Mods.Remove(existing);
                    Mods.Add(newMod);
                }
                DependencyResolver.ResolveAll(Mods.ToList());
                RefreshModCounts();
            }
            else
            {
                ErrorMessage = "Direct download requires Nexus Premium. Opening mod page in browser.";
                Process.Start(new ProcessStartInfo($"https://www.nexusmods.com/stardewvalley/mods/{modId}?tab=files") { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to download mod: {ex.Message}";
        }
        IsNexusLoading = false;
    }

    private static int? ParseNexusModURL(string urlString)
    {
        if (!Uri.TryCreate(urlString, UriKind.Absolute, out var uri)) return null;
        if (uri.Host?.Contains("nexusmods.com") != true) return null;
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var modsIndex = Array.IndexOf(segments, "mods");
        if (modsIndex >= 0 && modsIndex + 1 < segments.Length && int.TryParse(segments[modsIndex + 1], out var modId))
            return modId;
        return null;
    }

    // ── Update Checking ─────────────────────────────────────────────

    private async Task CheckForUpdates()
    {
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            // Update checking would go through SMAPI update check API
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Update check failed: {ex.Message}");
        }
    }

    private async Task CheckForAppUpdate()
    {
        try
        {
            AvailableUpdate = await UpdateService.CheckForUpdate();
        }
        catch
        {
            // Silently fail app update check
        }
    }

    // ── Game Launch ─────────────────────────────────────────────────

    public void LaunchGame()
    {
        try
        {
            GameLauncherService.Launch(Settings);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    // ── Nexus Operations ────────────────────────────────────────────

    private void RevalidateAPIKeyIfNeeded()
    {
        if (!string.IsNullOrEmpty(Settings.NexusAPIKey) && !Settings.IsAPIKeyValidated)
        {
            _ = ValidateAPIKey(Settings.NexusAPIKey);
        }
    }

    public async Task ValidateAPIKey(string? key)
    {
        if (string.IsNullOrEmpty(key)) return;
        try
        {
            var api = new NexusAPIService(key);
            var user = await api.ValidateKey();
            Settings.NexusAPIKey = key;
            Settings.IsAPIKeyValidated = true;
            Settings.NexusUserName = user.Name;
            Settings.IsNexusPremium = user.IsPremium ?? false;
            Settings.Save();
            OnPropertyChanged(nameof(Settings));
        }
        catch (Exception ex)
        {
            Settings.IsAPIKeyValidated = false;
            NexusError = ex.Message;
        }
    }

    public void DisconnectNexus()
    {
        Settings.NexusAPIKey = null;
        Settings.IsAPIKeyValidated = false;
        Settings.NexusUserName = null;
        Settings.IsNexusPremium = false;
        Settings.Save();
        OnPropertyChanged(nameof(Settings));
    }

    public async Task LoadTrendingMods()
    {
        IsNexusLoading = true;
        NexusError = null;
        NexusHasMore = true;
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            var mods = await api.BrowseMods("endorsements", 0);
            TrendingMods = new ObservableCollection<NexusModInfo>(mods);
        }
        catch (Exception ex)
        {
            NexusError = ex.Message;
        }
        IsNexusLoading = false;
    }

    public async Task LoadLatestMods()
    {
        IsNexusLoading = true;
        NexusError = null;
        NexusHasMore = true;
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            var mods = await api.BrowseMods("created_at", 0);
            LatestMods = new ObservableCollection<NexusModInfo>(mods);
        }
        catch (Exception ex)
        {
            NexusError = ex.Message;
        }
        IsNexusLoading = false;
    }

    public async Task SearchNexusMods(string query)
    {
        IsNexusLoading = true;
        NexusError = null;
        NexusHasMore = true;
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            var mods = await api.BrowseMods("downloads", 0, query);
            SearchResults = new ObservableCollection<NexusModInfo>(mods);
        }
        catch (Exception ex)
        {
            NexusError = ex.Message;
        }
        IsNexusLoading = false;
    }

    public async Task LoadMoreMods(NexusBrowseTab tab)
    {
        if (IsNexusLoadingMore || !NexusHasMore) return;
        IsNexusLoadingMore = true;
        try
        {
            var api = new NexusAPIService(Settings.NexusAPIKey);
            List<NexusModInfo> newMods;
            switch (tab)
            {
                case NexusBrowseTab.Trending:
                    newMods = await api.BrowseMods("endorsements", TrendingMods.Count);
                    if (newMods.Count == 0) NexusHasMore = false;
                    else foreach (var m in newMods) TrendingMods.Add(m);
                    break;
                case NexusBrowseTab.Latest:
                    newMods = await api.BrowseMods("created_at", LatestMods.Count);
                    if (newMods.Count == 0) NexusHasMore = false;
                    else foreach (var m in newMods) LatestMods.Add(m);
                    break;
                case NexusBrowseTab.Search:
                    newMods = await api.BrowseMods("downloads", SearchResults.Count, NexusSearchText);
                    if (newMods.Count == 0) NexusHasMore = false;
                    else foreach (var m in newMods) SearchResults.Add(m);
                    break;
            }
        }
        catch
        {
            // Silently fail on load-more
        }
        IsNexusLoadingMore = false;
    }

    private async Task RefreshCurrentNexusTab()
    {
        NexusError = null;
        switch (SelectedNexusTab)
        {
            case NexusBrowseTab.Trending:
                TrendingMods.Clear();
                await LoadTrendingMods();
                break;
            case NexusBrowseTab.Latest:
                LatestMods.Clear();
                await LoadLatestMods();
                break;
            case NexusBrowseTab.Search:
                if (!string.IsNullOrEmpty(NexusSearchText))
                    await SearchNexusMods(NexusSearchText);
                break;
        }
    }

    public void OpenNexusModPage(int modId)
    {
        Process.Start(new ProcessStartInfo($"https://www.nexusmods.com/stardewvalley/mods/{modId}") { UseShellExecute = true });
    }

    // ── Modpack Operations ──────────────────────────────────────────

    public void LoadModpacks()
    {
        var loaded = ModpackService.LoadModpacks(Settings);
        Modpacks = new ObservableCollection<Modpack>(loaded);
        OnPropertyChanged(nameof(FilteredModpacks));
    }

    public void CreateModpack(string name, string description)
    {
        var modpack = ModpackService.CreateModpack(name, description, Mods.ToList());
        Modpacks.Add(modpack);
        try
        {
            ModpackService.SaveModpacks(Modpacks.ToList(), Settings);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        OnPropertyChanged(nameof(FilteredModpacks));
    }

    public void ApplyModpack(Modpack? modpack)
    {
        if (modpack == null) return;
        IsModpackLoading = true;
        ModpackError = null;
        try
        {
            var result = ModpackService.ApplyModpack(modpack, Mods.ToList(), Settings);
            ActiveModpackID = modpack.Id;
            LoadMods();

            if (result.Missing.Count > 0)
            {
                var names = string.Join(", ", result.Missing.Select(m => m.Name));
                ModpackError = $"Applied profile. Missing mods: {names}";
            }
        }
        catch (Exception ex)
        {
            ModpackError = ex.Message;
        }
        IsModpackLoading = false;
    }

    public void ApplyVanilla()
    {
        foreach (var mod in Mods.Where(m => m.IsEnabled && !m.IsBuiltIn))
        {
            try
            {
                ModManagementService.DisableMod(mod, Settings);
                mod.IsEnabled = false;
            }
            catch { }
        }
        ActiveModpackID = null;
        RefreshModCounts();
    }

    public void DeleteModpack(Modpack? modpack)
    {
        if (modpack == null) return;
        try
        {
            ModpackService.DeleteModpack(modpack, Settings);
            Modpacks.Remove(modpack);
            if (ActiveModpackID == modpack.Id) ActiveModpackID = null;
            ModpackService.SaveModpacks(Modpacks.ToList(), Settings);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        OnPropertyChanged(nameof(FilteredModpacks));
    }

    public void ExportModpack(Modpack modpack, bool asZip, string path)
    {
        try
        {
            if (asZip)
                ModpackService.ExportAsZIP(modpack, Mods.ToList(), Settings, path);
            else
                ModpackService.ExportAsJSON(modpack, path);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void ShareModpackAsSMM(Modpack modpack, string path)
    {
        try
        {
            var shareable = ShareableModpack.From(modpack);
            var json = shareable.ToJson();
            System.IO.File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void CopyModpackToClipboard(Modpack? modpack)
    {
        if (modpack == null) return;
        try
        {
            var shareable = ShareableModpack.From(modpack);
            var json = shareable.ToJson();
            Clipboard.SetText(json);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void ImportModpackFromClipboard()
    {
        try
        {
            var text = Clipboard.GetText();
            var shareable = ShareableModpack.FromJson(text);
            if (shareable == null)
            {
                ErrorMessage = "No valid modpack data found in clipboard.";
                return;
            }
            var modpack = shareable.ToModpack();
            Modpacks.Add(modpack);
            ModpackService.SaveModpacks(Modpacks.ToList(), Settings);
            OnPropertyChanged(nameof(FilteredModpacks));
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void ImportModpackFromFile(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            var ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".smm")
            {
                var json = System.IO.File.ReadAllText(path);
                var shareable = ShareableModpack.FromJson(json);
                if (shareable != null)
                    Modpacks.Add(shareable.ToModpack());
            }
            else if (ext == ".json")
            {
                var modpack = ModpackService.ImportFromJSON(path);
                Modpacks.Add(modpack);
            }
            else
            {
                var (modpack, imported) = ModpackService.ImportFromZIP(path, Settings);
                Modpacks.Add(modpack);
                foreach (var newMod in imported)
                {
                    var existing = Mods.FirstOrDefault(m => m.Id == newMod.Id);
                    if (existing != null) Mods.Remove(existing);
                    Mods.Add(newMod);
                }
                DependencyResolver.ResolveAll(Mods.ToList());
            }
            ModpackService.SaveModpacks(Modpacks.ToList(), Settings);
            OnPropertyChanged(nameof(FilteredModpacks));
            RefreshModCounts();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void ToggleModpackEntry(Guid modpackID, string entryID)
    {
        var modpack = Modpacks.FirstOrDefault(mp => mp.Id == modpackID);
        if (modpack == null) return;

        var entry = modpack.Entries.FirstOrDefault(e => e.UniqueID == entryID);
        if (entry != null)
        {
            entry.IsEnabled = !entry.IsEnabled;
        }
        else
        {
            var mod = Mods.FirstOrDefault(m => m.Id == entryID);
            if (mod != null)
            {
                modpack.Entries.Add(new ModpackEntry
                {
                    UniqueID = mod.Id,
                    Name = mod.Manifest.Name,
                    Version = mod.Manifest.Version,
                    NexusModID = mod.NexusModID,
                    IsEnabled = true
                });
            }
        }

        modpack.UpdatedAt = DateTime.UtcNow;
        try { ModpackService.SaveModpacks(Modpacks.ToList(), Settings); } catch { }
    }

    public void ToggleExpandModpack(Guid? id)
    {
        ExpandedModpackID = ExpandedModpackID == id ? null : id;
    }

    // ── Settings Operations ─────────────────────────────────────────

    public void OpenSettings()
    {
        // Handled by the view layer opening SettingsWindow
    }

    public void BrowseGamePath()
    {
        // Handled by the view layer with FolderBrowserDialog
    }

    public void AutoDetectGamePath()
    {
        var path = GamePathDetector.Detect();
        if (!string.IsNullOrEmpty(path))
        {
            Settings.GamePath = path;
            Settings.Save();
            OnPropertyChanged(nameof(Settings));
            LoadMods();
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private void RefreshModCounts()
    {
        OnPropertyChanged(nameof(UserModCount));
        OnPropertyChanged(nameof(EnabledCount));
        OnPropertyChanged(nameof(DisabledCount));
        OnPropertyChanged(nameof(FilteredMods));
    }
}

// ── Typed RelayCommand<T> helper ────────────────────────────────

public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter is T t ? t : default) ?? true;
    public void Execute(object? parameter) => _execute(parameter is T t ? t : default);
}

public class AsyncRelayCommand<T> : ICommand
{
    private readonly Func<T?, Task> _execute;
    private readonly Func<T?, bool>? _canExecute;
    private bool _isExecuting;

    public AsyncRelayCommand(Func<T?, Task> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke(parameter is T t ? t : default) ?? true);

    public async void Execute(object? parameter)
    {
        if (_isExecuting) return;
        _isExecuting = true;
        CommandManager.InvalidateRequerySuggested();
        try { await _execute(parameter is T t ? t : default); }
        finally { _isExecuting = false; CommandManager.InvalidateRequerySuggested(); }
    }
}

// ── Stub models for services not yet created ────────────────────

public class AppUpdate
{
    public string Version { get; set; } = string.Empty;
    public string HtmlURL { get; set; } = string.Empty;
    public string DownloadURL { get; set; } = string.Empty;
}

public class ApplyModpackResult
{
    public List<ModpackEntry> Missing { get; set; } = new();
}
