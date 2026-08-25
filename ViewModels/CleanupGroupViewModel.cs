using DiskButler.Cleaner.Infrastructure;
using DiskButler.Cleaner.Models;
using DiskButler.Cleaner.Services;
using System.ComponentModel;

namespace DiskButler.Cleaner.ViewModels;

public sealed class CleanupGroupViewModel : ObservableObject
{
    private bool _isExpanded = true;

    public CleanupGroupViewModel(
        string title,
        string subtitle,
        string iconGlyph,
        string accentColor,
        string softColor,
        CleanupCategory category,
        IReadOnlyList<CleanupItem> items)
    {
        Title = title;
        Subtitle = subtitle;
        IconGlyph = iconGlyph;
        AccentColor = accentColor;
        SoftColor = softColor;
        Category = category;
        Items = items;

        foreach (var item in Items)
        {
            item.PropertyChanged += ItemOnPropertyChanged;
        }
    }

    public string Title { get; }
    public string Subtitle { get; }
    public string IconGlyph { get; }
    public string AccentColor { get; }
    public string SoftColor { get; }
    public CleanupCategory Category { get; }
    public IReadOnlyList<CleanupItem> Items { get; }
    public int ItemCount => Items.Count;
    public int FoundCount => Items.Count(item => item.HasContent);
    public bool HasContent => FoundCount > 0;
    public long TotalSize => Items.Sum(item => item.Size);
    public long SelectedSize => Items.Where(item => item.IsSelected).Sum(item => item.Size);
    public int SelectedCount => Items.Count(item => item.IsSelected);
    public string TotalSizeText => ByteSizeFormatter.Format(TotalSize);
    public string SelectedSizeText => ByteSizeFormatter.Format(SelectedSize);
    public string SummaryText => LocalizationService.Format(
        "Group_SummaryFormat",
        ItemCount,
        FoundCount,
        TotalSizeText,
        SelectedCount,
        SelectedSizeText);

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool? IsSelected
    {
        get
        {
            var selectableCount = FoundCount;
            var selected = SelectedCount;
            return selected == 0 ? false : selected == selectableCount ? true : null;
        }
        set
        {
            if (value is null)
            {
                return;
            }

            foreach (var item in Items)
            {
                item.IsSelected = value.Value && item.HasContent;
            }

            NotifySelectionChanged();
        }
    }

    public void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsSelected));
        OnPropertyChanged(nameof(SelectedSize));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedSizeText));
        OnPropertyChanged(nameof(SummaryText));
    }

    private void ItemOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CleanupItem.IsSelected))
        {
            NotifySelectionChanged();
        }
    }
}
