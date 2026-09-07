# AGENTS.md

Guidance for ZCode agents working in this repository. `README.md` and `docs/ARCHITECTURE.md` are the authoritative references — read them before touching project boundaries.

## What this is

.NET 10 SDK (foundation libraries) for the Zidimi Windows product ecosystem. Solution file is `Zidimi.slnx` (XML-based), not `.sln`.

| Project | Target | Purpose |
| --- | --- | --- |
| `src/Zidimi.Core` | `net10.0` | Platform-neutral building blocks (commands, filesystem, localization, logging, settings) |
| `src/Zidimi.Windows` | `net10.0-windows` | Windows API wrappers; all P/Invoke lives internal under `Zidimi.Windows/Interop` |
| `src/Zidimi.HtmlRender` | `net10.0-windows` | HTML rendering (HtmlKit-based); not yet documented in README |
| `src/Zidimi.UI.Wpf` | `net10.0-windows` | Reusable WPF control library, themes, dialogs, localization |
| `samples/Zidimi.Gallery` | `net10.0-windows` | Component showcase sample, not shipped |
| `tests/*` | mirrors src | xunit.v3 |

Dependency direction (enforced): `Core` ← nothing; `Windows` ← nothing (must not depend on Core); `UI.Wpf` → Core + Windows; Gallery → all three.

## Commands

```powershell
dotnet restore Zidimi.slnx
dotnet build Zidimi.slnx -c Release --no-restore
dotnet test Zidimi.slnx -c Release --no-build
pwsh ./scripts/validate-architecture.ps1   # architecture rules; part of CI, run before committing
```

CI (`.github/workflows/ci.yml`) runs on `windows-latest` with .NET 10: architecture validation → build → test.

Single project: `dotnet test tests/Zidimi.UI.Wpf.Tests -c Release --no-build` etc. WPF/runtime tests require Windows.

## Architecture rules (validated by script, will fail CI)

- `Zidimi.Core` must not reference `System.Windows.*` (except `System.Windows.Input`), `System.Management`, `Microsoft.Win32.Registry`, `DllImport`/`LibraryImport`, or native dll names.
- Raw P/Invoke, native structs, and native constants live **only** in `Zidimi.Windows/Interop` and stay `internal`. Consumers use public services/models from `Zidimi.Windows`.
- Do not promote a feature into Core until it is genuinely shared by multiple Zidimi products.

## Conventions

- C# 14, nullable enabled, file-scoped namespaces, one public primary type per file. `.editorconfig` enforces CRLF, 4-space indent for cs/xaml, 2-space for md/json/csproj.
- Package versions are centrally managed in `Directory.Build.props` / `Directory.Packages.props` — do not add `Version=` to csproj files.
- System operations return structured results when native failure details matter; filesystem scans are streaming, cancellation-aware, and do not follow reparse points by default.
- Registry code uses logical paths + `RegistryView`, never hard-coded `WOW6432Node`.
- User-facing library text is resource-backed; `en-US` is the fallback culture.
- Dependency construction belongs in the app composition root, not view models.

## WPF UI conventions

- Each control lives in its own folder `src/Zidimi.UI.Wpf/Controls/<Name>/` with `Zidimi<Name>.xaml` (style/template in a ResourceDictionary) + `.xaml.cs` (control class, `DefaultStyleKeyProperty.OverrideMetadata` in static ctor).
- Themes: `Themes/Dark.xaml` / `Themes/Light.xaml` define color/brush resources; `Themes/Generic.xaml` merges all control dictionaries. New controls must be registered in `Themes/Generic.xaml`.
- Controls reference theme resources via `DynamicResource` (e.g. `SurfaceBrush`, `TextPrimaryBrush`, `AccentBrush`, `DangerBrush`) — never hard-coded colors.
- Template parts follow WPF naming: `PART_ContentHost`, `PART_ClearButton`, etc.; wire/unwire in `OnApplyTemplate`.
- Consuming apps merge exactly two dictionaries: theme (`Dark.xaml` or `Light.xaml`) + `Generic.xaml` (pack URIs in README).

## Gotchas

- Building on non-Windows requires `EnableWindowsTargeting` (already set in `Directory.Build.props`), but WPF tests and the Gallery only run on Windows.
- `GenerateDocumentationFile` is on with `CS1591` suppressed; keep XML doc comments valid (watch for misplaced `///` blocks).
- `docs/ARCHITECTURE_REVIEW.md` and `docs/REFACTOR_2026-09.md` capture recent refactor decisions; `docs/MIGRATION.md` maps old→new APIs. Check them before "modernizing" older APIs.
