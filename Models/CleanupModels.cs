using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Services;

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
    string ChineseName,
    string ChineseDescription,
    string ChineseImpact,
    CleanupCategory Category,
    CleanupRisk Risk,
    string ChineseIconGlyph,
    Func<IReadOnlyList<string>> ResolveTargets)
{
    public string Name => LocalizationService.GetRuleText(Id, RuleTextField.Name, ChineseName);
    public string Description => LocalizationService.GetRuleText(Id, RuleTextField.Description, ChineseDescription);
    public string Impact => LocalizationService.GetRuleText(Id, RuleTextField.Impact, ChineseImpact);
    public string IconGlyph => LocalizationService.GetRuleText(Id, RuleTextField.Icon, ChineseIconGlyph);
}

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
    public string SizeText => HasContent ? ByteSizeFormatter.Format(Size) : LocalizationService.Get("Common_NotFound");
    public string CategoryText => Category switch
    {
        CleanupCategory.Junk => LocalizationService.Get("Category_Junk"),
        CleanupCategory.AppCache => LocalizationService.Get("Category_AppCache"),
        CleanupCategory.DevelopmentCache => LocalizationService.Get("Category_DevelopmentCache"),
        _ => LocalizationService.Get("Category_LargeCache")
    };
    public string RiskText => Risk == CleanupRisk.Safe
        ? LocalizationService.Get("Risk_Safe")
        : LocalizationService.Get("Risk_Caution");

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
    public string SizeText => Size > 0 ? ByteSizeFormatter.Format(Size) : LocalizationService.Get("Common_NotFound");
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
