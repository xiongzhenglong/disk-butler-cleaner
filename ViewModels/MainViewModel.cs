using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Models;
using DiskButler.Cleaner.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Data;
using System.Windows.Input;

namespace DiskButler.Cleaner.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly CleanupService _cleanupService;
    private readonly SystemCleanupService _systemCleanupService;
    private bool _isBusy;
    private bool _isScanning;
    private string _busyText = string.Empty;
    private string _statusText = "准备就绪";
    private double _progressValue;
    private DriveSnapshot _drive = new(0, 0);
    private string _selectedFilter = "all";
    private string _lastScanText = "尚未扫描";
    private bool _hasResult;
    private string _resultTitle = string.Empty;
    private string _resultDetail = string.Empty;
    private SystemCleanupAnalysis? _systemAnalysis;

    public MainViewModel(CleanupService cleanupService, SystemCleanupService systemCleanupService)
    {
        _cleanupService = cleanupService;
        _systemCleanupService = systemCleanupService;
        ItemsView = CollectionViewSource.GetDefaultView(Items);
        ItemsView.Filter = FilterItem;

        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsBusy);
        SelectSafeCommand = new RelayCommand(SelectSafe, () => !IsBusy && Items.Count > 0);
        ClearSelectionCommand = new RelayCommand(ClearSelection, () => !IsBusy && SelectedCount > 0);
        SetFilterCommand = new RelayCommand<string>(SetFilter);
        OpenPathCommand = new RelayCommand<string>(OpenPath);
    }

    public ObservableCollection<CleanupItem> Items { get; } = [];
    public ObservableCollection<CleanupGroupViewModel> Groups { get; } = [];
    public ICollectionView ItemsView { get; }
    public ICommand ScanCommand { get; }
    public ICommand SelectSafeCommand { get; }
    public ICommand ClearSelectionCommand { get; }
    public ICommand SetFilterCommand { get; }
    public ICommand OpenPathCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
            {
                return;
            }

            NotifyCommandStates();
            OnPropertyChanged(nameof(CanClean));
            OnPropertyChanged(nameof(CanRunSystemCleanup));
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set => SetProperty(ref _isScanning, value);
    }

    public string BusyText
    {
        get => _busyText;
        private set => SetProperty(ref _busyText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        private set => SetProperty(ref _progressValue, value);
    }

    public bool HasItems => Items.Count > 0;
    public int ItemCount => Items.Count;
    public int FoundItemCount => Items.Count(item => item.HasContent);
    public int GroupCount => Groups.Count;
    public int VisibleItemCount => ItemsView.Cast<object>().Count();
    public long FoundSize => Items.Sum(item => item.Size);
    public string FoundSizeText => ByteSizeFormatter.Format(FoundSize);
    public int SelectedCount => Items.Count(item => item.IsSelected);
    public long SelectedSize => Items.Where(item => item.IsSelected).Sum(item => item.Size);
    public string SelectedSizeText => ByteSizeFormatter.Format(SelectedSize);
    public bool CanClean => !IsBusy && SelectedCount > 0;
    public bool CanRunSystemCleanup => !IsBusy;

    public string DriveTotalText => ByteSizeFormatter.Format(Drive.Total);
    public string DriveFreeText => ByteSizeFormatter.Format(Drive.Free);
    public string DriveUsedText => ByteSizeFormatter.Format(Drive.Used);
    public double DriveUsedPercent => Drive.UsedPercent;
    public bool IsSpaceTight => Drive.IsSpaceTight;
    public string DriveStatusText => Drive.IsSpaceTight ? "空间紧张，建议清理" : "空间状态良好";

    public string SelectedFilter
    {
        get => _selectedFilter;
        private set
        {
            if (!SetProperty(ref _selectedFilter, value))
            {
                return;
            }

            OnPropertyChanged(nameof(AllFilterTag));
            OnPropertyChanged(nameof(JunkFilterTag));
            OnPropertyChanged(nameof(CacheFilterTag));
            OnPropertyChanged(nameof(CautionFilterTag));
        }
    }

    public string? AllFilterTag => SelectedFilter == "all" ? "Selected" : null;
    public string? JunkFilterTag => SelectedFilter == "junk" ? "Selected" : null;
    public string? CacheFilterTag => SelectedFilter == "cache" ? "Selected" : null;
    public string? CautionFilterTag => SelectedFilter == "caution" ? "Selected" : null;

    public string LastScanText
    {
        get => _lastScanText;
        private set => SetProperty(ref _lastScanText, value);
    }

    public bool HasResult
    {
        get => _hasResult;
        private set => SetProperty(ref _hasResult, value);
    }

    public string ResultTitle
    {
        get => _resultTitle;
        private set => SetProperty(ref _resultTitle, value);
    }

    public string ResultDetail
    {
        get => _resultDetail;
        private set => SetProperty(ref _resultDetail, value);
    }

    public SystemCleanupAnalysis? SystemAnalysis
    {
        get => _systemAnalysis;
        private set
        {
            if (!SetProperty(ref _systemAnalysis, value))
            {
                return;
            }

            OnPropertyChanged(nameof(SystemCleanupSizeText));
            OnPropertyChanged(nameof(SystemTempSizeText));
            OnPropertyChanged(nameof(UpdateCacheSizeText));
            OnPropertyChanged(nameof(SystemCleanupStatusText));
            OnPropertyChanged(nameof(UpdatePending));
        }
    }

    public string SystemCleanupSizeText => SystemAnalysis is null
        ? "等待分析"
        : SystemAnalysis.TotalBytes == 0
            ? "管理员权限下复核"
            : ByteSizeFormatter.Format(SystemAnalysis.TotalBytes);

    public string SystemTempSizeText => SystemAnalysis is null || SystemAnalysis.SystemTempBytes == 0
        ? "授权后复核"
        : ByteSizeFormatter.Format(SystemAnalysis.SystemTempBytes);

    public string UpdateCacheSizeText => SystemAnalysis is null || SystemAnalysis.UpdateCacheBytes == 0
        ? "授权后复核"
        : ByteSizeFormatter.Format(SystemAnalysis.UpdateCacheBytes);

    public string SystemCleanupStatusText => SystemAnalysis?.UpdatePending == true
        ? "检测到待重启更新，将跳过更新缓存"
        : "系统临时文件与 Windows 更新下载缓存";

    public bool UpdatePending => SystemAnalysis?.UpdatePending == true;

    public IReadOnlyList<CleanupItem> GetSelectedItems() =>
        Items.Where(item => item.IsSelected).ToArray();

    public async Task ScanAsync()
    {
        IsBusy = true;
        IsScanning = true;
        ProgressValue = 0;
        BusyText = "正在准备扫描…";
        StatusText = "正在扫描 C 盘白名单位置";

        try
        {
            var progress = new Progress<ScanProgress>(value =>
            {
                ProgressValue = value.Percent;
                BusyText = $"正在检查：{value.CurrentName}";
                StatusText = $"扫描进度 {value.Completed}/{value.Total}";
            });

            var cleanupTask = _cleanupService.ScanAsync(progress);
            var systemTask = _systemCleanupService.AnalyzeAsync();
            var scan = await cleanupTask;

            foreach (var item in Items)
            {
                item.PropertyChanged -= ItemOnPropertyChanged;
            }
            Items.Clear();
            foreach (var item in scan.Items)
            {
                item.PropertyChanged += ItemOnPropertyChanged;
                Items.Add(item);
            }
            BuildGroups();

            Drive = scan.Drive;
            try
            {
                SystemAnalysis = await systemTask;
            }
            catch
            {
                SystemAnalysis = new SystemCleanupAnalysis(0, 0, SystemCleanupService.IsUpdatePending());
            }

            ItemsView.Refresh();
            LastScanText = $"扫描于 {DateTime.Now:HH:mm}";
            StatusText = $"已扫描 {Items.Count} 类，{FoundItemCount} 类发现可清理内容";
            ProgressValue = 100;
            NotifyCollectionStates();
        }
        catch (Exception exception)
        {
            StatusText = $"扫描失败：{exception.Message}";
        }
        finally
        {
            IsScanning = false;
            IsBusy = false;
            BusyText = string.Empty;
        }
    }

    public async Task<CleanupReport?> CleanSelectedAsync()
    {
        var selected = GetSelectedItems();
        if (selected.Count == 0 || IsBusy)
        {
            return null;
        }

        IsBusy = true;
        BusyText = "正在清理已确认的项目…";
        StatusText = "清理进行中，请不要关闭程序";
        ProgressValue = 15;

        try
        {
            var report = await _cleanupService.CleanAsync(selected);
            ProgressValue = 100;
            ResultTitle = $"已释放 {ByteSizeFormatter.Format(report.TotalFreed)}";
            var skipped = report.Results.Sum(result => result.Skipped);
            ResultDetail = skipped > 0
                ? $"清理完成；{skipped} 个正在使用或受保护的文件已安全跳过。"
                : "清理完成，所有选中项目均已处理。";
            HasResult = true;
            StatusText = ResultDetail;

            await ReloadAfterCleanupAsync();
            return report;
        }
        catch (Exception exception)
        {
            StatusText = $"清理失败：{exception.Message}";
            return null;
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }
    }

    public async Task<SystemCleanupReport> RunSystemCleanupAsync()
    {
        IsBusy = true;
        BusyText = "等待管理员清理进程完成…";
        StatusText = "正在清理系统临时文件";
        ProgressValue = 35;

        try
        {
            var report = await _systemCleanupService.RunElevatedAsync();
            ProgressValue = 100;
            HasResult = true;
            if (report.Success)
            {
                ResultTitle = $"系统清理释放 {ByteSizeFormatter.Format(report.Freed)}";
                ResultDetail = report.UpdateCacheSkipped
                    ? "系统临时文件已清理；因为存在待重启更新，更新缓存已安全跳过。"
                    : report.Skipped > 0
                        ? $"系统清理完成；{report.Skipped} 个正在使用的项目已跳过。"
                        : "系统临时文件和更新下载缓存已清理。";
            }
            else
            {
                ResultTitle = "系统清理未执行";
                ResultDetail = report.Error ?? "未知错误";
            }

            StatusText = ResultDetail;
            Drive = _cleanupService.GetDriveSnapshot();
            SystemAnalysis = await _systemCleanupService.AnalyzeAsync();
            return report;
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }
    }

    private DriveSnapshot Drive
    {
        get => _drive;
        set
        {
            if (!SetProperty(ref _drive, value))
            {
                return;
            }

            OnPropertyChanged(nameof(DriveTotalText));
            OnPropertyChanged(nameof(DriveFreeText));
            OnPropertyChanged(nameof(DriveUsedText));
            OnPropertyChanged(nameof(DriveUsedPercent));
            OnPropertyChanged(nameof(IsSpaceTight));
            OnPropertyChanged(nameof(DriveStatusText));
        }
    }

    private async Task ReloadAfterCleanupAsync()
    {
        var scan = await _cleanupService.ScanAsync();
        foreach (var item in Items)
        {
            item.PropertyChanged -= ItemOnPropertyChanged;
        }
        Items.Clear();
        foreach (var item in scan.Items)
        {
            item.PropertyChanged += ItemOnPropertyChanged;
            Items.Add(item);
        }
        BuildGroups();
        Drive = scan.Drive;
        ItemsView.Refresh();
        LastScanText = $"刷新于 {DateTime.Now:HH:mm}";
        NotifyCollectionStates();
    }

    private void SetFilter(string? filter)
    {
        SelectedFilter = filter ?? "all";
        ItemsView.Refresh();
        OnPropertyChanged(nameof(VisibleItemCount));
    }

    private bool FilterItem(object item) => item is CleanupItem cleanupItem && SelectedFilter switch
    {
        "junk" => cleanupItem.Category == CleanupCategory.Junk,
        "cache" => cleanupItem.Category != CleanupCategory.Junk,
        "caution" => cleanupItem.Risk == CleanupRisk.Caution,
        _ => true
    };

    private void SelectSafe()
    {
        foreach (var item in Items)
        {
            item.IsSelected = item.Risk == CleanupRisk.Safe && item.HasContent;
        }
    }

    private void ClearSelection()
    {
        foreach (var item in Items)
        {
            item.IsSelected = false;
        }
    }

    private static void OpenPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!Directory.Exists(path))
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

    private void ItemOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CleanupItem.IsSelected))
        {
            return;
        }

        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedSize));
        OnPropertyChanged(nameof(SelectedSizeText));
        OnPropertyChanged(nameof(CanClean));
        foreach (var group in Groups)
        {
            group.NotifySelectionChanged();
        }
        NotifyCommandStates();
    }

    private void NotifyCollectionStates()
    {
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(FoundItemCount));
        OnPropertyChanged(nameof(GroupCount));
        OnPropertyChanged(nameof(VisibleItemCount));
        OnPropertyChanged(nameof(FoundSize));
        OnPropertyChanged(nameof(FoundSizeText));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedSize));
        OnPropertyChanged(nameof(SelectedSizeText));
        OnPropertyChanged(nameof(CanClean));
        NotifyCommandStates();
    }

    private void BuildGroups()
    {
        Groups.Clear();

        AddGroup(
            "系统与软件残留", "临时文件、日志与诊断记录", "净",
            "#FF7A2F", "#FFF2EA", CleanupCategory.Junk);
        AddGroup(
            "软件与浏览器缓存", "网页、界面、索引与图形缓存", "软",
            "#20A8E8", "#EAF8FE", CleanupCategory.AppCache);
        AddGroup(
            "开发工具缓存", "包管理器和构建工具的可下载内容", "开",
            "#8764D8", "#F2EDFF", CleanupCategory.DevelopmentCache);
        AddGroup(
            "大型下载缓存", "模型和测试运行时，仅支持手动勾选", "大",
            "#D98B16", "#FFF5DF", CleanupCategory.LargeCache);

        OnPropertyChanged(nameof(GroupCount));
    }

    private void AddGroup(
        string title,
        string subtitle,
        string iconGlyph,
        string accentColor,
        string softColor,
        CleanupCategory category)
    {
        var items = Items.Where(item => item.Category == category).ToArray();
        if (items.Length == 0)
        {
            return;
        }

        Groups.Add(new CleanupGroupViewModel(
            title, subtitle, iconGlyph, accentColor, softColor, category, items));
    }

    private void NotifyCommandStates()
    {
        (ScanCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
        (SelectSafeCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (ClearSelectionCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }
}
