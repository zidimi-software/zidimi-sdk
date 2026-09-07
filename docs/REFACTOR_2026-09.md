# 2026-09 UI Toolkit Refactor

## Priority order implemented

### P0
- Moved notification-area native integration from `Zidimi.UI.Wpf` into `Zidimi.Windows.NotificationArea`.
- Corrected `Themes/Generic.xaml` documentation references.
- Added the missing architecture validation script under `scripts/`.
- Replaced the old GitHub workflow with a single Windows CI workflow.

### P1
- Added `INotificationAreaService` / `NotificationAreaService` with owned HICON handles, callback decoding, TaskbarCreated handling and NIM_SETFOCUS support.
- Added `FileSystemBrowserUiHelpers` to remove repeated WPF tree/clipboard/error code between browser presentations.
- Added cancellation to `FileSystemTreeItem` child loading so refresh/disposal cancels in-flight work.
- Added `CarouselTransitionEngine` to isolate animation state from the public carousel control.
- Added `FileSystemBrowserController` to own root hierarchy, refresh generations, navigation and disposal for both browser dialogs.
- Fixed repeated template event subscriptions in charts, clocks and `ZidimiInfoBar`.
- Centralized animation timing/easing tokens in `ZidimiAnimationTiming`.

### P2
- Hardened `ProcessRunner` output draining and `ShellNetworkProvider` discovery timeout behavior.
- Expanded `ZidimiImageView` into an image toolkit with Gaussian/Box blur, brightness, contrast, saturation, grayscale, sepia, tint, shadow, hover zoom and cancellable asynchronous processing.
- Normalized corner radii against actual rendered dimensions.
- Added finite/range coercion to Gauge and chart numeric properties; non-finite chart samples are ignored safely.
- Added public-control API inventory and a neutral API showcase Gallery page.
- Added reusable `GalleryCodeExample` preview/code overlay with copy action.
- Added Gallery documentation and smoke/unit coverage for the new behavior.

## Verification

The execution environment used for this refactor does not contain the .NET 10 SDK or Windows/WPF runtime, so a local `dotnet build/test` could not be executed here. The repository's Windows CI is the authoritative compilation/test gate and now runs architecture validation, restore, Release build and the complete test suite.

## Verification notes

The refactor intentionally leaves `src/Zidimi.HtmlRender` and `tests/Zidimi.HtmlRender.Tests` untouched. All other source/test projects were included in the structural hardening pass.
