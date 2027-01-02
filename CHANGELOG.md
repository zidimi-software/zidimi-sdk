# Changelog

All notable changes to the Zidimi SDK are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and the project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `Zidimi.UI.WinForms` library targeting `net8.0-windows`, `net9.0-windows`, `net10.0-windows` and `net48`:
  - Base control `ZControl` with double buffering, rounded corners, hover/press tracking and live theme switching.
  - Buttons: `ZButton`, `ZCheckBox`, `ZRadioButton`, `ZToggle`.
  - Text and input: `ZLabel`, `ZTextBox`, `ZRichTextBox`, `ZMarkdownView`, `ZNumericUpDown`, `ZComboBox`, `ZListBox`, `ZTrackBar`, `ZRangeSlider`, `ZScrollBar`, `ZTreeView`.
  - Containers and forms: `ZPanel`, `ZCard`, `ZTabControl`, `ZForm` (borderless themed form with custom title bar).
  - Progress and gauges: `ZProgressBar`, `ZLoadingIndicator` (9 styles), `ZStepIndicator`, `ZGauge`.
  - Charts: `ZBarChart`, `ZLineChart`, `ZPieChart`, `ZDonutChart`, `ZStackBarChart`, `ZRadarChart`, `ZFunnelChart` with `ChartItem` and `ChartSeries`.
  - Widgets: `ZCalendar`, `ZClock`, `ZDigitalClock`.
  - Media: `ZSeekBar` with 14 effects (`Classic`, `Aurora`, `NeonTube`, `Bokeh`, `Waveform`, `Cinema`, `CoverStripes`, `ColorMesh`, `Holographic`, `InkBloom`, `LedGrid`, `Liquid`, `Silk`, `Spectrum`) and the audio visualizers `ZAudioVisualizer`, `ZBarsVisualizer`, `ZCircularVisualizer`, `ZWaveformVisualizer`.
  - Theme palette `ZidimiStyle` with Light, Dark and Auto modes.
- `samples/Zidimi.Gallery.WinForms` sample window that shows every WinForms control on category tabs with Light/Dark switching.

### Fixed

- WinForms build is warning-free on all four target frameworks.

## [1.0.1] - 2026-12-14

### Changed

- Upgraded NuGet dependencies (central package management in `Directory.Packages.props`):
  - `System.Management` 10.0.11 -> 10.0.16
  - `HtmlKit` 1.2.0 -> 1.3.0
  - `Microsoft.NET.Test.Sdk` 18.9.0 -> 18.13.0
  - `xunit.v3` 4.0.0 -> 4.0.4
  - `xunit.runner.visualstudio` 4.0.0 -> 4.0.2
  - `PolySharp` 1.15.0 -> 1.17.1
  - `System.Text.Json` 10.0.16 -> 11.0.1
  - `Microsoft.Bcl.AsyncInterfaces` 10.0.16 -> 11.0.1
- Renamed the solution from `Zidimi.slnx` to `Zidimi-sdk.slnx`; README and CI use the new name.

### Fixed

- Nullable warnings (CS8601/CS8602/CS8604) reported only by the `net48` target, because .NET Framework reference assemblies do not annotate
  `string.IsNullOrEmpty`/`string.IsNullOrWhiteSpace`. Guard clauses now narrow explicitly with `is null`/`is not null`;
  `Nullable` stays enabled on every target and the Release build is warning-free.

### Notes

- `System.Management` is intentionally held at 10.0.16: the 11.x line only officially supports .NET 10 and later, while the SDK still targets
  `net8.0`/`net9.0`.
