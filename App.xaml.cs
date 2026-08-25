using DiskButler.Cleaner.Services;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace DiskButler.Cleaner;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        LocalizationService.Initialize(e.Args);
        base.OnStartup(e);

        var workerIndex = Array.FindIndex(e.Args, argument =>
            argument.Equals("--system-clean-result", StringComparison.OrdinalIgnoreCase));

        if (workerIndex >= 0 && workerIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var resultPath = e.Args[workerIndex + 1];
            var report = await SystemCleanupService.ExecuteElevatedWorkerAsync();
            try
            {
                await File.WriteAllTextAsync(resultPath, JsonSerializer.Serialize(report));
            }
            catch
            {
                // 调用方会根据结果文件缺失给出错误提示。
            }

            Shutdown(report.Success ? 0 : 2);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}
