# Migration from the original Zidimi foundation

The refactor intentionally introduces breaking names and boundaries so future products consume stable capabilities instead of implementation details.

| Old API / location | New API / location |
| --- | --- |
| `MemoryOptimizer` | `Zidimi.Windows.Memory.IMemoryService` / `MemoryService` |
| `InstalledAppScanner` | `Zidimi.Windows.InstalledApplications.IInstalledApplicationProvider` / `InstalledApplicationProvider` |
| `InstalledAppInfo` | `InstalledApplication` |
| `AppType` | `InstalledApplicationType` |
| `DiskDriveAnalyzer` | `Zidimi.Windows.Shell.IDriveInfoProvider` / `Zidimi.Windows.Shell.WindowsDriveInfoProvider` |
| `SafeDirectoryScanner` | `Zidimi.Core.FileSystem.ISafeFileSystemEnumerator` / `SafeFileSystemEnumerator` |
| `RecycleBinManager` | `Zidimi.Windows.Shell.RecycleBin.IRecycleBinService` / `RecycleBinService` |
| old static Registry helper | `Zidimi.Windows.Registry.IRegistryService` / `RegistryService` |
| `PrivilegeManager` | `Zidimi.Windows.Security.IPrivilegeService` / `PrivilegeService` |
| `SystemHardwareProvider` | `Zidimi.Windows.SystemInformation.ISystemHardwareInfoProvider` / `SystemHardwareInfoProvider` |
| `SystemFolderBrowser` | `Zidimi.Windows.Shell.IShellFolderPicker` / `ShellFolderPicker` |
| `ProcessHelper` | `Zidimi.Core.Helpers.ProcessRunner` |
| `User32` direct calls | `Zidimi.Windows.Windowing.WindowApi`, `WindowAccentApi` or high-level input hooks |
| `Dwmapi` | `Zidimi.Windows.Windowing.WindowCompositionApi` |
| `Gdi32` | `Zidimi.Windows.Graphics.GdiApi` |
| `IpHlpApi` | `Zidimi.Windows.Networking.INetworkTableProvider` / `NetworkTableProvider` |
| `Kernel32` / `Psapi` memory calls | `Zidimi.Windows.Memory.IMemoryService` / `MemoryService` |
| `Advapi32` privilege calls | `Zidimi.Windows.Security.IPrivilegeService` / `PrivilegeService` |
| `Shell32` folder/recycle-bin/icon calls | public services under `Zidimi.Windows.Shell` |
| raw P/Invoke/native layouts | internal capability-based types under `Zidimi.Windows/Interop` |
| `KBDLLHOOKSTRUCT` | internal `NativeKeyboardHookData` |
| `MSLLHOOKSTRUCT` | internal `NativeMouseHookData` |
| `TOKEN_PRIVILEGES`-style names | internal `NativeTokenPrivileges`, `NativeLuid`, etc. |
| `RECT`-style names | internal `NativeRect`, `NativePoint`, etc. |
| `ModifierKeys` hook model | `GlobalKeyModifiers` |
| `FileFolderItem` | `FileSystemTreeItem` |
| `FileFolderItemType` | `FileSystemItemType` |
| separate `Zidimi.UI.Wpf.Shell` assembly | merged into `Zidimi.UI.Wpf` while retaining `Zidimi.UI.Wpf.Shell.Browsers` namespace |
| per-control resource merges | `Themes/Generic.xaml` |
| `ThemeAndDialogServices.cs` | `Services/Themes/*` and `Services/Dialogs/*` |

## Boundary changes

The former `Zidimi.Windows.Interop` + `Zidimi.Platform.Windows` split has been replaced by a single product-facing `Zidimi.Windows` project:

```text
Zidimi.Windows/
  <public feature folders>/
  Interop/              # internal only
```

This matches the intended usage: products reference one Windows API project, while native details remain encapsulated inside that assembly.

The drive data contract and Windows-backed `DriveInfo` implementation now live in `Zidimi.Windows.Shell`; `Zidimi.Windows` is intentionally independent of `Zidimi.Core`. General managed filesystem enumeration remains in Core because it is platform-neutral.

## Important behavior changes

- `ProcessRunner` preserves user cancellation as `OperationCanceledException`; only an actual timeout becomes `TimeoutException`.
- Installed-application discovery uses logical Registry paths with `RegistryView` and no physical `WOW6432Node` path.
- Registry JSON backup preserves registry value kinds and binary/multi-string data.
- Shared filesystem enumeration does not traverse reparse points unless explicitly enabled.
- WPF UI now includes the Shell browser for simpler product integration, so `Zidimi.UI.Wpf` references the public `Zidimi.Windows` API surface.
- Raw Win32 structs/constants are not public SDK surface.
- WPF localization supports a real `en-US` fallback and optional extension assemblies.
- Product-specific features remain in their owning product instead of being promoted into Core prematurely.
- Custom controls previously in flat `Zidimi.UI.Wpf.Controls` now live under `Zidimi.UI.Wpf.Controls.<ControlType>` (e.g. `Zidimi.UI.Wpf.Controls.Button`, `Zidimi.UI.Wpf.Controls.TextBox`).
- In XAML, all controls and converters are now accessible via `xmlns:zidimi="CLR namespaces from `Zidimi.UI.Wpf`"` through registered `XmlnsDefinition` attributes.
