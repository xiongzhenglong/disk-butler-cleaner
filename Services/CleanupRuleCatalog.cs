using DiskButler.Cleaner.Models;
using System.IO;

namespace DiskButler.Cleaner.Services;

/// <summary>
/// 可解释白名单：每个条目都有明确的目录规则和可预期的清理后果。
/// 安全项可一键勾选；需要重新下载、重建索引或可能影响离线使用的项目只允许手动勾选。
/// </summary>
public sealed class CleanupRuleCatalog
{
    public IReadOnlyList<CleanupRule> GetRules()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return
        [
            new(
                "temp", "临时文件",
                "当前用户的标准 Temp 目录，由软件运行、安装和解压过程自动产生。",
                "没有影响；正在使用的文件会自动跳过。",
                CleanupCategory.Junk, CleanupRisk.Safe, "临",
                () => Paths(Path.Combine(local, "Temp"))),
            new(
                "crash-reports", "崩溃报告",
                "程序崩溃时产生的转储文件和 Windows 错误报告。",
                "不影响软件运行；仅在排查崩溃问题时需要保留。",
                CleanupCategory.Junk, CleanupRisk.Safe, "崩",
                () => Paths(
                    Path.Combine(local, "CrashDumps"),
                    Path.Combine(local, "Microsoft", "Windows", "WER"))),
            new(
                "squirrel-temp", "安装器临时文件",
                "Squirrel 安装器升级或解压时留下的临时目录。",
                "不影响已经安装的软件。",
                CleanupCategory.Junk, CleanupRisk.Safe, "装",
                () => Paths(Path.Combine(local, "SquirrelTemp"))),
            new(
                "onedrive-logs", "OneDrive 日志",
                "OneDrive 同步客户端生成的诊断日志。",
                "不删除云端或本地文件；正在写入的日志会跳过。",
                CleanupCategory.Junk, CleanupRisk.Safe, "云",
                () => Paths(Path.Combine(local, "Microsoft", "OneDrive", "logs"))),
            new(
                "user-diagnostics", "用户诊断记录",
                "Windows 和应用写入当前用户 Diagnostics 目录的诊断记录。",
                "可能减少故障排查线索，不影响日常运行。",
                CleanupCategory.Junk, CleanupRisk.Caution, "诊",
                () => Paths(Path.Combine(local, "Diagnostics"))),

            new(
                "edge-cache", "Edge 浏览器缓存",
                "Microsoft Edge 各用户配置下的网页、脚本和图形缓存。",
                "常用网页首次打开可能稍慢；不碰账号、密码和历史记录。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "Ed",
                () => BrowserCachePaths(Path.Combine(local, "Microsoft", "Edge", "User Data"))),
            new(
                "chrome-cache", "Chrome 浏览器缓存",
                "Google Chrome 各用户配置下的网页、脚本和图形缓存。",
                "常用网页首次打开可能稍慢；不碰账号、密码和历史记录。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "Ch",
                () => BrowserCachePaths(Path.Combine(local, "Google", "Chrome", "User Data"))),
            new(
                "360-browser-cache", "360 浏览器缓存",
                "360 极速、极速 X 和安全浏览器各用户配置下的缓存。",
                "常用网页首次打开可能稍慢；不碰账号、密码和历史记录。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "36",
                () => BrowserCachePaths(
                    Path.Combine(local, "360Chrome", "Chrome", "User Data"),
                    Path.Combine(local, "360ChromeX", "Chrome", "User Data"),
                    Path.Combine(roaming, "360se6", "User Data"))),
            new(
                "cent-browser-cache", "CentBrowser 缓存",
                "CentBrowser 各用户配置下的网页、脚本和图形缓存。",
                "常用网页首次打开可能稍慢；不碰账号、密码和历史记录。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "Ce",
                () => BrowserCachePaths(Path.Combine(local, "CentBrowser", "User Data"))),
            new(
                "quark-browser-cache", "夸克浏览器缓存",
                "夸克浏览器各用户配置下的网页、脚本和图形缓存。",
                "常用网页首次打开可能稍慢；不碰账号、密码和历史记录。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "夸",
                () => BrowserCachePaths(Path.Combine(local, "Quark", "User Data"))),
            new(
                "vscode-cache", "VS Code 缓存",
                "Visual Studio Code 的界面、脚本和工作台缓存目录。",
                "下次启动会自动重建；不包含设置、插件和项目。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "VS",
                () => Paths(
                    Path.Combine(roaming, "Code", "Cache"),
                    Path.Combine(roaming, "Code", "CachedData"),
                    Path.Combine(roaming, "Code", "Code Cache"),
                    Path.Combine(roaming, "Code", "GPUCache"))),
            new(
                "discord-cache", "Discord 缓存",
                "Discord 稳定版、PTB 和 Canary 的网页及图形缓存。",
                "不会删除账号和聊天记录；图片可能重新下载。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "DC",
                () => ElectronCachePaths(roaming, "discord", "discordptb", "discordcanary")),
            new(
                "slack-cache", "Slack 缓存",
                "Slack 桌面客户端的网页、脚本和图形缓存。",
                "不会删除工作区和聊天记录；内容会按需重新下载。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "SL",
                () => ElectronCachePaths(roaming, "Slack")),
            new(
                "steam-web-cache", "Steam 网页缓存",
                "Steam 商店和社区界面的 HTML 缓存。",
                "不删除游戏、存档或登录账号；商店页面会重新加载。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "ST",
                () => Paths(Path.Combine(local, "Steam", "htmlcache"))),
            new(
                "epic-web-cache", "Epic 网页缓存",
                "Epic Games Launcher 的 webcache 系列目录。",
                "不删除游戏和存档；启动器页面会重新加载。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "EP",
                () => PrefixedDirectories(Path.Combine(local, "EpicGamesLauncher", "Saved"), "webcache")),
            new(
                "adobe-media-cache", "Adobe 媒体缓存",
                "Premiere Pro、After Effects 等生成的媒体分析缓存。",
                "项目素材不受影响，但重新打开工程时可能重新生成峰值和索引。",
                CleanupCategory.AppCache, CleanupRisk.Caution, "AD",
                () => Paths(
                    Path.Combine(roaming, "Adobe", "Common", "Media Cache"),
                    Path.Combine(roaming, "Adobe", "Common", "Media Cache Files"))),
            new(
                "visual-studio-cache", "Visual Studio 缓存",
                "Visual Studio 各版本的组件模型和图像库缓存。",
                "设置、扩展和项目不受影响；下次启动可能重新构建缓存。",
                CleanupCategory.AppCache, CleanupRisk.Caution, "VS",
                () => VersionedSubdirectories(
                    Path.Combine(local, "Microsoft", "VisualStudio"),
                    "ComponentModelCache", "ImageLibrary")),
            new(
                "jetbrains-cache", "JetBrains 缓存",
                "IDEA、Rider、PyCharm 等产品的缓存、索引、临时文件和日志。",
                "项目不受影响；大型项目需要重新索引。",
                CleanupCategory.AppCache, CleanupRisk.Caution, "JB",
                () => VersionedSubdirectories(
                    Path.Combine(local, "JetBrains"),
                    "caches", "index", "tmp", "log")),
            new(
                "directx-shader-cache", "DirectX 着色器缓存",
                "Windows Direct3D 自动生成的着色器编译缓存。",
                "游戏或图形应用首次启动可能稍慢，之后会自动重建。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "DX",
                () => Paths(Path.Combine(local, "D3DSCache"))),
            new(
                "nvidia-shader-cache", "NVIDIA 着色器缓存",
                "NVIDIA 驱动自动生成的 DirectX 和 OpenGL 着色器缓存。",
                "使用 NVIDIA 显卡的游戏首次启动可能稍慢，之后会自动重建。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "NV",
                () => Paths(
                    Path.Combine(local, "NVIDIA", "DXCache"),
                    Path.Combine(local, "NVIDIA", "GLCache"))),
            new(
                "amd-shader-cache", "AMD 着色器缓存",
                "AMD 驱动自动生成的 DirectX 和 OpenGL 着色器缓存。",
                "使用 AMD 显卡的游戏首次启动可能稍慢，之后会自动重建。",
                CleanupCategory.AppCache, CleanupRisk.Safe, "AM",
                () => Paths(
                    Path.Combine(local, "AMD", "DxCache"),
                    Path.Combine(local, "AMD", "DxcCache"),
                    Path.Combine(local, "AMD", "GLCache"))),

            new(
                "npm-cache", "npm 缓存",
                "Node.js npm 包管理器保存的下载缓存。",
                "以后安装依赖时会按需重新下载；建议在 npm 空闲时清理。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "N",
                () => Paths(Path.Combine(local, "npm-cache"))),
            new(
                "yarn-cache", "Yarn 缓存",
                "Yarn Classic 和 Berry 保存的包下载缓存。",
                "以后安装依赖时会按需重新下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "Y",
                () => Paths(
                    Path.Combine(local, "Yarn", "Cache"),
                    Path.Combine(local, "Yarn", "Berry", "Cache"))),
            new(
                "pnpm-store", "pnpm 内容仓库",
                "pnpm 默认位置中的全局内容寻址仓库。",
                "已有项目不被删除，但后续安装可能重新下载和重新链接依赖。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "PN",
                () => Paths(Path.Combine(local, "pnpm", "store"))),
            new(
                "pip-cache", "pip 缓存",
                "Python pip 包管理器保存的 HTTP 和 wheel 下载缓存。",
                "以后安装依赖时会按需重新下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "Py",
                () => Paths(Path.Combine(local, "pip", "cache"))),
            new(
                "uv-cache", "uv 缓存",
                "Python uv 包管理器保存的下载及构建缓存。",
                "以后同步环境时会按需重新下载或构建。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "UV",
                () => Paths(Path.Combine(local, "uv", "cache"))),
            new(
                "nuget-http-cache", "NuGet 下载缓存",
                "NuGet HTTP 缓存中的包压缩文件、索引和响应数据。",
                "不影响已经恢复的项目；以后缺少包时会重新从源下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Safe, "ND",
                () => Paths(Path.Combine(local, "NuGet", "v3-cache"))),
            new(
                "nuget-global-packages", "NuGet 全局包",
                "NuGet 全局目录中按包名和版本完整解压的项目依赖。",
                "项目源码不受影响，但下次编译前需要恢复所需包；离线或私有源失效时可能恢复失败。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "NP",
                () => Paths(Path.Combine(user, ".nuget", "packages"))),
            new(
                "nuget-working-cache", "NuGet 临时与插件缓存",
                "NuGet 的插件缓存和 NuGetScratch 临时工作目录。",
                "不影响已经恢复的包；正在使用的文件会自动跳过。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Safe, "NT",
                () => Paths(
                    Path.Combine(local, "NuGet", "plugins-cache"),
                    Path.Combine(Path.GetTempPath(), "NuGetScratch"))),
            new(
                "gradle-dependency-cache", "Gradle 依赖缓存",
                "Gradle caches 目录中的依赖、构建缓存和元数据。",
                "项目源码不受影响；下次构建可能重新下载依赖并重新计算任务。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "GD",
                () => Paths(Path.Combine(user, ".gradle", "caches"))),
            new(
                "gradle-wrapper-cache", "Gradle Wrapper 发行包",
                "Gradle Wrapper 下载并解压的不同 Gradle 版本。",
                "项目源码不受影响；下次使用对应版本时会重新下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "GW",
                () => Paths(Path.Combine(user, ".gradle", "wrapper", "dists"))),
            new(
                "maven-cache", "Maven 本地仓库",
                "Maven 默认 .m2 目录中的本地依赖仓库。",
                "项目不被删除；下次构建需要重新下载依赖。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "M",
                () => Paths(Path.Combine(user, ".m2", "repository"))),
            new(
                "composer-cache", "Composer 缓存",
                "PHP Composer 在 Windows 默认位置保存的包缓存。",
                "项目不被删除；以后安装依赖时需要重新下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "CP",
                () => Paths(Path.Combine(local, "Composer"))),
            new(
                "go-module-cache", "Go 模块下载缓存",
                "Go 默认工作区中保存模块压缩包的 cache 子目录。",
                "不会删除项目；缺失模块会在后续构建时重新下载。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "Go",
                () => Paths(Path.Combine(user, "go", "pkg", "mod", "cache"))),
            new(
                "cargo-registry-cache", "Cargo Registry 缓存",
                "Cargo Registry 下载的 crate 压缩包和已解压源码。",
                "项目源码不受影响；后续构建可能重新下载并解包依赖。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "CR",
                () => Paths(
                    Path.Combine(user, ".cargo", "registry", "cache"),
                    Path.Combine(user, ".cargo", "registry", "src"))),
            new(
                "cargo-git-cache", "Cargo Git 依赖缓存",
                "Cargo 保存的 Git 依赖数据库和检出目录。",
                "项目源码不受影响；后续构建需要重新拉取 Git 依赖。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "CG",
                () => Paths(
                    Path.Combine(user, ".cargo", "git", "db"),
                    Path.Combine(user, ".cargo", "git", "checkouts"))),
            new(
                "android-cache", "Android 工具缓存",
                "Android 工具写入用户 .android 目录的 cache 子目录。",
                "SDK 和项目不受影响；部分内容会重新生成。",
                CleanupCategory.DevelopmentCache, CleanupRisk.Caution, "A",
                () => Paths(Path.Combine(user, ".android", "cache"))),

            new(
                "huggingface-cache", "Hugging Face 模型缓存",
                "Hugging Face Hub 下载到默认用户缓存中的模型快照和数据。",
                "本地项目不受影响，但离线模型会消失并需要重新下载。",
                CleanupCategory.LargeCache, CleanupRisk.Caution, "HF",
                () => Paths(Path.Combine(user, ".cache", "huggingface", "hub"))),
            new(
                "modelscope-cache", "ModelScope 模型缓存",
                "ModelScope Hub 下载到默认用户缓存中的模型内容。",
                "离线模型会消失，后续使用需要重新下载。",
                CleanupCategory.LargeCache, CleanupRisk.Caution, "MS",
                () => Paths(Path.Combine(user, ".cache", "modelscope", "hub"))),
            new(
                "torch-cache", "PyTorch Hub 缓存",
                "PyTorch Hub 默认目录中的仓库、权重和检查点缓存。",
                "离线权重会消失，后续使用需要重新下载。",
                CleanupCategory.LargeCache, CleanupRisk.Caution, "PT",
                () => Paths(Path.Combine(user, ".cache", "torch", "hub"))),
            new(
                "playwright-cache", "Playwright 浏览器",
                "Playwright 下载到默认位置的 Chromium、Firefox、WebKit 运行时。",
                "测试代码不受影响，但运行测试前需要重新安装浏览器。",
                CleanupCategory.LargeCache, CleanupRisk.Caution, "PW",
                () => Paths(Path.Combine(local, "ms-playwright"))),
            new(
                "cypress-cache", "Cypress 运行时",
                "Cypress 下载到默认位置的测试运行时缓存。",
                "测试项目不受影响，但下次运行时需要重新下载。",
                CleanupCategory.LargeCache, CleanupRisk.Caution, "CY",
                () => Paths(Path.Combine(local, "Cypress", "Cache")))
        ];
    }

    private static IReadOnlyList<string> Paths(params string[] paths) =>
        paths.Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static IReadOnlyList<string> ExistingPaths(params string[] paths) =>
        paths.Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static IReadOnlyList<string> ElectronCachePaths(string roaming, params string[] appNames)
    {
        var result = new List<string>();
        foreach (var appName in appNames)
        {
            var root = Path.Combine(roaming, appName);
            result.AddRange(Paths(
                Path.Combine(root, "Cache"),
                Path.Combine(root, "Code Cache"),
                Path.Combine(root, "GPUCache"),
                Path.Combine(root, "DawnCache")));
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IReadOnlyList<string> PrefixedDirectories(string root, string prefix)
    {
        if (!Directory.Exists(root))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateDirectories(root)
                .Where(path => Path.GetFileName(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }
        catch
        {
            return [];
        }
    }

    private static IReadOnlyList<string> VersionedSubdirectories(string root, params string[] childNames)
    {
        if (!Directory.Exists(root))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateDirectories(root)
                .SelectMany(version => childNames.Select(child => Path.Combine(version, child)))
                .Where(Directory.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch
        {
            return [];
        }
    }

    private static IReadOnlyList<string> BrowserCachePaths(params string[] userDataRoots)
    {
        var result = new List<string>();
        foreach (var root in userDataRoots.Where(Directory.Exists))
        {
            IEnumerable<string> profiles;
            try
            {
                profiles = Directory.EnumerateDirectories(root)
                    .Where(path =>
                    {
                        var name = Path.GetFileName(path);
                        return name.Equals("Default", StringComparison.OrdinalIgnoreCase) ||
                               name.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase);
                    })
                    .ToArray();
            }
            catch
            {
                continue;
            }

            foreach (var profile in profiles)
            {
                result.AddRange(ExistingPaths(
                    Path.Combine(profile, "Cache"),
                    Path.Combine(profile, "Code Cache"),
                    Path.Combine(profile, "GPUCache"),
                    Path.Combine(profile, "Service Worker", "CacheStorage"),
                    Path.Combine(profile, "Service Worker", "ScriptCache")));
            }
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
