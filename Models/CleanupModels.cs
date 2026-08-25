using DiskButler.Cleaner.Infrastructure;

namespace DiskButler.Cleaner.Models;

public enum CleanupCategory
{
    Junk,
    AppCache,
    DevelopmentCache,
    LargeCache
}

public enum CleanupRisk
{
    Safe,
    Caution
}

public sealed record CleanupRule(
    string Id,
    string Name,
    string Description,
    string Impact,
    CleanupCategory Category,
    CleanupRisk Risk,
    string IconGlyph,
    Func<IReadOnlyList<string>> ResolveTargets);

public sealed class CleanupItem : ObservableObject
{
    private bool _isSelected;
    private bool _isExpanded;

    public required CleanupRule Rule { get; init; }
    public required IReadOnlyList<CleanupPathDetail> Paths { get; init; }
    public long Size { get; init; }
    public bool IsNegligible { get; init; }
    public bool HasContent => Size > 0;

    public string Id => Rule.Id;
    public string Name => Rule.Name;
    public string Description => Rule.Description;
    public string Impact => Rule.Impact;
    public CleanupCategory Category => Rule.Category;
    public CleanupRisk Risk => Rule.Risk;
    public string IconGlyph => Rule.IconGlyph;
    public string SizeText => HasContent ? ByteSizeFormatter.Format(Size) : "未发现";
    public string CategoryText => Category switch
    {
        CleanupCategory.Junk => "垃圾残留",
        CleanupCategory.AppCache => "软件缓存",
        CleanupCategory.DevelopmentCache => "开发缓存",
        _ => "大型下载缓存"
    };
    public string RiskText => Risk == CleanupRisk.Safe ? "安全" : "谨慎";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }
}

public sealed record CleanupPathDetail(string Path, long Size)
{
    public string SizeText => Size > 0 ? ByteSizeFormatter.Format(Size) : "未发现";
}

public sealed record DriveSnapshot(long Total, long Free)
{
    public long Used => Math.Max(0, Total - Free);
    public double UsedPercent => Total <= 0 ? 0 : Used * 100d / Total;
    public bool IsSpaceTight => Total > 0 && (Free < Total * 0.15 || Free < 20L * 1024 * 1024 * 1024);
}

public sealed record CleanupScanResult(IReadOnlyList<CleanupItem> Items, DriveSnapshot Drive);

public sealed record CleanupItemResult(string Id, string Name, long Freed, int Skipped, string? Error);

public sealed record CleanupReport(
    IReadOnlyList<CleanupItemResult> Results,
    long TotalFreed,
    long FreeBefore,
    long FreeAfter);

public sealed record ScanProgress(int Completed, int Total, string CurrentName)
{
    public double Percent => Total == 0 ? 0 : Completed * 100d / Total;
}

public sealed record SystemCleanupAnalysis(long SystemTempBytes, long UpdateCacheBytes, bool UpdatePending)
{
    public long TotalBytes => SystemTempBytes + (UpdatePending ? 0 : UpdateCacheBytes);
}

public sealed record SystemCleanupReport(
    bool Success,
    long Freed,
    long FreeBefore,
    long FreeAfter,
    bool UpdateCacheSkipped,
    int Skipped,
    string? Error);
