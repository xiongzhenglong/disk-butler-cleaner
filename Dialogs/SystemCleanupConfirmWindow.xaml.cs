using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Models;
using System.Windows;

namespace DiskButler.Cleaner.Dialogs;

public partial class SystemCleanupConfirmWindow : Window
{
    public SystemCleanupConfirmWindow(SystemCleanupAnalysis? analysis)
    {
        InitializeComponent();
        Analysis = analysis;
        DataContext = this;
    }

    public SystemCleanupAnalysis? Analysis { get; }
    public string TempSizeText => Analysis is null || Analysis.SystemTempBytes == 0
        ? "授权后复核"
        : ByteSizeFormatter.Format(Analysis.SystemTempBytes);
    public string UpdateSizeText => Analysis is null || Analysis.UpdateCacheBytes == 0
        ? "授权后复核"
        : ByteSizeFormatter.Format(Analysis.UpdateCacheBytes);
    public string UpdateDescription => Analysis?.UpdatePending == true
        ? "检测到待重启更新，本次会跳过这个目录。"
        : @"C:\Windows\SoftwareDistribution\Download 中的已下载更新包";

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
