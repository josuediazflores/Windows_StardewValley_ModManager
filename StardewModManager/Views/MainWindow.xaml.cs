using System.Windows;
using System.Windows.Input;
using StardewModManager.ViewModels;

namespace StardewModManager.Views;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }

    public MainWindow()
    {
        ViewModel = new MainViewModel();
        DataContext = ViewModel;
        InitializeComponent();
        UpdateSidebarSelection();
    }

    // ── Sidebar navigation ──────────────────────────────────────

    private void Sidebar_Modpacks_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SidebarSelection = SidebarItem.Modpacks;
        UpdateSidebarSelection();
    }

    private void Sidebar_Mods_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SidebarSelection = SidebarItem.InstalledMods;
        UpdateSidebarSelection();
    }

    private void Sidebar_Nexus_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SidebarSelection = SidebarItem.BrowseNexus;
        UpdateSidebarSelection();
    }

    private void UpdateSidebarSelection()
    {
        // Visual state: highlight selected sidebar button
        var accentBg = FindResource("AccentGoldBrush") as System.Windows.Media.Brush;
        var frameBorder = FindResource("FrameBorderBrush") as System.Windows.Media.Brush;
        var transparent = System.Windows.Media.Brushes.Transparent;

        var buttons = new[] { BtnModpacks, BtnMods, BtnNexus };
        var items = new[] { SidebarItem.Modpacks, SidebarItem.InstalledMods, SidebarItem.BrowseNexus };

        for (int i = 0; i < buttons.Length; i++)
        {
            var isSelected = ViewModel.SidebarSelection == items[i];
            // The style template handles hover; we need to set a tag or property
            // that indicates selection. Use the Tag property.
            buttons[i].Tag = isSelected ? "Selected" : null;
            buttons[i].Opacity = isSelected ? 1.0 : 0.85;
        }
    }

    // ── Settings ────────────────────────────────────────────────

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(ViewModel);
        settingsWindow.Owner = this;
        settingsWindow.ShowDialog();
    }

    // ── Update banner ───────────────────────────────────────────

    private void UpdateAvailable_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.AvailableUpdate != null)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ViewModel.AvailableUpdate.HtmlURL)
            {
                UseShellExecute = true
            });
        }
    }

    // ── Window chrome buttons ───────────────────────────────────

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
