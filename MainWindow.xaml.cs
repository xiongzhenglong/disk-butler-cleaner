using DiskButler.Cleaner.Dialogs;
using DiskButler.Cleaner.Models;
using DiskButler.Cleaner.Services;
using DiskButler.Cleaner.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace DiskButler.Cleaner;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        var catalog = new CleanupRuleCatalog();
        var cleanupService = new CleanupService(catalog);
        _viewModel = new MainViewModel(cleanupService, new SystemCleanupService());
        DataContext = _viewModel;

        Loaded += async (_, _) => await _viewModel.ScanAsync();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxRestore_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (MaxRestoreButton is not null)
        {
            MaxRestoreButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }
    }

    private async void CleanButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = _viewModel.GetSelectedItems();
        if (selected.Count == 0)
        {
            return;
        }

        var dialog = new CleanupConfirmWindow(selected)
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true)
        {
            await _viewModel.CleanSelectedAsync();
        }
    }

    private async void SystemCleanButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SystemCleanupConfirmWindow(_viewModel.SystemAnalysis)
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true)
        {
            await _viewModel.RunSystemCleanupAsync();
        }
    }

    private void ItemDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CleanupItem item })
        {
            return;
        }

        new CleanupItemDetailsWindow(item)
        {
            Owner = this
        }.ShowDialog();
    }

    private void Help_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(
            this,
            LocalizationService.Get("Help_Text"),
            LocalizationService.Get("Help_Title"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);

    private void Safety_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(
            this,
            LocalizationService.Get("Safety_Text").Replace("\\n", "\n", StringComparison.Ordinal),
            LocalizationService.Get("Safety_Title"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu })
        {
            menu.PlacementTarget = (Button)sender;
            menu.IsOpen = true;
        }
    }

    private void LanguageOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string mode } || mode == LocalizationService.CurrentMode)
        {
            return;
        }

        if (!LocalizationService.SaveMode(mode) || !LocalizationService.RestartApplication())
        {
            MessageBox.Show(
                this,
                LocalizationService.Get("Language_RestartFailed"),
                LocalizationService.Get("Language_Title"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
