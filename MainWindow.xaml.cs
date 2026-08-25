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
            "程序会列出所有已知分类：安全项目可一键勾选，需要重新下载或重建索引的项目只支持手动勾选。点击任一分类可查看扫描路径和清理影响。",
            "使用帮助",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

    private void Safety_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(
            this,
            "安全边界：\n\n1. 前端只提交规则 ID，实际路径由后端重新解析。\n2. 只允许 C 盘上的白名单目录。\n3. 跳过符号链接、目录联接和正在使用的文件。\n4. 普通清理保留白名单根目录本身。\n5. 安全勾选只包含低影响项目。\n6. 需要重新下载、重新索引的项目必须手动勾选。\n7. 系统清理只处理 Windows\\Temp 和更新下载缓存。",
            "白名单安全说明",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
}
