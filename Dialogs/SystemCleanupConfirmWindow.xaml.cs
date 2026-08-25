using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Models;
using DiskButler.Cleaner.Services;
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
        ? LocalizationService.Get("Status_ReviewAfterAuthorization")
        : ByteSizeFormatter.Format(Analysis.SystemTempBytes);
    public string UpdateSizeText => Analysis is null || Analysis.UpdateCacheBytes == 0
        ? LocalizationService.Get("Status_ReviewAfterAuthorization")
        : ByteSizeFormatter.Format(Analysis.UpdateCacheBytes);
    public string UpdateDescription => Analysis?.UpdatePending == true
        ? LocalizationService.Get("SystemDialog_UpdatePending")
        : LocalizationService.Get("SystemDialog_UpdatePath");

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
