using DiskButler.Cleaner.Models;
using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace DiskButler.Cleaner.Services;

public sealed class SystemCleanupService
{
    private const int UacCancelledError = 1223;

    public Task<SystemCleanupAnalysis> AnalyzeAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var (systemTemp, updateCache) = GetSystemPaths();
            return new SystemCleanupAnalysis(
                SafeFileSystem.MeasureDirectory(systemTemp, cancellationToken),
                SafeFileSystem.MeasureDirectory(updateCache, cancellationToken),
                IsUpdatePending());
        }, cancellationToken);

    public async Task<SystemCleanupReport> RunElevatedAsync(CancellationToken cancellationToken = default)
    {
        var resultPath = Path.Combine(Path.GetTempPath(), $"DiskButler-SystemClean-{Guid.NewGuid():N}.json");
        try
        {
            var executable = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            {
                return Failed(LocalizationService.Get("Error_ExecutableMissing"));
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory
            };
            startInfo.ArgumentList.Add("--system-clean-result");
            startInfo.ArgumentList.Add(resultPath);

            Process? process;
            try
            {
                process = Process.Start(startInfo);
            }
            catch (Win32Exception exception) when (exception.NativeErrorCode == UacCancelledError)
            {
                return Failed(LocalizationService.Get("Error_UacCancelled"));
            }

            if (process is null)
            {
                return Failed(LocalizationService.Get("Error_ElevatedStartFailed"));
            }

            await process.WaitForExitAsync(cancellationToken);
            if (!File.Exists(resultPath))
            {
                return Failed(LocalizationService.Format("Error_ElevatedNoResultFormat", process.ExitCode));
            }

            var json = await File.ReadAllTextAsync(resultPath, cancellationToken);
            return JsonSerializer.Deserialize<SystemCleanupReport>(json) ?? Failed(LocalizationService.Get("Error_ResultReadFailed"));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return Failed(LocalizationService.Format("Error_SystemCleanupFailedFormat", exception.Message));
        }
        finally
        {
            try
            {
                File.Delete(resultPath);
            }
            catch
            {
                // 临时结果文件清理由系统后续回收。
            }
        }
    }

    public static async Task<SystemCleanupReport> ExecuteElevatedWorkerAsync()
    {
        var freeBefore = GetCDriveFreeSpace();
        var skipped = 0;
        var updatePending = IsUpdatePending();
        var (systemTemp, updateCache) = GetSystemPaths();

        try
        {
            if (!IsExactSystemTarget(systemTemp, "Temp"))
            {
                return Failed(LocalizationService.Get("Error_SystemTempValidation"));
            }

            skipped += SafeFileSystem.DeleteDirectoryContents(systemTemp);

            if (!updatePending)
            {
                if (!IsExactSystemTarget(updateCache, Path.Combine("SoftwareDistribution", "Download")))
                {
                    return Failed(LocalizationService.Get("Error_UpdateValidation"));
                }

                await RunScAsync("stop", "wuauserv");
                try
                {
                    await Task.Delay(800);
                    skipped += SafeFileSystem.DeleteDirectoryContents(updateCache);
                }
                finally
                {
                    await RunScAsync("start", "wuauserv");
                }
            }

            var freeAfter = GetCDriveFreeSpace();
            return new SystemCleanupReport(
                true,
                Math.Max(0, freeAfter - freeBefore),
                freeBefore,
                freeAfter,
                updatePending,
                skipped,
                null);
        }
        catch (Exception exception)
        {
            return new SystemCleanupReport(
                false,
                0,
                freeBefore,
                GetCDriveFreeSpace(),
                updatePending,
                skipped,
                exception.Message);
        }
    }

    public static bool IsUpdatePending()
    {
        try
        {
            using var componentServicing = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
            using var windowsUpdate = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
            return componentServicing is not null || windowsUpdate is not null;
        }
        catch
        {
            return true;
        }
    }

    private static (string SystemTemp, string UpdateCache) GetSystemPaths()
    {
        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
        var windowsDirectory = Directory.GetParent(Environment.SystemDirectory)?.FullName
            ?? Path.Combine(systemRoot, "Windows");
        return (
            Path.Combine(windowsDirectory, "Temp"),
            Path.Combine(windowsDirectory, "SoftwareDistribution", "Download"));
    }

    private static bool IsExactSystemTarget(string target, string relative)
    {
        try
        {
            var windowsDirectory = Directory.GetParent(Environment.SystemDirectory)?.FullName;
            if (windowsDirectory is null)
            {
                return false;
            }

            var expected = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(windowsDirectory, relative)));
            var actual = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
            return string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase) &&
                   !SafeFileSystem.IsReparsePoint(actual);
        }
        catch
        {
            return false;
        }
    }

    private static async Task RunScAsync(string command, string serviceName)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "sc.exe"),
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add(command);
        startInfo.ArgumentList.Add(serviceName);

        using var process = Process.Start(startInfo);
        if (process is not null)
        {
            await process.WaitForExitAsync();
        }
    }

    private static long GetCDriveFreeSpace()
    {
        try
        {
            return new DriveInfo(@"C:\").AvailableFreeSpace;
        }
        catch
        {
            return 0;
        }
    }

    private static SystemCleanupReport Failed(string error) =>
        new(false, 0, 0, 0, false, 0, error);
}
