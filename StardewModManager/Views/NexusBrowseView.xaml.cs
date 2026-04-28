using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using StardewModManager.Models;
using StardewModManager.ViewModels;
using UserControl = System.Windows.Controls.UserControl;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace StardewModManager.Views;

public partial class NexusBrowseView : UserControl
{
    private MainViewModel VM => (MainViewModel)DataContext;
    private NexusBrowseTab _currentTab = NexusBrowseTab.Trending;
    private bool _initialLoadDone;

    public NexusBrowseView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (VM != null && !_initialLoadDone && VM.Settings.IsAPIKeyValidated)
        {
            _initialLoadDone = true;
            _ = VM.LoadTrendingMods();
        }
    }

    // ── Tab switching ───────────────────────────────────────────

    private void Tab_Trending(object sender, RoutedEventArgs e)
    {
        _currentTab = NexusBrowseTab.Trending;
        VM.SelectedNexusTab = NexusBrowseTab.Trending;
        SearchBarPanel.Visibility = Visibility.Collapsed;
        UpdateModCardsSource();

        if (VM.TrendingMods.Count == 0)
            _ = VM.LoadTrendingMods();
    }

    private void Tab_Latest(object sender, RoutedEventArgs e)
    {
        _currentTab = NexusBrowseTab.Latest;
        VM.SelectedNexusTab = NexusBrowseTab.Latest;
        SearchBarPanel.Visibility = Visibility.Collapsed;
        UpdateModCardsSource();

        if (VM.LatestMods.Count == 0)
            _ = VM.LoadLatestMods();
    }

    private void Tab_Search(object sender, RoutedEventArgs e)
    {
        _currentTab = NexusBrowseTab.Search;
        VM.SelectedNexusTab = NexusBrowseTab.Search;
        SearchBarPanel.Visibility = Visibility.Visible;
        UpdateModCardsSource();
        NexusSearchBox.Focus();
    }

    private void UpdateModCardsSource()
    {
        ModCardsGrid.ItemsSource = _currentTab switch
        {
            NexusBrowseTab.Trending => VM.TrendingMods,
            NexusBrowseTab.Latest => VM.LatestMods,
            NexusBrowseTab.Search => VM.SearchResults,
            _ => VM.TrendingMods
        };
    }

    // ── Search ──────────────────────────────────────────────────

    private void SearchNexus_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(VM.NexusSearchText))
            _ = VM.SearchNexusMods(VM.NexusSearchText);
    }

    private void NexusSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(VM.NexusSearchText))
            _ = VM.SearchNexusMods(VM.NexusSearchText);
    }

    // ── Refresh ─────────────────────────────────────────────────

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        VM.RefreshNexusCommand.Execute(null);
    }

    // ── API Key setup ───────────────────────────────────────────

    private void ValidateApiKey_Click(object sender, RoutedEventArgs e)
    {
        var key = ApiKeyInput.Password;
        if (!string.IsNullOrWhiteSpace(key))
        {
            _ = VM.ValidateAPIKey(key);
        }
    }

    private void GetApiKey_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://www.nexusmods.com/users/myaccount?tab=api+access")
        {
            UseShellExecute = true
        });
    }

    // ── Infinite scroll ─────────────────────────────────────────

    private void NexusScroll_Changed(object sender, ScrollChangedEventArgs e)
    {
        if (sender is ScrollViewer sv)
        {
            // Load more when near the bottom (within 200px)
            if (sv.VerticalOffset >= sv.ScrollableHeight - 200 && sv.ScrollableHeight > 0)
            {
                _ = VM.LoadMoreMods(_currentTab);
            }
        }
    }

    // ── Card interactions ───────────────────────────────────────

    private void NexusCard_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement fe && fe.DataContext is NexusModInfo mod)
        {
            VM.OpenNexusModPage(mod.ModId);
        }
    }

    // ── Thumbnail loading ───────────────────────────────────────

    private void ModThumbnail_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Image img && img.Tag is string url && !string.IsNullOrEmpty(url))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(url, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnDemand;
                bitmap.DecodePixelWidth = 400;
                bitmap.EndInit();
                img.Source = bitmap;
            }
            catch
            {
                // Silently fail, placeholder will show
            }
        }
    }
}
