using DiskButler.Cleaner.Services;
using System.Windows.Markup;

namespace DiskButler.Cleaner.Infrastructure;

[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        LocalizationService.Get(Key);
}
