# Zidimi SDK

Reusable .NET 10 foundation for the Zidimi Windows product ecosystem.

The repository follows one practical rule: **shared ecosystem behavior belongs in Core, Windows API-backed behavior belongs in Windows, and product-specific behavior stays in the product that owns it**. This keeps the foundation reusable without turning `Core` into a dumping ground.

## Projects

| Project | Responsibility | Product-facing |
| --- | --- | --- |
| `Zidimi.Core` | Cross-product, platform-neutral building blocks and reusable capabilities | Yes |
| `Zidimi.Windows` | Windows API-backed capabilities and their internal Win32/WMI/Registry/Shell interop, including windowing/GDI/network facades | Yes |
| `Zidimi.UI.Wpf` | Reusable WPF controls, themes, dialogs, localization, and Shell-backed file/folder browser UI | Yes |
| `Zidimi.UI.WinForms` | Reusable WinForms controls, theme palette, animations, audio visualizers and seek bar effects | Yes |
| `Zidimi.Gallery` | Reference composition and component/API showcase | Sample only |

## Dependency direction

```text
Zidimi.Core             (no Zidimi project dependency)
Zidimi.Windows          (no Zidimi project dependency)

Zidimi.UI.Wpf           -> Zidimi.Core
                        -> Zidimi.Windows

Zidimi.UI.WinForms      -> Zidimi.Core
                        -> Zidimi.Windows

Zidimi.Gallery          -> Zidimi.Core
                        -> Zidimi.Windows
                        -> Zidimi.UI.Wpf
```

An arrow means “depends on”.

Raw Win32 declarations are **not a separate project anymore**. They live under `Zidimi.Windows/Interop` as `internal` implementation details, while consumers reference only `Zidimi.Windows`.

## What belongs where?

### Put it in `Zidimi.Core` when

- two or more Zidimi products can reuse the capability as-is;
- it does not depend on Win32, Registry, WMI, Windows Shell, DWM, IP Helper or another Windows-only API;
- the abstraction makes sense outside one product's business/domain language.

Examples: commands/MVVM primitives, result types, logging, settings, localization, formatting, path/process helpers, safe filesystem enumeration and drive-space discovery.

### Put it in `Zidimi.Windows` when

- the code directly calls or wraps a Windows API;
- it uses Registry, WMI, Windows identity/privileges, Shell, hooks, native handles or P/Invoke;
- other projects should consume a clean Windows-facing service rather than repeat OS integration code.

Examples: memory working-set operations, registry access/backup, installed-app discovery, hardware information, global input hooks, Shell folder picking/icons/recycle-bin operations, notification-area integration, `WindowApi`, `WindowCompositionApi`, `GdiApi` and `NetworkTableProvider`.

### Keep it in the product when

- the behavior represents the identity/workflow/policy of one product;
- moving it to Core would introduce product terminology or assumptions;
- reuse is only hypothetical.

Examples: Cleaner junk rules, Uninstaller leftover scoring/orchestration, Firewall filtering policy, Browser Cleaner browser-specific cleanup rules, Optimizer optimization profiles.

A product-specific feature may call `Zidimi.Core` and `Zidimi.Windows`; that does **not** make the feature itself Core.

## Start a Zidimi WPF product

Reference only what the product actually needs:

```xml
<ItemGroup>
  <ProjectReference Include="..\Zidimi.Core\Zidimi.Core.csproj" />
  <ProjectReference Include="..\Zidimi.Windows\Zidimi.Windows.csproj" />
  <ProjectReference Include="..\Zidimi.UI.Wpf\Zidimi.UI.Wpf.csproj" />
</ItemGroup>
```

The file/folder browser is included in `Zidimi.UI.Wpf`; no extra UI project is required.

WPF resources require only two dictionaries:

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml" />
</ResourceDictionary.MergedDictionaries>
```


See [`docs/GETTING_STARTED.md`](docs/GETTING_STARTED.md) for composition-root and API examples.

## Use Zidimi UI in a WinForms product

`Zidimi.UI.WinForms` targets `net8.0-windows`, `net9.0-windows`, `net10.0-windows` and `net48`.

```xml
<ItemGroup>
  <ProjectReference Include="..\Zidimi.Core\Zidimi.Core.csproj" />
  <ProjectReference Include="..\Zidimi.Windows\Zidimi.Windows.csproj" />
  <ProjectReference Include="..\Zidimi.UI.WinForms\Zidimi.UI.WinForms.csproj" />
</ItemGroup>
```

Set the theme once at startup, then use the controls:

```csharp
ZidimiStyle.Mode = ThemeMode.Dark;

var button = new ZButton { Text = "Save", Style = ButtonStyle.Primary };
var seekBar = new ZSeekBar { Effect = SeekEffect.Aurora, Value = 0.4 };
seekBar.SeekRequested += (s, e) => player.Position = seekBar.Value;
```

Controls by category:

- **Buttons:** `ZButton`, `ZCheckBox`, `ZRadioButton`, `ZToggle`
- **Text and input:** `ZLabel`, `ZTextBox`, `ZRichTextBox`, `ZMarkdownView`, `ZNumericUpDown`, `ZComboBox`, `ZListBox`, `ZTrackBar`, `ZRangeSlider`, `ZScrollBar`, `ZTreeView`
- **Containers:** `ZPanel`, `ZCard`, `ZTabControl`, `ZForm`
- **Progress:** `ZProgressBar` (linear, circular, ring, stepped), `ZLoadingIndicator` (spinner, rings, dots, bars, orbit, pie), `ZStepIndicator`, `ZGauge`
- **Charts:** `ZBarChart`, `ZLineChart`, `ZPieChart`, `ZDonutChart`, `ZStackBarChart`, `ZRadarChart`, `ZFunnelChart`
- **Widgets:** `ZCalendar`, `ZClock`, `ZDigitalClock`
- **Media:** `ZSeekBar` (14 effects: classic, aurora, neon tube, bokeh, waveform, cinema, cover stripes, color mesh, holographic, ink bloom, LED grid, liquid, silk, spectrum), `ZAudioVisualizer`, `ZBarsVisualizer`, `ZCircularVisualizer`, `ZWaveformVisualizer`

Run the sample project `samples/Zidimi.Gallery.WinForms` to see every control.

## Repository rules

- Raw P/Invoke declarations, native-layout structs and native constants live only under `Zidimi.Windows/Interop`.
- `Interop` types are internal; product projects consume public services/models from `Zidimi.Windows`.
- `Zidimi.Core` must remain independent of Windows-specific APIs and product-specific domain features.
- `Zidimi.Windows` must not depend on `Zidimi.Core`; API wrappers should stay usable without dragging ecosystem policy into the OS layer.
- `Zidimi.UI.Wpf` may depend on `Zidimi.Windows` for Windows-native UI capabilities such as Shell icons, the file/folder browser and notification-area integration; raw native declarations still remain internal to `Zidimi.Windows`.
- Prefer one public primary type per file.
- System operations return structured results when native failure details matter.
- Shared filesystem scans are streaming, cancellation-aware and do not follow reparse points by default.
- Registry code uses logical paths plus `RegistryView` rather than hard-coded `WOW6432Node` paths.
- User-facing library text is resource-backed; `en-US` is the fallback.
- Dependency construction belongs in the application composition root, not inside view models.
- Do not promote a feature into Core until it is genuinely shared by multiple Zidimi products.

## Build

Requirements:

- .NET SDK 10
- Windows for the WPF sample/runtime and the WinForms runtime
- .NET Framework 4.8 reference assemblies when building the `net48` targets

```powershell
dotnet restore Zidimi-sdk.slnx
dotnet build Zidimi-sdk.slnx -c Release --no-restore
dotnet test Zidimi-sdk.slnx -c Release --no-build
pwsh ./scripts/validate-architecture.ps1
```

## Zidimi.Gallery (Sample)

The `samples/Zidimi.Gallery` project demonstrates the component library:

- **IconsPage** — browses 1,500+ vector icons from `Zidimi.UI.Wpf/Themes/Icons.xaml` with search, category filtering, Grid/List views, density control, and XAML export
  - Async loading with animated `ZidimiProgressRing` — UI stays responsive while parsing icons on a background thread
  - Geometries are frozen (`Geometry.Freeze()`) for cross-thread safety
  - Modal detail dialog with vertical scrolling, variant comparison (Outline/Filled), and copyable XAML snippets
- Other pages showcase controls: Button, SearchBox, SegmentedControl, ModalDialog, CodeBlock, Toast, ProgressRing, Skeleton, etc.

## Documentation

- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — boundaries and engineering rules
- [`docs/GETTING_STARTED.md`](docs/GETTING_STARTED.md) — product integration examples
- [`docs/MIGRATION.md`](docs/MIGRATION.md) — old API to new API mapping
- [`CHANGELOG.md`](CHANGELOG.md) — foundation changes

## License & Trademark

This project is licensed under the [Apache License 2.0](LICENSE).

**Trademark Notice:** The name "Zidimi", the Zidimi logo, and related marks are trademarks of Zidimi. The Apache 2.0 license explicitly excludes any grant of trademark rights (see [NOTICE](NOTICE)).
