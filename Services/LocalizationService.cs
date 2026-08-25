using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Text.Json;
using System.Windows;

namespace DiskButler.Cleaner.Services;

public static class LocalizationService
{
    public const string SystemMode = "system";
    public const string ChineseMode = "zh-CN";
    public const string EnglishMode = "en-US";

    private static readonly ResourceManager Resources = new(
        "DiskButler.Cleaner.Resources.Strings",
        typeof(LocalizationService).Assembly);

    private static CultureInfo ActiveCulture = CultureInfo.CurrentUICulture;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DiskButler.Cleaner",
        "settings.json");

    public static string CurrentMode { get; private set; } = SystemMode;
    public static bool IsChinese => ActiveCulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    public static string LanguageButtonText => IsChinese ? "中" : "EN";

    public static void Initialize(IReadOnlyList<string>? arguments = null)
    {
        CurrentMode = GetCommandLineMode(arguments) ?? LoadMode();
        ApplyCulture(ResolveCulture(CurrentMode));
    }

    public static string Get(string key) =>
        Resources.GetString(key, ActiveCulture) ?? key;

    public static string Format(string key, params object[] arguments) =>
        string.Format(ActiveCulture, Get(key), arguments);

    public static string GetRuleText(string id, RuleTextField field, string chineseFallback)
    {
        if (IsChinese)
        {
            return chineseFallback;
        }

        var text = RuleEnglishTextCatalog.Get(id);
        return field switch
        {
            RuleTextField.Name => text?.Name ?? chineseFallback,
            RuleTextField.Description => text?.Description ?? chineseFallback,
            RuleTextField.Impact => text?.Impact ?? chineseFallback,
            RuleTextField.Icon => text?.Icon ?? chineseFallback,
            _ => chineseFallback
        };
    }

    public static bool SaveMode(string mode)
    {
        if (mode is not (SystemMode or ChineseMode or EnglishMode))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new LanguageSettings(mode)));
            CurrentMode = mode;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool RestartApplication()
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            return false;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = true
        });
        Application.Current.Shutdown();
        return true;
    }

    private static string LoadMode()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return SystemMode;
            }

            var settings = JsonSerializer.Deserialize<LanguageSettings>(File.ReadAllText(SettingsPath));
            return settings?.Language is SystemMode or ChineseMode or EnglishMode
                ? settings.Language
                : SystemMode;
        }
        catch
        {
            return SystemMode;
        }
    }

    private static string? GetCommandLineMode(IReadOnlyList<string>? arguments)
    {
        if (arguments is null)
        {
            return null;
        }

        for (var index = 0; index < arguments.Count - 1; index++)
        {
            if (!arguments[index].Equals("--language", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return arguments[index + 1] is SystemMode or ChineseMode or EnglishMode
                ? arguments[index + 1]
                : null;
        }

        return null;
    }

    private static CultureInfo ResolveCulture(string mode)
    {
        if (mode == ChineseMode)
        {
            return CultureInfo.GetCultureInfo(ChineseMode);
        }

        if (mode == EnglishMode)
        {
            return CultureInfo.GetCultureInfo(EnglishMode);
        }

        return CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo(ChineseMode)
            : CultureInfo.GetCultureInfo(EnglishMode);
    }

    private static void ApplyCulture(CultureInfo culture)
    {
        ActiveCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    private sealed record LanguageSettings(string Language);
}

public enum RuleTextField
{
    Name,
    Description,
    Impact,
    Icon
}
