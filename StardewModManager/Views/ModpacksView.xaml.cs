using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using StardewModManager.Models;
using StardewModManager.ViewModels;
using UserControl = System.Windows.Controls.UserControl;
using TextBox = System.Windows.Controls.TextBox;

namespace StardewModManager.Views;

public partial class ModpacksView : UserControl
{
    private MainViewModel VM => (MainViewModel)DataContext;

    public ModpacksView()
    {
        InitializeComponent();
    }

    // ── Filter buttons ──────────────────────────────────────────

    private void FilterAll_Click(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.All;
    private void FilterEnabled_Click(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.Enabled;
    private void FilterDisabled_Click(object sender, RoutedEventArgs e) => VM.FilterMode = ModFilter.Disabled;

    // ── Profile actions ─────────────────────────────────────────

    private void NewModpack_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new InputDialog("Create Profile", "Enter a name for the new profile:");
        dialog.Owner = Window.GetWindow(this);
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResponseText))
        {
            VM.CreateModpack(dialog.ResponseText, string.Empty);
        }
    }

    private void ImportModpack_Click(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Title = "Import Modpack",
            Filter = "Modpack files|*.json;*.zip;*.smm|All files|*.*",
            Multiselect = false
        };

        if (ofd.ShowDialog() == true)
        {
            VM.ImportModpackFromFile(ofd.FileName);
        }
    }

    private void CompareModpacks_Click(object sender, RoutedEventArgs e)
    {
        // Compare modpacks feature -- would open a dialog
        MessageBox.Show("Compare profiles feature coming soon.", "Compare", MessageBoxButton.OK);
    }

    // ── Modpack card interactions ───────────────────────────────

    private void ModpackCard_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is Guid id)
        {
            VM.ToggleExpandModpack(id);
        }
    }

    private void ApplyModpack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is Modpack modpack)
        {
            VM.ApplyModpack(modpack);
            var msg = VM.ModpackError ?? $"Profile \"{modpack.Name}\" loaded successfully.";
            MessageBox.Show(msg, "Profile Loaded", MessageBoxButton.OK);
        }
        e.Handled = true;
    }

    private void ExportModpack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is Modpack modpack)
        {
            var sfd = new SaveFileDialog
            {
                Title = "Export Modpack",
                FileName = $"{modpack.Name}.json",
                Filter = "JSON files|*.json|ZIP files|*.zip|SMM files|*.smm"
            };

            if (sfd.ShowDialog() == true)
            {
                var ext = System.IO.Path.GetExtension(sfd.FileName).ToLowerInvariant();
                if (ext == ".smm")
                    VM.ShareModpackAsSMM(modpack, sfd.FileName);
                else
                    VM.ExportModpack(modpack, ext == ".zip", sfd.FileName);
            }
        }
        e.Handled = true;
    }

    private void DeleteModpack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is Modpack modpack)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete \"{modpack.Name}\"? This cannot be undone.",
                "Delete Modpack",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                VM.DeleteModpack(modpack);
            }
        }
        e.Handled = true;
    }
}

/// <summary>
/// Simple input dialog for creating modpacks, entering names, etc.
/// </summary>
public class InputDialog : Window
{
    private readonly TextBox _textBox;
    public string ResponseText => _textBox.Text;

    public InputDialog(string title, string prompt)
    {
        Title = title;
        Width = 400;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = (System.Windows.Media.Brush)Application.Current.FindResource("ParchmentBrush");

        var panel = new StackPanel { Margin = new Thickness(20) };

        panel.Children.Add(new TextBlock
        {
            Text = prompt,
            FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("StardewFont"),
            FontSize = 16,
            Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("TextDarkBrush"),
            Margin = new Thickness(0, 0, 0, 12)
        });

        _textBox = new TextBox
        {
            FontSize = 14,
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 0, 0, 16)
        };
        panel.Children.Add(_textBox);

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelBtn = new Button { Content = "Cancel", Padding = new Thickness(16, 6, 16, 6), Margin = new Thickness(0, 0, 8, 0) };
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        buttonPanel.Children.Add(cancelBtn);

        var okBtn = new Button
        {
            Content = "Create",
            Padding = new Thickness(16, 6, 16, 6),
            Background = (System.Windows.Media.Brush)Application.Current.FindResource("StardewGreenBrush"),
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0)
        };
        okBtn.Click += (_, _) => { DialogResult = true; Close(); };
        buttonPanel.Children.Add(okBtn);

        panel.Children.Add(buttonPanel);
        Content = panel;

        Loaded += (_, _) => { _textBox.Focus(); };
    }
}
