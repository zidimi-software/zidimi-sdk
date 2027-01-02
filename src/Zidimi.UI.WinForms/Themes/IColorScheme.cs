using System.Drawing;

namespace Zidimi.UI.WinForms.Themes;

/// <summary>
/// Defines the contract for a color scheme used by Zidimi UI controls.
/// Implement this interface to provide custom themes or extend built-in themes.
/// </summary>
public interface IColorScheme
{
    // Primary brand colors
    Color Primary { get; }
    Color PrimaryHover { get; }
    Color PrimaryPress { get; }
    Color PrimaryAlt { get; }
    Color PrimaryAltHover { get; }
    Color PrimaryAltPress { get; }

    // Foreground (on-primary) colors
    Color Foreground { get; }
    Color ForegroundHover { get; }
    Color ForegroundPress { get; }
    Color ForegroundPressMuted { get; }

    // Border colors
    Color Border { get; }
    Color BorderHover { get; }
    Color BorderPress { get; }

    // Background colors
    Color Background { get; }
    Color BackgroundSecondary { get; }
    Color BackgroundTertiary { get; }
    Color BackgroundHover { get; }
    Color BackgroundPress { get; }

    // Text colors
    Color TextPrimary { get; }
    Color TextSecondary { get; }
    Color TextDisabled { get; }
    Color TextOnPrimary { get; }

    // Semantic colors
    Color Success { get; }
    Color SuccessHover { get; }
    Color SuccessPress { get; }
    Color Warning { get; }
    Color WarningHover { get; }
    Color WarningPress { get; }
    Color Error { get; }
    Color ErrorHover { get; }
    Color ErrorPress { get; }
    Color Info { get; }
    Color InfoHover { get; }
    Color InfoPress { get; }

    // Progress bar colors
    Color ProgressBar { get; }
    Color ProgressBarBase { get; }
    Color ProgressBarBorder { get; }

    // Toggle colors
    Color ToggleOn { get; }
    Color ToggleOff { get; }
    Color ToggleLever { get; }
    Color ToggleTrackOn { get; }
    Color ToggleTrackOff { get; }

    // Gauge/Chart colors
    Color GaugeBar { get; }
    Color GaugeBase { get; }
    Color GaugeBackground { get; }

    // Form/Window colors
    Color FormTitleBar { get; }
    Color FormTitleText { get; }
    Color FormBorder { get; }
    Color FormAccent { get; }
    Color FormCaptionButtonHover { get; }
    Color FormCloseButtonHover { get; }
    Color FormBackground { get; }

    // Scrollbar colors
    Color ScrollBarThumb { get; }
    Color ScrollBarThumbHover { get; }
    Color ScrollBarThumbPress { get; }
    Color ScrollBarTrack { get; }

    // Card/Panel colors
    Color CardBackground { get; }
    Color CardBorder { get; }
    Color CardShadow { get; }

    // Divider/Separator
    Color Divider { get; }

    // Focus ring
    Color FocusRing { get; }
    Color FocusRingSecondary { get; }

    // Disabled state
    Color DisabledBackground { get; }
    Color DisabledText { get; }
    Color DisabledBorder { get; }

    // Resolve color by enum for data-driven scenarios
    Color Resolve(Colour colour);
}

/// <summary>
/// Enumeration of named color slots for data-driven color resolution.
/// </summary>
public enum Colour
{
    // Primary
    Primary,
    PrimaryHover,
    PrimaryPress,
    PrimaryAlt,
    PrimaryAltHover,
    PrimaryAltPress,

    // Foreground
    Foreground,
    ForegroundHover,
    ForegroundPress,
    ForegroundPressMuted,

    // Border
    Border,
    BorderHover,
    BorderPress,

    // Background
    Background,
    BackgroundSecondary,
    BackgroundTertiary,
    BackgroundHover,
    BackgroundPress,

    // Text
    TextPrimary,
    TextSecondary,
    TextDisabled,
    TextOnPrimary,

    // Semantic
    Success,
    SuccessHover,
    SuccessPress,
    Warning,
    WarningHover,
    WarningPress,
    Error,
    ErrorHover,
    ErrorPress,
    Info,
    InfoHover,
    InfoPress,

    // Progress
    ProgressBar,
    ProgressBarBase,
    ProgressBarBorder,

    // Toggle
    ToggleOn,
    ToggleOff,
    ToggleLever,
    ToggleTrackOn,
    ToggleTrackOff,

    // Gauge
    GaugeBar,
    GaugeBase,
    GaugeBackground,

    // Form
    FormTitleBar,
    FormTitleText,
    FormBorder,
    FormAccent,
    FormCaptionButtonHover,
    FormCloseButtonHover,
    FormBackground,

    // Scrollbar
    ScrollBarThumb,
    ScrollBarThumbHover,
    ScrollBarThumbPress,
    ScrollBarTrack,

    // Card
    CardBackground,
    CardBorder,
    CardShadow,

    // Divider
    Divider,

    // Focus
    FocusRing,
    FocusRingSecondary,

    // Disabled
    DisabledBackground,
    DisabledText,
    DisabledBorder,
}