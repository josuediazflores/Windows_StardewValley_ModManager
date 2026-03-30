using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using StardewModManager.ViewModels;

namespace StardewModManager.Views;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _vm;

    public SettingsWindow(MainViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;
        InitializeComponent();
        RefreshSettingsUI();
    }

    // ── Tab switching ───────────────────────────────────────────

    private void Tab_General(object sender, RoutedEventArgs e)
    {
        GeneralPanel.Visibility = Visibility.Visible;
        NexusPanel.Visibility = Visibility.Collapsed;
        AboutPanel.Visibility = Visibility.Collapsed;
    }

    private void Tab_Nexus(object sender, RoutedEventArgs e)
    {
        GeneralPanel.Visibility = Visibility.Collapsed;
        NexusPanel.Visibility = Visibility.Visible;
        AboutPanel.Visibility = Visibility.Collapsed;
        RefreshNexusUI();
    }

    private void Tab_About(object sender, RoutedEventArgs e)
    {
        GeneralPanel.Visibility = Visibility.Collapsed;
        NexusPanel.Visibility = Visibility.Collapsed;
        AboutPanel.Visibility = Visibility.Visible;
    }

    // ── General tab ─────────────────────────────────────────────

    private void Theme_Stardew(object sender, RoutedEventArgs e)
    {
        _vm.Settings.Theme = Models.AppTheme.Stardew;
        _vm.Settings.Save();
    }

    private void Theme_Pink(object sender, RoutedEventArgs e)
    {
        _vm.Settings.Theme = Models.AppTheme.Pink;
        _vm.Settings.Save();
    }

    private void BrowseGamePath_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select Stardew Valley Game Directory",
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            _vm.Settings.GamePath = dialog.SelectedPath;
            _vm.Settings.Save();
            _vm.LoadMods();
            RefreshSettingsUI();
        }
    }

    private void AutoDetect_Click(object sender, RoutedEventArgs e)
    {
        _vm.AutoDetectGamePath();
        RefreshSettingsUI();
    }

    private void RefreshSettingsUI()
    {
        // Game found status
        var greenBrush = (Brush)FindResource("StardewGreenBrush");
        var redBrush = (Brush)FindResource("StardewRedBrush");

        GameFoundDot.Fill = _vm.Settings.IsGamePathValid ? greenBrush : redBrush;
        GameFoundText.Text = _vm.Settings.IsGamePathValid ? "Game found" : "Game not found";
        GameFoundText.Foreground = _vm.Settings.IsGamePathValid ? greenBrush : redBrush;

        SmapiDot.Fill = _vm.Settings.IsSMAPIInstalled ? greenBrush : redBrush;
        SmapiText.Text = _vm.Settings.IsSMAPIInstalled ? "SMAPI installed" : "SMAPI not found";
        SmapiText.Foreground = _vm.Settings.IsSMAPIInstalled ? greenBrush : redBrush;
    }

    // ── Nexus tab ───────────────────────────────────────────────

    private void RefreshNexusUI()
    {
        if (_vm.Settings.IsAPIKeyValidated)
        {
            NexusConnectedPanel.Visibility = Visibility.Visible;
            NexusSetupPanel.Visibility = Visibility.Collapsed;
            NexusUsername.Text = $"as {_vm.Settings.NexusUserName ?? "Unknown"}";
            PremiumBadge.Visibility = _vm.Settings.IsNexusPremium ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            NexusConnectedPanel.Visibility = Visibility.Collapsed;
            NexusSetupPanel.Visibility = Visibility.Visible;
        }
    }

    private async void ValidateKey_Click(object sender, RoutedEventArgs e)
    {
        var key = SettingsApiKeyInput.Password;
        if (string.IsNullOrWhiteSpace(key)) return;

        ValidatingSpinner.Visibility = Visibility.Visible;
        await _vm.ValidateAPIKey(key);
        ValidatingSpinner.Visibility = Visibility.Collapsed;
        RefreshNexusUI();
    }

    private void GetKey_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://www.nexusmods.com/users/myaccount?tab=api+access")
        {
            UseShellExecute = true
        });
    }

    private void DisconnectNexus_Click(object sender, RoutedEventArgs e)
    {
        _vm.DisconnectNexus();
        RefreshNexusUI();
    }

    // ── About tab ───────────────────────────────────────────────

    private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        UpdateCheckResult.Text = "Checking...";
        UpdateCheckResult.Foreground = (Brush)FindResource("TextMutedBrush");

        _vm.CheckForAppUpdateCommand.Execute(null);

        // Wait a bit for the async check to complete
        await Task.Delay(3000);

        if (_vm.AvailableUpdate != null)
        {
            UpdateCheckResult.Text = $"v{_vm.AvailableUpdate.Version} available!";
            UpdateCheckResult.Foreground = (Brush)FindResource("StardewOrangeBrush");
            UpdateAvailablePanel.Visibility = Visibility.Visible;
            UpdateVersionText.Text = $"Update to v{_vm.AvailableUpdate.Version}";
        }
        else
        {
            UpdateCheckResult.Text = "You're up to date.";
            UpdateCheckResult.Foreground = (Brush)FindResource("StardewGreenBrush");
            UpdateAvailablePanel.Visibility = Visibility.Collapsed;
        }
    }

    private void PerformUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AvailableUpdate != null)
        {
            Process.Start(new ProcessStartInfo(_vm.AvailableUpdate.DownloadURL)
            {
                UseShellExecute = true
            });
        }
    }

    private void ViewReleaseNotes_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AvailableUpdate != null)
        {
            Process.Start(new ProcessStartInfo(_vm.AvailableUpdate.HtmlURL)
            {
                UseShellExecute = true
            });
        }
    }
}
