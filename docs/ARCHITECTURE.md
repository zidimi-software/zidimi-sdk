# Zidimi SDK Architecture

## Goal

The SDK is the shared technical foundation for the Zidimi ecosystem. Its purpose is not to absorb every reusable-looking class. It should make common capabilities easy to reuse while keeping Windows integration and product-specific behavior in the correct ownership boundary.

## The three placement rules

Apply these in order:

1. **Windows/API rule** — if a capability directly wraps or depends on Windows API behavior, place it in `Zidimi.Windows`.
2. **Shared Core rule** — if a platform-neutral capability is genuinely reused by multiple Zidimi products, place it in `Zidimi.Core`.
3. **Product ownership rule** — if the capability expresses one product's domain, policy or workflow, keep it in that product even if it could theoretically be reused later.

This precedence prevents a Windows-specific feature from being moved into Core merely because several products may call it.

## `Zidimi.Core`

`Zidimi.Core` owns reusable, platform-neutral ecosystem behavior.

Current areas:

```text
Commands/
Common/
FileSystem/
Formatting/
Helpers/
Localization/
Logging/
Mvvm/
Settings/
```

Good Core candidates:

- `Result` / `Result<T>`
- MVVM base classes and commands
- settings and logging
- localization primitives
- byte/time formatting
- generic path/process/hash helpers
- safe filesystem traversal
- drive-space discovery based on managed `System.IO`

Core admission checklist:

- Is it already useful to at least two products?
- Can it be described without naming Cleaner, Uninstaller, Firewall, Optimizer, Browser Cleaner, etc.?
- Does it avoid Win32/PInvoke, Registry, WMI, Shell, Windows privileges and other Windows-only APIs?
- Can the feature be consumed without importing product policy?

If any answer is no, it probably does not belong in Core.

## `Zidimi.Windows`

`Zidimi.Windows` is the **single Windows API project** referenced by other Zidimi projects.

Public feature areas describe what callers need:

```text
Graphics/
InstalledApplications/
Input/
Memory/
Networking/
Registry/
Security/
Shell/
NotificationArea/
SystemInformation/
Windowing/
```

Examples:

```text
IMemoryService               -> MemoryService
IRegistryService             -> RegistryService
IPrivilegeService            -> PrivilegeService
IShellFolderPicker           -> ShellFolderPicker
IShellIconProvider           -> ShellIconProvider
INotificationAreaService     -> NotificationAreaService
IInstalledApplicationProvider -> InstalledApplicationProvider
ISystemHardwareInfoProvider  -> SystemHardwareInfoProvider
INetworkTableProvider        -> NetworkTableProvider
WindowApi / WindowCompositionApi / WindowAccentApi
GdiApi
```

Because the assembly/namespace already says `Zidimi.Windows`, public type names do not repeat the `Windows` prefix unless that word is semantically part of the Windows API itself.

### Internal Interop

Raw native declarations are implementation details inside the same project:

```text
Zidimi.Windows/
└── Interop/
    ├── Common/
    ├── Graphics/
    ├── Input/
    ├── Memory/
    ├── Networking/
    ├── Processes/
    ├── Security/
    ├── Shell/
    └── Windowing/
```

Rules:

1. P/Invoke and `[StructLayout]` live only under `Interop/`.
2. Interop types are `internal`.
3. Native structs use explicit .NET-style names such as `NativeRect`, `NativeKeyboardHookData`, `NativeTokenPrivileges` and `NativeTcpConnectionRow`.
4. Product code never references raw native structs or P/Invoke classes.
5. Native-handle ownership must be explicit; use `SafeHandle`-style wrappers when a public operation returns an owned handle.
6. A new Windows capability adds its native declaration under `Interop`, then exposes a caller-friendly public service/model in the nearest public feature folder. Thin stateless OS facades may be static (`WindowApi`, `GdiApi`); replaceable behavior should prefer an interface/service (`IMemoryService`, `INetworkTableProvider`).

Keeping Interop in the same assembly removes an unnecessary project reference while still preserving encapsulation.

## Product projects

Product-specific features stay with the product.

Examples:

```text
Zidimi.Cleaner/
  CleanupRules/
  BrowserCache/
  CleanupPlans/

Zidimi.Uninstaller/
  LeftoverAnalysis/
  ForcedUninstall/
  RemovalScoring/

Zidimi.Firewall/
  Policy/
  RuleEvaluation/
  FilteringWorkflows/
```

A low-level Windows API wrapper used by these features belongs in `Zidimi.Windows`. The business decision made with that API belongs in the product.

For example:

```text
WFP/native API binding                 -> Zidimi.Windows
"Block this app because of Zidimi Firewall policy" -> Zidimi.Firewall
```

Do not move a product feature to Core simply to avoid duplication before real cross-product reuse exists.

## `Zidimi.UI.Wpf`

The single reusable WPF UI project for Zidimi desktop products. Because WPF itself is Windows-only, this project may reference both `Zidimi.Core` and `Zidimi.Windows`.

It owns:

- reusable controls organized into category sub-namespaces (`Zidimi.UI.Wpf.Controls.<ControlType>`)
- themes and icon resources
- converters
- general dialogs
- WPF localization orchestration
- Shell-backed file/folder browser UI under `Shell/`
- WPF conversion of Shell icon handles
- WPF notification-area presentation backed by `Zidimi.Windows.NotificationArea`
- unified XML namespace CLR namespaces from `Zidimi.UI.Wpf` (prefix `zidimi`) registered via `XmlnsDefinition`

The public browser namespace remains `Zidimi.UI.Wpf.Shell.Browsers` so the capability stays discoverable without requiring a separate assembly. Native Shell calls and handle ownership remain in `Zidimi.Windows`; the UI project only adapts those public Windows services to WPF. Browser navigation uses a shared controller/session plus WPF-only presentation helpers so standalone and modal browser surfaces do not duplicate filesystem workflow logic.

`Themes/Generic.xaml` merges all control dictionaries, while CLR namespaces from `Zidimi.UI.Wpf` provides single-URI XAML access to all controls.

## Dependency policy

Allowed direct project dependencies:

```text
UI.Wpf          -> Core + Windows
Gallery         -> Core + Windows + UI.Wpf
```

Intentionally independent:

```text
Core            -X-> Windows / WPF / product projects
Windows         -X-> Core / UI / product projects
Product A       -X-> Product B
```

`scripts/validate-architecture.ps1` checks the machine-enforceable parts of these boundaries.

## Error policy

Do not hide meaningful Windows failures behind only `false` or `null`.

Use structured results when the caller needs native context, for example:

- `MemoryTrimResult`
- `RegistryOperationResult`
- `RegistryReadResult<T>`
- `PrivilegeOperationResult`
- `RecycleBinResult`

Best-effort UI decoration such as an icon may return `null`, but it must correctly release native resources and must not break navigation.

## Filesystem policy

Shared traversal belongs in Core because it is platform-neutral and reused by multiple products.

Products should prefer `ISafeFileSystemEnumerator` instead of ad-hoc recursive `Directory.GetFiles` logic.

Defaults:

- streaming enumeration
- cancellation support
- reparse points not followed
- recoverable access errors reported without aborting the entire scan
- optional depth, hidden/system filtering and progress

Product-specific scan rules remain in the product and consume the Core enumerator.

## Registry policy

Registry behavior is Windows-specific and therefore belongs in `Zidimi.Windows.Registry`.

Use logical registry paths plus `RegistryView.Registry32` / `RegistryView.Registry64`. Do not hard-code physical `WOW6432Node` paths.

Backups preserve registry value kinds and typed data (`REG_BINARY`, `REG_MULTI_SZ`, DWORD, QWORD and string kinds).

## Composition root

Construct shared/Windows/UI services in `App.xaml.cs` or a DI container and inject them into consumers. View models should not instantiate Registry, memory, hardware or other system implementations themselves.

## Adding a capability

Before adding a class, answer this decision tree:

```text
Does it directly use Windows-only API behavior?
  yes -> Zidimi.Windows
  no  -> Is it genuinely shared across multiple Zidimi products?
           yes -> Zidimi.Core
           no  -> owning product
```

For a new Windows capability:

1. Add only required P/Invoke/native structs under `Zidimi.Windows/Interop/<Capability>/`.
2. Keep all interop types internal and use `Native*` naming for layout structs.
3. Add public models/results under `Zidimi.Windows/<Capability>/`.
4. Expose a small interface/service when callers need replaceability/testability.
5. Keep product policy outside the Windows service.
6. Add tests for platform-neutral policy and deterministic logic where practical.
7. Update docs after the public API settles.
