using DiskButler.Cleaner.Models;
using System.IO;

namespace DiskButler.Cleaner.Services;

public sealed class CleanupService(CleanupRuleCatalog catalog)
{
    public Task<CleanupScanResult> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default) =>
        Task.Run(() => Scan(progress, cancellationToken), cancellationToken);

    public Task<CleanupReport> CleanAsync(IReadOnlyList<CleanupItem> selectedItems, CancellationToken cancellationToken = default) =>
        Task.Run(() => Clean(selectedItems, cancellationToken), cancellationToken);

    public DriveSnapshot GetDriveSnapshot()
    {
        try
        {
            var drive = new DriveInfo("C:\\");
            return drive.IsReady
                ? new DriveSnapshot(drive.TotalSize, drive.AvailableFreeSpace)
                : new DriveSnapshot(0, 0);
        }
        catch
        {
            return new DriveSnapshot(0, 0);
        }
    }

    private CleanupScanResult Scan(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        var drive = GetDriveSnapshot();
        var rules = catalog.GetRules();
        var scanned = new List<CleanupItem>();
        var negligibleThreshold = Math.Max(100L * 1024 * 1024, drive.Free / 100);

        for (var index = 0; index < rules.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rule = rules[index];
            progress?.Report(new ScanProgress(index, rules.Count, rule.Name));

            var details = new List<CleanupPathDetail>();
            foreach (var target in ResolveSafeTargets(rule))
            {
                var size = SafeFileSystem.MeasureDirectory(target, cancellationToken);
                details.Add(new CleanupPathDetail(target, size));
            }

            var total = details.Sum(detail => detail.Size);
            var negligible = total == 0 || total < negligibleThreshold;
            scanned.Add(new CleanupItem
            {
                Rule = rule,
                Paths = details.OrderByDescending(detail => detail.Size).ToArray(),
                Size = total,
                IsNegligible = negligible,
                IsSelected = ComputeDefault(rule, total)
            });
        }

        progress?.Report(new ScanProgress(rules.Count, rules.Count, LocalizationService.Get("Scan_Completed")));
        return new CleanupScanResult(
            scanned
                .OrderBy(item => item.Category)
                .ThenBy(item => item.Risk)
                .ThenByDescending(item => item.Size)
                .ToArray(),
            drive);
    }

    private CleanupReport Clean(IReadOnlyList<CleanupItem> selectedItems, CancellationToken cancellationToken)
    {
        var before = GetDriveSnapshot().Free;
        var rules = catalog.GetRules().ToDictionary(rule => rule.Id, StringComparer.OrdinalIgnoreCase);
        var results = new List<CleanupItemResult>();

        foreach (var item in selectedItems.DistinctBy(item => item.Id, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!rules.TryGetValue(item.Id, out var rule))
            {
                results.Add(new CleanupItemResult(
                    item.Id,
                    item.Name,
                    0,
                    0,
                    LocalizationService.Get("Error_RuleRejected")));
                continue;
            }

            var currentAllowed = ResolveSafeTargets(rule).ToHashSet(StringComparer.OrdinalIgnoreCase);
            long freed = 0;
            var skipped = 0;
            string? error = null;

            foreach (var detail in item.Paths)
            {
                if (!currentAllowed.Contains(detail.Path))
                {
                    error = LocalizationService.Get("Error_ScanChanged");
                    skipped++;
                    continue;
                }

                var pathBefore = SafeFileSystem.MeasureDirectory(detail.Path, cancellationToken);
                skipped += SafeFileSystem.DeleteDirectoryContents(detail.Path, cancellationToken);
                var pathAfter = SafeFileSystem.MeasureDirectory(detail.Path, cancellationToken);
                freed += Math.Max(0, pathBefore - pathAfter);
            }

            results.Add(new CleanupItemResult(item.Id, item.Name, freed, skipped, error));
        }

        var after = GetDriveSnapshot().Free;
        return new CleanupReport(results, results.Sum(result => result.Freed), before, after);
    }

    private static bool ComputeDefault(CleanupRule rule, long size) =>
        size > 0 && rule.Risk == CleanupRisk.Safe;

    private static IReadOnlyList<string> ResolveSafeTargets(CleanupRule rule)
    {
        var targets = new List<string>();
        foreach (var raw in rule.ResolveTargets())
        {
            if (TryNormalizeCDriveTarget(raw, out var normalized) &&
                (!Directory.Exists(normalized) || !SafeFileSystem.IsReparsePoint(normalized)))
            {
                targets.Add(normalized);
            }
        }

        return targets.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool TryNormalizeCDriveTarget(string raw, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        try
        {
            normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(raw));
            var root = Path.GetPathRoot(normalized);
            if (!string.Equals(root, @"C:\", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var cRoot = Path.GetFullPath("C:\\");
            return !string.Equals(normalized, Path.TrimEndingDirectorySeparator(cRoot), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            normalized = string.Empty;
            return false;
        }
    }
}
