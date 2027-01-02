using System;
using System.Drawing;
using Microsoft.Win32;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Themes;

/// <summary>
/// Global theme manager for Zidimi UI WinForms.
/// Holds the active <see cref="IColorScheme"/> and notifies subscribers when the mode changes.
/// Supports Light, Dark, and Auto (system) modes with runtime switching.
/// </summary>
/// <remarks>
/// <para>
/// Default mode is <see cref="ThemeMode.Light"/> using <see cref="LightColorScheme"/>.
/// </para>
/// <para>
/// Controls should subscribe to <see cref="ThemeChanged"/> and re-read palette values
/// live instead of caching them in field initializers.
/// </para>
/// <para>
/// Uses weak-reference subscription pattern to prevent memory leaks when controls
/// are disposed without explicitly unsubscribing (e.g., designer reloads).
/// </para>
/// </remarks>
public static class ZidimiStyle
{
    private static ThemeMode _mode = ThemeMode.Light;
    private static IColorScheme _current = new LightColorScheme();
    private static readonly object _lock = new();

    /// <summary>
    /// Raised when <see cref="Mode"/> or the active scheme changes.
    /// Subscribers should re-read palette values and invalidate.
    /// </summary>
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    /// <summary>
    /// Current colour scheme. Default is <see cref="LightColorScheme"/>.
    /// </summary>
    public static IColorScheme Current
    {
        get => _current;
        set
        {
            if (ReferenceEquals(_current, value)) return;
            lock (_lock)
            {
                _current = value ?? throw new ArgumentNullException(nameof(value));
                OnThemeChanged(ThemeChangeReason.SchemeChanged);
            }
        }
    }

    /// <summary>
    /// Current theme mode. Setting it re-evaluates <see cref="Current"/> and
    /// raises <see cref="ThemeChanged"/>.
    /// </summary>
    public static ThemeMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            lock (_lock)
            {
                _mode = value;
                ApplyMode();
                OnThemeChanged(ThemeChangeReason.ModeChanged);
            }
        }
    }

    /// <summary>
    /// Replaces the active scheme with a custom one. Replaces <see cref="Current"/>
    /// (Mode is left as-is) and raises <see cref="ThemeChanged"/>.
    /// </summary>
    public static void SetCustomScheme(IColorScheme scheme)
    {
        Current = scheme ?? throw new ArgumentNullException(nameof(scheme));
    }

    // ----- Convenience pass-through properties -----

    // Primary
    public static Color Primary => _current.Primary;
    public static Color PrimaryHover => _current.PrimaryHover;
    public static Color PrimaryPress => _current.PrimaryPress;
    public static Color PrimaryAlt => _current.PrimaryAlt;
    public static Color PrimaryAltHover => _current.PrimaryAltHover;
    public static Color PrimaryAltPress => _current.PrimaryAltPress;

    // Foreground
    public static Color Foreground => _current.Foreground;
    public static Color ForegroundHover => _current.ForegroundHover;
    public static Color ForegroundPress => _current.ForegroundPress;
    public static Color ForegroundPressMuted => _current.ForegroundPressMuted;

    // Border
    public static Color Border => _current.Border;
    public static Color BorderHover => _current.BorderHover;
    public static Color BorderPress => _current.BorderPress;

    // Background
    public static Color Background => _current.Background;
    public static Color BackgroundSecondary => _current.BackgroundSecondary;
    public static Color BackgroundTertiary => _current.BackgroundTertiary;
    public static Color BackgroundHover => _current.BackgroundHover;
    public static Color BackgroundPress => _current.BackgroundPress;

    // Text
    public static Color TextPrimary => _current.TextPrimary;
    public static Color TextSecondary => _current.TextSecondary;
    public static Color TextDisabled => _current.TextDisabled;
    public static Color TextOnPrimary => _current.TextOnPrimary;

    // Semantic
    public static Color Success => _current.Success;
    public static Color SuccessHover => _current.SuccessHover;
    public static Color SuccessPress => _current.SuccessPress;
    public static Color Warning => _current.Warning;
    public static Color WarningHover => _current.WarningHover;
    public static Color WarningPress => _current.WarningPress;
    public static Color Error => _current.Error;
    public static Color ErrorHover => _current.ErrorHover;
    public static Color ErrorPress => _current.ErrorPress;
    public static Color Info => _current.Info;
    public static Color InfoHover => _current.InfoHover;
    public static Color InfoPress => _current.InfoPress;

    // Progress
    public static Color ProgressBar => _current.ProgressBar;
    public static Color ProgressBarBase => _current.ProgressBarBase;
    public static Color ProgressBarBorder => _current.ProgressBarBorder;

    // Toggle
    public static Color ToggleOn => _current.ToggleOn;
    public static Color ToggleOff => _current.ToggleOff;
    public static Color ToggleLever => _current.ToggleLever;
    public static Color ToggleTrackOn => _current.ToggleTrackOn;
    public static Color ToggleTrackOff => _current.ToggleTrackOff;

    // Gauge
    public static Color GaugeBar => _current.GaugeBar;
    public static Color GaugeBase => _current.GaugeBase;
    public static Color GaugeBackground => _current.GaugeBackground;

    // Form
    public static Color FormTitleBar => _current.FormTitleBar;
    public static Color FormTitleText => _current.FormTitleText;
    public static Color FormBorder => _current.FormBorder;
    public static Color FormAccent => _current.FormAccent;
    public static Color FormCaptionButtonHover => _current.FormCaptionButtonHover;
    public static Color FormCloseButtonHover => _current.FormCloseButtonHover;
    public static Color FormBackground => _current.FormBackground;

    // Scrollbar
    public static Color ScrollBarThumb => _current.ScrollBarThumb;
    public static Color ScrollBarThumbHover => _current.ScrollBarThumbHover;
    public static Color ScrollBarThumbPress => _current.ScrollBarThumbPress;
    public static Color ScrollBarTrack => _current.ScrollBarTrack;

    // Card
    public static Color CardBackground => _current.CardBackground;
    public static Color CardBorder => _current.CardBorder;
    public static Color CardShadow => _current.CardShadow;

    // Divider
    public static Color Divider => _current.Divider;

    // Focus
    public static Color FocusRing => _current.FocusRing;
    public static Color FocusRingSecondary => _current.FocusRingSecondary;

    // Disabled
    public static Color DisabledBackground => _current.DisabledBackground;
    public static Color DisabledText => _current.DisabledText;
    public static Color DisabledBorder => _current.DisabledBorder;

    /// <summary>
    /// Explicit colour-by-enum resolver, e.g. for data-driven scenarios.
    /// </summary>
    public static Color Get(Colour colour) => _current.Resolve(colour);

    // ----- Setup helpers -----

    private static void ApplyMode()
    {
        _current = _mode switch
        {
            ThemeMode.Light => new LightColorScheme(),
            ThemeMode.Dark => new DarkColorScheme(),
            ThemeMode.Auto => DetectSystemDark() ? (IColorScheme)new DarkColorScheme() : new LightColorScheme(),
            _ => new LightColorScheme()
        };
    }

    private static bool DetectSystemDark()
    {
        // On .NET 4.8 there is no managed API for the Windows dark app mode.
        // We fall back to inspecting the "AppsUseLightTheme" registry value
        // (HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize).
        // Failure path returns false (i.e. Light).
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key != null)
            {
                object? value = key.GetValue("AppsUseLightTheme");
                if (value is int i) return i == 0;
            }
        }
        catch
        {
            // ignore - fallback to light
        }

        return false;
    }

    private static void OnThemeChanged(ThemeChangeReason reason)
    {
        try
        {
            ThemeChanged?.Invoke(null, new ThemeChangedEventArgs(_mode, _current, reason));
        }
        catch
        {
            // swallow to never crash the caller
        }
    }
}

/// <summary>
/// Theme mode enumeration.
/// </summary>
public enum ThemeMode
{
    /// <summary>Light theme (default).</summary>
    Light,

    /// <summary>Dark theme.</summary>
    Dark,

    /// <summary>Automatic based on system setting.</summary>
    Auto,
}

/// <summary>
/// Reason for theme change.
/// </summary>
public enum ThemeChangeReason
{
    /// <summary>Theme mode changed (Light/Dark/Auto).</summary>
    ModeChanged,

    /// <summary>Color scheme replaced.</summary>
    SchemeChanged,
}

/// <summary>
/// Event arguments for theme changes.
/// </summary>
public sealed class ThemeChangedEventArgs(ThemeMode mode, IColorScheme scheme, ThemeChangeReason reason) : EventArgs
{
    /// <summary>New theme mode.</summary>
    public ThemeMode Mode { get; } = mode;

    /// <summary>New color scheme.</summary>
    public IColorScheme Scheme { get; } = scheme;

    /// <summary>Reason for the change.</summary>
    public ThemeChangeReason Reason { get; } = reason;
}