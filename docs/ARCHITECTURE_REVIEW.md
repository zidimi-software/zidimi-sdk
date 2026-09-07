# Architecture Review — 2026-09-04

## Result

The repository already has a strong foundation: platform-neutral code is separated from Windows API integration, raw Win32 declarations are internal, WPF has a single design-system project, tests are split by area, package versions are centralized, and the Gallery works as a reference consumer.

The main usability problem was the extra `Zidimi.UI.Wpf.Shell` assembly. For a Windows-only WPF ecosystem, requiring a second UI project and a second resource dictionary for the file/folder browser created more integration work than value. It has therefore been merged into `Zidimi.UI.Wpf` under the `Shell/` capability folder. The existing public namespace `Zidimi.UI.Wpf.Shell.Browsers` is retained to reduce migration cost.

## Recommended repository shape

```text
src/
  Zidimi.Core/           # shared, platform-neutral behavior
  Zidimi.Windows/        # Windows-facing services + internal Interop
  Zidimi.UI.Wpf/         # all reusable WPF UI, including Shell browser UI
    Controls/
    Converters/
    Localization/
    Services/
    Shell/
      Browsers/
      Icons/
      Localization/
    Themes/

samples/
  Zidimi.Gallery/

tests/
  Zidimi.Core.Tests/
  Zidimi.Windows.Tests/
  Zidimi.UI.Wpf.Tests/
  Zidimi.Gallery.Tests/
```

## What is good

- Dependency direction is simple and mostly acyclic.
- `Zidimi.Windows/Interop` is an implementation detail instead of a public project.
- `Core` is not used as a dumping ground for Windows-specific code.
- Central package/build configuration reduces per-project drift.
- UI resources have one main entry point (`Themes/Generic.xaml`).
- Tests exist for Core, Windows, WPF, and Gallery behavior.
- Public Windows operations generally use caller-friendly models/results instead of exposing raw native structs.

## Maintenance priorities after the 2026-09 hardening pass

### Completed — Move notification-area native integration to Windows

`ZidimiNotifyIcon` no longer contains P/Invoke declarations, native structs, HICON creation, Shell_NotifyIcon calls, or User32 message decoding. Those responsibilities now live behind `INotificationAreaService` / `NotificationAreaService` in `Zidimi.Windows`, while the WPF control owns only presentation, commands, popups and routed events. The WPF message sink remains a framework adapter and delegates native message interpretation to the Windows service.

### Completed — Deduplicate the two file/folder browser presentations

`FileSystemBrowserController` and `FileSystemBrowserOperations` remain the shared navigation/state boundary. WPF-only tree traversal, clipboard and error helpers are now centralized in `FileSystemBrowserUiHelpers`, while each dialog keeps only its presentation-specific lifecycle and result behavior. Tree loading now uses cancellation tokens so refresh/disposal can cancel in-flight work instead of only discarding stale results.

### Completed — Split large carousel behavior

`ZidimiCarousel` now delegates transition state, template parts and animation construction to the internal `CarouselTransitionEngine`. The public control remains the stable API while the animation implementation is isolated and testable.

### Completed — Strengthen architecture validation

The PowerShell validator now checks Core/UI native API leakage, Windows Interop placement, and the intended project-reference direction. This closes the gap where a UI P/Invoke file could previously pass validation.

### Completed — Harden shared process/network lifecycles

`ProcessRunner` now drains asynchronous stdout/stderr before returning. `ShellNetworkProvider` no longer lets a timed-out `NetServerEnum` task mutate the result dictionary after the request has already returned.

### P2 — Keep product policy out of the SDK

Cleaner rules, Uninstaller scoring, Firewall policies, Browser Cleaner cleanup rules, and similar product behavior should stay in their product projects. Only reusable primitives and OS adapters belong here.

### P3 — Packaging

If this SDK is later distributed as NuGet packages, consider three packages matching the three source projects: `Zidimi.Core`, `Zidimi.Windows`, and `Zidimi.UI.Wpf`. Avoid re-splitting Shell browser UI unless there is a real independent distribution need.
