# Getting Started

## 1. Reference the required projects

A normal Zidimi desktop product generally references:

```xml
<ItemGroup>
  <ProjectReference Include="..\src\Zidimi.Core\Zidimi.Core.csproj" />
  <ProjectReference Include="..\src\Zidimi.Windows\Zidimi.Windows.csproj" />
  <ProjectReference Include="..\src\Zidimi.UI.Wpf\Zidimi.UI.Wpf.csproj" />
</ItemGroup>
```

The custom file/folder browser is already included in `Zidimi.UI.Wpf`; there is no additional Shell UI project to reference.

Do not consume `Zidimi.Windows.Interop.*` namespaces directly; they are internal implementation namespaces inside the `Zidimi.Windows` assembly.

## 2. Register WPF resources

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml" />
            <ResourceDictionary Source="pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

The main `Themes/Generic.xaml` dictionary includes all control styles and templates.
In addition, all controls are mapped to the XML namespace CLR namespaces from `Zidimi.UI.Wpf`:

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zidimi="CLR namespaces from `Zidimi.UI.Wpf`">
    <StackPanel Margin="20">
        <zidimi:ZidimiButton Content="Primary Action" />
        <zidimi:ZidimiTextBox Header="Username" Placeholder="Enter name..." />
    </StackPanel>
</Window>
```

In C#, controls reside in `Zidimi.UI.Wpf.Controls.<ControlType>` (e.g. `using Zidimi.UI.Wpf.Controls.Button;`).

## 3. Build the composition root

```csharp
using Zidimi.Core.FileSystem;
using Zidimi.Core.Localization;
using Zidimi.Windows.InstalledApplications;
using Zidimi.Windows.Memory;
using Zidimi.Windows.Registry;
using Zidimi.Windows.SystemInformation;
using Zidimi.Windows.Shell;
using Zidimi.UI.Wpf.Services.Dialogs;
using Zidimi.UI.Wpf.Services.Localization;
using Zidimi.UI.Wpf.Services.Themes;

IMemoryService memory = new MemoryService();
IInstalledApplicationProvider apps = new InstalledApplicationProvider();
IDriveInfoProvider drives = new WindowsDriveInfoProvider();
IRegistryService registry = new RegistryService();
ISafeFileSystemEnumerator files = new SafeFileSystemEnumerator();
ISystemHardwareInfoProvider hardware = new SystemHardwareInfoProvider(memory);

IThemeService themes = new ThemeService();
IDialogService dialogs = new DialogService();
ILanguageService text = new LanguageService();
IWpfLocalizationService wpfText = new WpfLocalizationService();
```

Pass these interfaces into view models/services that need them.

## Core filesystem enumeration

```csharp
ISafeFileSystemEnumerator enumerator = new SafeFileSystemEnumerator();

var options = new SafeFileSystemEnumerationOptions
{
    SearchOption = SearchOption.AllDirectories,
    FollowReparsePoints = false,
    Progress = new Progress<FileSystemEnumerationProgress>(progress =>
    {
        Console.WriteLine($"{progress.FilesDiscovered} files");
    }),
    ErrorHandler = error =>
    {
        Console.WriteLine($"Skipped {error.Path}: {error.Exception.Message}");
    }
};

foreach (var file in enumerator.EnumerateFiles(
    @"C:\Users",
    options,
    CancellationToken.None))
{
    // Product-specific analysis stays in the product.
}
```

## Drive information

```csharp
IDriveInfoProvider drives = new WindowsDriveInfoProvider();

foreach (var drive in drives.GetDrives())
{
    Console.WriteLine($"{drive.DriveName}: {drive.UsedPercentage:0.0}% used");
}
```

## Windows memory API

```csharp
using Zidimi.Windows.Memory;

IMemoryService memory = new MemoryService();

var status = memory.GetStatus();
var trim = memory.TrimCurrentProcessWorkingSet();

if (!trim.Succeeded)
{
    Console.WriteLine($"Windows error {trim.ErrorCode}: {trim.ErrorMessage}");
}
```

## Installed applications

```csharp
using Zidimi.Windows.InstalledApplications;

IInstalledApplicationProvider provider = new InstalledApplicationProvider();
var applications = provider.GetInstalledApplications();
```

The provider handles 32-bit and 64-bit Registry views without hard-coded `WOW6432Node` paths.

## Registry

```csharp
using Microsoft.Win32;
using Zidimi.Windows.Registry;

IRegistryService registry = new RegistryService();

var result = registry.ReadString(
    RegistryHive.CurrentUser,
    @"Software\Zidimi",
    "Language",
    RegistryView.Registry64);

if (result.Succeeded && result.ValueExists)
{
    Console.WriteLine(result.Value);
}
```

Use `BackupKeyToJsonAsync` before destructive product operations that require a rollback artifact.

## Recycle Bin

```csharp
using Zidimi.Windows.Shell.RecycleBin;

IRecycleBinService recycleBin = new RecycleBinService();
var result = recycleBin.MoveToRecycleBin(filePath);
```

## Privileges

```csharp
using Zidimi.Windows.Security;

IPrivilegeService privileges = new PrivilegeService();

if (!privileges.IsAdministrator())
{
    var elevation = privileges.StartElevatedProcess();
}
```

The service does not terminate the current process automatically; application flow remains the product's responsibility.

## Shell folder picker

```csharp
using Zidimi.Windows.Shell;

IShellFolderPicker picker = new ShellFolderPicker();
var selectedPath = picker.Browse(
    title: "Choose a folder",
    initialPath: Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
```

For the Zidimi WPF browser use `BrowseFileFolderDialog` or `BrowseFileFolderModalDialog` from `Zidimi.UI.Wpf.Shell.Browsers`. They ship inside the main `Zidimi.UI.Wpf` assembly.

## Notification area

`ZidimiNotifyIcon` is the WPF presentation layer. It delegates Shell/User32 integration to `INotificationAreaService` in `Zidimi.Windows`; applications normally only need the WPF control:

```xml
<zidimi:ZidimiNotifyIcon
    Icon="{StaticResource AppIcon}"
    TooltipText="Zidimi" />
```

The control exposes commands/routed events for WPF interaction, while native handles and notification-area lifetime remain inside `Zidimi.Windows`. A custom `INotificationAreaService` can be supplied to the control constructor for testing or specialized composition.

## Product-specific code

A product can compose shared/core and Windows capabilities without promoting its own behavior into the SDK.

Example for Cleaner:

```text
Zidimi.Cleaner.CleanupRules
    -> ISafeFileSystemEnumerator (Core)
    -> IRegistryService (Windows, only if required)
```

`CleanupRules` itself remains in `Zidimi.Cleaner` because the rules define Cleaner behavior.

## Theme and UI localization

```csharp
themes.SetTheme(AppTheme.Dark);
wpfText.SetCulture("vi-VN");
```

## ImageView toolkit

`ZidimiImageView` supports safe rounded clipping plus a composable image-effect surface:

- Gaussian and Box blur
- brightness and contrast
- saturation and grayscale
- sepia and tint
- shadow and hover zoom
- arbitrary overlay content via `Content` / `ContentTemplate`

Color/blur processing is cancellable and asynchronous; rounded clipping is normalized against the actual rendered bounds so oversized or negative radii cannot produce invalid geometry.

## CodeBlock component

`ZidimiCodeBlock` renders code snippets with built-in syntax highlighting, synchronized line numbers, a header with title/language badge, and one-click copy to clipboard:

```xml
<zidimi:ZidimiCodeBlock Title="Program.cs"
                        CodeLanguage="csharp"
                        ShowLineNumbers="True"
                        WrapLines="False"
                        Code="using System;&#x0a;&#x0a;Console.WriteLine(&quot;Hello, Zidimi!&quot;);" />
```

Key capabilities:
- **Built-in Syntax Highlighting**: Lightweight tokenizer supporting C#, JSON, XML/HTML/XAML, JavaScript/TypeScript, Python, SQL, Bash/Shell/PowerShell, CSS, and plain text without third-party dependencies.
- **Synchronized Line Numbers**: Pinned line number gutter that stays fixed during horizontal scrolling and scrolls vertically in sync with the code.
- **Isolated Selection**: Selecting or copying code text does not accidentally include line numbers.
- **Copy with Feedback**: Built-in `CopyCommand` and click handler that temporarily transitions the button into a checkmark with "Copied!" status.
- **Customization**: Fully configurable via `Title`, `CodeLanguage`, `WrapLines`, `ShowHeader`, `ShowLineNumbers`, `ShowCopyButton`, `CornerRadius`, `HeaderBackground`, and `LineNumberForeground`.
