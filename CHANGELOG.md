# Changelog

## Unreleased — SDK ergonomics

### Architecture

- Refactored all custom controls from flat `Zidimi.UI.Wpf.Controls` into category sub-namespaces (`Zidimi.UI.Wpf.Controls.<ControlType>`).
- Added `ZidimiCodeBlock` custom control under `Zidimi.UI.Wpf.Controls.CodeBlock` with built-in multi-language syntax highlighting, synchronized line numbers, header with title/language badge, and one-click copy with feedback.
- Registered `[assembly: XmlnsDefinition("CLR namespaces from `Zidimi.UI.Wpf`", ...)]` mapping control namespaces (including `Zidimi.UI.Wpf.Controls.CodeBlock`), converters, and animations for unified XAML consumption.
- Merged the former `Zidimi.UI.Wpf.Shell` project into `Zidimi.UI.Wpf` so desktop products need one WPF UI reference.
- Kept `Zidimi.UI.Wpf.Shell.Browsers` namespaces for discoverability and migration friendliness.
- Folded Shell localization and browser styles into the main WPF resource pipeline.
- Added `scripts/validate-architecture.ps1` and made CI enforce the documented architecture boundaries.

## Unreleased — runtime hardening

### Architecture

- Moved notification-area native integration behind `INotificationAreaService` in `Zidimi.Windows`, including owned HICON handles and TaskbarCreated/NIM_SETFOCUS handling.
- Added cancellation-aware filesystem tree loading, shared browser UI helpers, and isolated carousel transition behavior.
- Strengthened architecture validation so Core/UI native API leakage and Windows Interop placement are enforced in CI.
- Hardened process output draining and network discovery timeout behavior.

### Reliability

- Hardened modal, password, pagination, number-box, carousel, breadcrumb and OTP control state/lifecycle behavior.
- Fixed Shell browser navigation, multi-selection path semantics, stale async refreshes, file-only folder expansion, tri-state selection and clipboard failures.
- Hardened low-level input hooks, XButton handling, callback exception containment and hook lifecycle synchronization.
- Added IP Helper buffer retries, recursive typed Registry backups, explicit memory API failures and multi-socket physical-core aggregation.
- Serialized settings persistence, made logger shutdown deterministic, fixed byte parsing/formatting edge cases, completed quick-hash reads and added filesystem reparse-point cycle protection.
- Removed Gallery live/demo refresh races and replaced fake/truncated application pagination with real numeric filtering and paging.

### Tests

- Added Windows, WPF/Shell and Gallery test projects alongside expanded Core tests.
- Added WPF resource/control smoke coverage and Gallery page layout smoke coverage for Windows CI.
- CI now runs the complete solution test set after the Release build.

## 1.0.0-foundation-refactor — 2026-09-04

### Architecture

- Upgraded foundation targets to .NET 10.
- Added centralized build and package configuration.
- Consolidated the former Windows interop/platform split into one `Zidimi.Windows` API project.
- Moved raw Win32 declarations into internal `Zidimi.Windows/Interop` folders.
- Kept Shell browser UI inside `Zidimi.UI.Wpf`; no separate Shell assembly is required.
- Kept `Zidimi.Core` independent from Windows-specific APIs.
- Added an explicit admission rule: genuinely cross-product, platform-neutral behavior goes to Core; product-specific behavior stays in the owning product.

### Core

- Moved safe filesystem enumeration into `Zidimi.Core.FileSystem` for cross-product reuse.
- Moved the drive information contract and Windows-backed implementation to `Zidimi.Windows.Shell`, keeping `Zidimi.Windows` independent from `Zidimi.Core`.
- Split major public types into discoverable files.
- Fixed subdirectory boundary checks.
- Corrected process cancellation versus timeout semantics.
- Added real language fallback behavior.
- Cleaned logger disposal and recoverable storage error handling.

### Windows API

- Replaced broad static system helpers with caller-facing interfaces/services.
- Removed redundant `Windows` prefixes inside the `Zidimi.Windows.*` namespaces (`MemoryService`, `RegistryService`, `ShellFolderPicker`, etc.).
- Reorganized native APIs by capability, aligned `Interop/<Domain>` folders with `Zidimi.Windows.Interop.<Domain>` namespaces, and kept interop types internal.
- Standardized native struct/enum/delegate names with `Native*` (`NativeKeyboardHookData`, `NativeTokenPrivileges`, `NativeTcpConnectionRow`, etc.) and moved shared native layouts such as `NativePoint` into `Interop/Common`.
- Reintroduced the useful surface from the old public native classes through managed facades: `WindowApi`, `WindowCompositionApi`, `WindowAccentApi`, `GdiApi` and `NetworkTableProvider`, while keeping raw P/Invoke internal.
- Added safe native Shell icon handle ownership.
- Corrected 32/64-bit installed-application Registry scanning.
- Added typed Registry operation/read results and typed JSON backup.

### WPF

- Added single `Zidimi.xaml` resource entry point.
- Added WPF localization service and base/Shell resource dictionaries.
- Integrated Shell browser and Shell icon UI into the main `Zidimi.UI.Wpf` assembly.
- Renamed browser tree models and reduced duplicated browser operations.
- Split reusable converter types into individual files.

### Documentation and engineering

- Rewrote architecture/getting-started/migration documentation to match the final project boundaries.
- Added architecture validation and CI build workflow.
- Added Core tests for safe filesystem enumeration in addition to existing result/format/path coverage.
