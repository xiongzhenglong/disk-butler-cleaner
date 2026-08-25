# C 盘安心清理

[English](README.md) | [简体中文](README.zh-CN.md)

一款使用 **.NET 10** 和 **WPF** 开发的 Windows 原生 C 盘清理工具。它不通过模糊的文件名猜测垃圾，而是使用可解释、可审查的路径白名单；扫描完成后会列出所有支持的项目，并且把影响较大的缓存保留为手动勾选。

所有扫描和清理都只在本机运行，不会上传扫描结果、文件路径或使用数据。

## 软件截图

### 扫描概览与安全勾选

![安全勾选和浏览器细分缓存](docs/images/overview.png)

### 开发工具缓存细分

![NuGet、Gradle、Maven 和 Go 等开发缓存的独立选项](docs/images/development-caches.png)

### 独立的 Windows 系统清理

![Windows 临时目录和更新下载缓存的独立确认窗口](docs/images/system-cleanup.png)

截图中的容量来自一台测试电脑，不同电脑的结果会有差异。软件支持简体中文和英文，默认跟随 Windows 显示语言，也可以从标题栏的语言菜单切换。

## 主要特点

- **42 条可解释的清理规则**，每一条都有明确、可查看的目标路径。
- **安全勾选**只选择低影响的临时文件和可自动重建的缓存。
- 软件包仓库、依赖缓存、IDE 索引、模型和测试运行时等项目由用户**手动勾选**。
- 每个项目都能查看用途、清理影响、实际路径和扫描容量。
- 浏览器、NuGet、Gradle、Cargo 和显卡着色器缓存支持更细粒度的选择。
- `C:\Windows\Temp` 和 Windows 更新下载缓存放在独立的系统清理流程中。
- 提供**自包含便携包**，目标电脑不需要另行安装 .NET。

## 安全设计

本项目有意采用保守策略：

1. 界面只向后端提交规则 ID，不接受任意文件路径。
2. 正式删除前，后端会重新解析并校验每一条规则。
3. 普通清理只接受 C 盘上的目标。
4. 不跟随或删除目录联接、符号链接及其他重解析点。
5. 白名单根目录会被保留，只删除其中的内容。
6. 被占用、受保护或无权访问的文件会跳过并计入结果。
7. Windows 系统清理与普通的“清理所选”完全分开，并且需要 UAC 授权。
8. 检测到 Windows 等待重启时，不清理更新下载缓存。

> **重要提示：**普通清理会永久删除所选缓存内容，不会移入回收站。确认前请检查所选项目及其路径。

## 支持的分类

### 系统与软件残留

- 用户临时文件
- 崩溃转储与 Windows 错误报告
- 安装程序临时文件
- OneDrive 诊断日志
- 用户诊断记录

### 应用与浏览器缓存

- Microsoft Edge、Google Chrome、360 浏览器、CentBrowser 和夸克浏览器
- Visual Studio Code、Visual Studio 和 JetBrains IDE
- Discord、Slack、Steam 和 Epic Games Launcher
- Adobe 媒体缓存
- DirectX、NVIDIA 和 AMD 着色器缓存

不会扫描浏览器账号数据、密码、历史记录、书签、下载文件和聊天记录。

### 开发工具缓存

- npm、Yarn、pnpm、pip 和 uv
- NuGet HTTP 下载缓存
- NuGet 全局包目录
- NuGet 临时缓存和插件缓存
- Gradle 依赖与 Gradle Wrapper 发行包
- Maven、Composer、Go、Cargo 和 Android 工具缓存

NuGet 被有意拆成多个独立选项：

- **NuGet 下载缓存**属于低影响安全选项。已经还原过的项目仍可使用，将来缺少的包可能会重新下载。
- **NuGet 全局包**只允许手动勾选。清理它可以释放大量空间，但项目下次编译前必须重新还原所需的软件包。

### 大型可下载缓存

- Hugging Face Hub 模型
- ModelScope Hub 模型
- PyTorch Hub 数据
- Playwright 浏览器
- Cypress 运行时

这些项目可能很大，也可能用于离线工作，因此从不加入安全勾选。

## 下载与使用

1. 打开 [最新发行版](https://github.com/xiongzhenglong/disk-butler-cleaner/releases/latest)。
2. 下载 Windows x64 的 ZIP 压缩包。
3. 将 ZIP 完整解压到普通的可写目录。
4. 运行 `DiskButler.Cleaner.exe`。
5. 如需切换语言，使用右上角语言菜单；修改后软件会自动重启。
6. 等待本地扫描完成。
7. 使用“安全勾选”，或手动选择具体项目。
8. 单击项目可以查看实际路径与清理影响。
9. 单击“清理所选”，检查确认窗口后再决定是否执行。

便携包适用于 **Windows 10/11 x64**，并且已经包含所需的 .NET 桌面运行时。

当前程序没有数字签名，Windows 可能提示发布者未知。若要大范围分发，建议购买可信的代码签名证书。

## Windows 系统清理

系统清理与普通清理相互独立，可处理：

- `C:\Windows\Temp`
- `C:\Windows\SoftwareDistribution\Download`

只有用户主动打开并确认系统清理时，软件才会请求管理员权限。如果 Windows 正在等待重启，则不会清理更新下载缓存。

## 从源码构建

环境要求：

- Windows 10 或 Windows 11
- .NET 10 SDK

构建并运行：

```powershell
dotnet build DiskButler.Cleaner.slnx
dotnet run --project DiskButler.Cleaner.csproj
```

创建自包含的 Windows x64 单文件版本：

```powershell
dotnet publish DiskButler.Cleaner.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
```

## 项目结构

- `Services/CleanupRuleCatalog.cs` — 42 条清理白名单规则。
- `Services/CleanupService.cs` — 扫描、安全默认项、校验和普通清理。
- `Services/SafeFileSystem.cs` — 重解析点保护、容量统计和容错删除。
- `Services/SystemCleanupService.cs` — UAC 工作进程、系统清理和 Windows 更新保护。
- `Services/LocalizationService.cs` — 语言选择、设置保存和本地化资源读取。
- `Resources/Strings*.resx` — 英文与简体中文界面文案。
- `ViewModels/MainViewModel.cs` — 应用状态与命令。
- `ViewModels/CleanupGroupViewModel.cs` — 分组选择与汇总状态。
- `MainWindow.xaml` — WPF 主界面。
- `Themes/Office2019.xaml` — 配色与控件样式。

## 已知限制

- 只扫描 C 盘上的默认缓存位置。
- 有意忽略其他磁盘上的自定义缓存位置。
- 正在被占用的文件可能无法删除。
- 不修改注册表、不清空事件日志、不卸载软件，也不会删除任意“超大文件”。
- 手动清理软件包、模型和运行时缓存后，恢复它们可能需要网络连接。

## 隐私

所有扫描与清理操作均在本机完成。软件不包含分析统计、广告、账号系统、云同步或遥测上传。
