using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Models;
using System.Windows;

namespace DiskButler.Cleaner.Dialogs;

public partial class CleanupConfirmWindow : Window
{
    public CleanupConfirmWindow(IReadOnlyList<CleanupItem> items)
    {
        InitializeComponent();
        Items = items;
        DataContext = this;
    }

    public IReadOnlyList<CleanupItem> Items { get; }
    public int ItemCount => Items.Count;
    public int CautionCount => Items.Count(item => item.Risk == CleanupRisk.Caution);
    public bool HasCaution => CautionCount > 0;
    public string TotalSizeText => ByteSizeFormatter.Format(Items.Sum(item => item.Size));

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
