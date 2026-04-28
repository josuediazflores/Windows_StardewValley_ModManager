using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using StardewModManager.Models;
using StardewModManager.ViewModels;
using UserControl = System.Windows.Controls.UserControl;
using DragEventArgs = System.Windows.DragEventArgs;

namespace StardewModManager.Views;

public partial class ModsView : UserControl
{
    private MainViewModel VM => (MainViewModel)DataContext;
    private bool _isDeleteMode;

    public ModsView()
    {
        InitializeComponent();
    }

    // ── Filter buttons ──────────────────────────────────────────

    private void Filter_All(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.All;
    private void Filter_Enabled(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.Enabled;
    private void Filter_Disabled(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.Disabled;
    private void Filter_Code(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.CodeMods;
    private void Filter_Packs(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.ContentPacks;

    // ── Selection ───────────────────────────────────────────────

    private void ModList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModListView.SelectedItem is Mod mod)
        {
            VM.SelectedModID = mod.Id;
        }
    }

    // ── Import buttons ──────────────────────────────────────────

    private void ImportMods_Click(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Title = "Select Mod ZIP Files",
            Filter = "ZIP files|*.zip|All files|*.*",
            Multiselect = true
        };

        if (ofd.ShowDialog() == true)
        {
            VM.ImportMods(ofd.FileNames);
            MessageBox.Show($"Successfully imported {ofd.FileNames.Length} mod(s).", "Import Complete", MessageBoxButton.OK);
        }
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select Mod Folder",
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            VM.ImportMods(new[] { dialog.SelectedPath });
            MessageBox.Show("Mod folder imported.", "Import Complete", MessageBoxButton.OK);
        }
    }

    private void NexusURL_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new InputDialog("Install from Nexus URL", "Paste a Nexus Mods link to download and install:");
        dialog.Owner = Window.GetWindow(this);
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResponseText))
        {
            _ = VM.ImportFromNexusURL(dialog.ResponseText);
        }
    }

    // ── Delete mode ─────────────────────────────────────────────

    private void ToggleDeleteMode_Click(object sender, RoutedEventArgs e)
    {
        _isDeleteMode = !_isDeleteMode;
        // In a full implementation, would switch the list template to show checkboxes
    }

    // ── Detail inspector actions ────────────────────────────────

    private void ShowInExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string path && !string.IsNullOrEmpty(path))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
    }

    private void ViewOnNexus_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is int modId)
        {
            VM.OpenNexusModPage(modId);
        }
    }

    // ── Drag and drop ───────────────────────────────────────────

    private void ModsView_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void ModsView_Drop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            VM.ImportMods(files);
            MessageBox.Show($"Imported {files.Length} item(s).", "Import Complete", MessageBoxButton.OK);
        }
    }
}
