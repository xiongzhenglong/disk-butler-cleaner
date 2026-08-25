using DiskButler.Cleaner.Models;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace DiskButler.Cleaner.Dialogs;

public partial class CleanupItemDetailsWindow : Window
{
    public CleanupItemDetailsWindow(CleanupItem item)
    {
        InitializeComponent();
        Item = item;
        DataContext = this;
    }

    public CleanupItem Item { get; }

    private void OpenPath_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string path } || !Directory.Exists(path))
        {
            return;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "explorer.exe",
            UseShellExecute = true
        };
        startInfo.ArgumentList.Add(path);
        Process.Start(startInfo);
    }
}
