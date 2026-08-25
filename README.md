# C Drive Safe Cleaner

[English](README.md) | [简体中文](README.zh-CN.md)

A native Windows C drive cleaner built with **.NET 10** and **WPF**. It uses an explainable path whitelist instead of broad filename guesses, shows every supported category before cleaning, and keeps higher-impact caches opt-in.

The application runs entirely on the local computer. It does not upload scan results, file paths, or usage data.

## Screenshots

### Scan overview and safe selection

![Scan overview showing safe selection and granular browser cache items](docs/images/en/overview.png)

### Granular development-cache controls

![Development cache section with separate NuGet, Gradle, Maven, and Go choices](docs/images/en/development-caches.png)

### Isolated Windows system cleanup

![Separate confirmation window for Windows Temp and Windows Update download cache cleanup](docs/images/en/system-cleanup.png)

The measured sizes in these screenshots come from one test computer and will vary by system. The application supports English and Simplified Chinese, follows the Windows display language by default, and can be switched from the language menu in the title bar.

## Highlights

- **42 explainable cleanup rules** with exact, reviewable target paths.
- **Safe selection** for low-impact temporary files and rebuildable caches.
- **Manual selection** for package stores, dependency caches, IDE indexes, models, and downloaded test runtimes.
- **Per-item details** showing the description, expected impact, actual paths, and measured size.
- **Granular controls** for browsers, NuGet, Gradle, Cargo, and GPU shader caches.
- **Separate Windows cleanup** for `C:\Windows\Temp` and the Windows Update download cache.
- **Portable self-contained build** that does not require a separate .NET installation.

## Safety Model

The cleaner is intentionally conservative:

1. The UI submits rule IDs, not arbitrary paths.
2. The backend resolves every rule again immediately before deletion.
3. Normal cleanup accepts targets on the C drive only.
4. Directory junctions, symbolic links, and other reparse points are never followed or deleted.
5. Whitelist root directories are preserved; only their contents are removed.
6. Locked, protected, or inaccessible files are skipped and reported.
7. Windows system cleanup is isolated from the normal **Clean selected** action and requires UAC approval.
8. The Windows Update cache is skipped when a pending restart is detected.

> **Important:** normal cleanup permanently deletes selected cache contents instead of moving them to the Recycle Bin. Review the selected items and their paths before confirming.

## Cleanup Categories

### System and application leftovers

- User temporary files
- Crash dumps and Windows Error Reporting data
- Installer temporary files
- OneDrive diagnostic logs
- User diagnostic records

### Application and browser caches

- Microsoft Edge, Google Chrome, 360 Browser, CentBrowser, and Quark Browser
- Visual Studio Code, Visual Studio, and JetBrains IDEs
- Discord, Slack, Steam, and Epic Games Launcher
- Adobe media caches
- DirectX, NVIDIA, and AMD shader caches

Browser account data, passwords, history, bookmarks, downloads, and chat records are not included.

### Development caches

- npm, Yarn, pnpm, pip, and uv
- NuGet HTTP download cache
- NuGet global packages
- NuGet temporary and plugin caches
- Gradle dependencies and Gradle Wrapper distributions
- Maven, Composer, Go, Cargo, and Android tool caches

NuGet is deliberately split into separate choices:

- **NuGet download cache** is a low-impact safe selection. Existing restored projects continue to work, while missing packages may be downloaded again later.
- **NuGet global packages** is manual-only. Clearing it can recover substantial disk space, but projects must restore their required packages before the next build.

### Large downloadable caches

- Hugging Face Hub models
- ModelScope Hub models
- PyTorch Hub data
- Playwright browsers
- Cypress runtimes

These items are never included in safe selection because they can be large and may be needed for offline use.

## Download and Run

1. Open the [latest release](https://github.com/xiongzhenglong/disk-butler-cleaner/releases/latest).
2. Download the Windows x64 ZIP archive.
3. Extract the ZIP file to a normal writable folder.
4. Run `DiskButler.Cleaner.exe`.
5. If needed, use the language menu in the upper-right corner. The app restarts after a language change.
6. Wait for the local scan to complete.
7. Use **Safe selection**, or manually select individual categories.
8. Click an item to review its paths and impact.
9. Click **Clean selected**, review the confirmation dialog, and confirm only when satisfied.

The portable package targets **Windows 10/11 x64** and includes the required .NET desktop runtime.

The current build is unsigned. Windows may identify it as coming from an unknown publisher. A trusted code-signing certificate is recommended for broad distribution.

## Windows System Cleanup

The system cleanup section is separate from normal cleanup. It can process:

- `C:\Windows\Temp`
- `C:\Windows\SoftwareDistribution\Download`

The action requests administrator privileges only when the user explicitly opens and confirms system cleanup. If Windows reports a pending restart, the update download cache is not removed.

## Build from Source

Requirements:

- Windows 10 or Windows 11
- .NET 10 SDK

Build and run:

```powershell
dotnet build DiskButler.Cleaner.slnx
dotnet run --project DiskButler.Cleaner.csproj
```

Create a self-contained Windows x64 single-file build:

```powershell
dotnet publish DiskButler.Cleaner.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
```

## Project Structure

- `Services/CleanupRuleCatalog.cs` — the 42-rule cleanup whitelist.
- `Services/CleanupService.cs` — scanning, safe defaults, validation, and normal cleanup.
- `Services/SafeFileSystem.cs` — reparse-point protection, size measurement, and tolerant deletion.
- `Services/SystemCleanupService.cs` — UAC worker, system cleanup, and Windows Update protection.
- `Services/LocalizationService.cs` — language selection, persisted preference, and localized resources.
- `Resources/Strings*.resx` — English and Simplified Chinese interface strings.
- `ViewModels/MainViewModel.cs` — application state and commands.
- `ViewModels/CleanupGroupViewModel.cs` — grouped selection and summary state.
- `MainWindow.xaml` — the main WPF interface.
- `Themes/Office2019.xaml` — colors and control styles.

## Limitations

- Only default cache locations on the C drive are scanned.
- Custom cache locations on other drives are intentionally ignored.
- Files currently in use may remain after cleanup.
- The project does not modify the registry, clear event logs, remove installed applications, or delete arbitrary “large files.”
- Package, model, and runtime caches may require network access to restore after manual cleanup.

## Privacy

All scanning and cleanup operations run locally. The application contains no analytics, advertising, account system, cloud synchronization, or telemetry upload.
