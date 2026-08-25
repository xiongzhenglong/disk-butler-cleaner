# C 盘安心清理（.NET 10 / WPF）

一个专注于 Windows C 盘安全清理的原生桌面应用。界面采用清理软件常见的顶部导航、扫描摘要、分组卡片和图标网格，并保留简洁的青绿色视觉风格。

## 当前功能

- 可解释白名单扫描：固定列出 42 类有明确扫描路径和清理后果的内容；
- 四组结果：系统与软件残留、软件与浏览器缓存、开发工具缓存、大型下载缓存；
- 安全勾选：只选择低影响项目；开发依赖、索引、模型和测试运行时必须手动勾选；
- 完整清单：当前为 0 的分类显示“未发现”，不会从界面消失；
- 路径透明：点击项目可查看说明、影响和实际目录；
- 普通清理：执行前按规则 ID 重新生成白名单路径，并保留目录根节点；
- 系统清理：独立入口、独立确认、UAC 授权后处理 `C:\Windows\Temp` 和 Windows 更新下载缓存；
- 更新保护：检测到待重启更新时自动跳过更新下载缓存；
- 重解析点保护：不跟随也不删除符号链接和目录联接；
- 占用保护：正在使用或无权限的文件自动跳过并计数。

普通“一键清理”和 Windows 系统清理是两个隔离的操作，系统目录不会被普通清理按钮处理。

## 可解释白名单

当前普通清理包含：

1. 系统与软件残留：用户 Temp、崩溃报告、安装器临时文件、OneDrive 日志、用户诊断记录；
2. 软件与浏览器缓存：Edge、Chrome、360、CentBrowser、夸克可分别勾选；VS Code、Discord、Slack、Steam、Epic、Adobe、Visual Studio、JetBrains，以及 DirectX/NVIDIA/AMD 着色器缓存；
3. 开发工具缓存：npm、Yarn、pnpm、pip、uv、Maven、Composer、Go、Android；NuGet 按下载缓存/全局包/临时缓存拆分，Gradle 按依赖/Wrapper 拆分，Cargo 按 Registry/Git 拆分；
4. 大型下载缓存：Hugging Face、ModelScope、PyTorch Hub、Playwright、Cypress。

不扫描普通下载目录、回收站、聊天记录、浏览器账号/密码/历史记录、项目源码或仅凭目录名称推测出的内容。模型与依赖只扫描工具约定的默认缓存位置，并作为谨慎项支持手动勾选。

## 构建与运行

环境要求：Windows 10/11、.NET SDK 10。

```powershell
dotnet build
dotnet run
```

Release 构建：

```powershell
dotnet build -c Release
```

## 代码结构

- `Services/CleanupRuleCatalog.cs`：42 类普通清理白名单；
- `Services/CleanupService.cs`：扫描、默认选择与普通清理；
- `Services/SafeFileSystem.cs`：不跟随链接的目录计量和容错删除；
- `Services/SystemCleanupService.cs`：系统级分析、UAC 子进程和更新服务保护；
- `ViewModels/MainViewModel.cs`：窗口状态与命令；
- `ViewModels/CleanupGroupViewModel.cs`：分组选择和统计；
- `Themes/Office2019.xaml`：颜色令牌与控件样式；
- `MainWindow.xaml`：顶部导航、扫描摘要和分组图标网格。

## 安全原则

前端不会向清理后端传递任意待删路径。执行时，后端根据规则 ID 重新生成允许路径，并与扫描时展示的路径做交集；普通规则只允许 C 盘目标。系统清理再次验证两个系统目录的精确完整路径，并在更新服务操作中使用 `finally` 保证服务被重新启动。

普通文件清理是永久删除，不经过回收站，因此执行前会再次确认。安全勾选与手动勾选分开：可能要求重新下载或重新索引的内容不会被安全勾选。
