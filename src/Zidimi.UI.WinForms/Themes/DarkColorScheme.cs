using System.Drawing;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Themes;

/// <summary>
/// Dark theme color scheme for Zidimi UI WinForms.
/// Based on modern dark design principles with a blue primary palette.
/// </summary>
public sealed class DarkColorScheme : IColorScheme
{
    // Primary brand colors - Modern blue (brighter for dark mode)
    public Color Primary => Color.FromArgb(0, 150, 255);
    public Color PrimaryHover => Color.FromArgb(0, 130, 220);
    public Color PrimaryPress => Color.FromArgb(0, 110, 190);
    public Color PrimaryAlt => Color.FromArgb(80, 180, 255);
    public Color PrimaryAltHover => Color.FromArgb(60, 160, 230);
    public Color PrimaryAltPress => Color.FromArgb(40, 140, 200);

    // Foreground (on-primary) colors
    public Color Foreground => Color.White;
    public Color ForegroundHover => Color.FromArgb(240, 240, 240);
    public Color ForegroundPress => Color.FromArgb(220, 220, 220);
    public Color ForegroundPressMuted => Color.FromArgb(200, 200, 200);

    // Border colors
    public Color Border => Color.FromArgb(60, 60, 60);
    public Color BorderHover => Color.FromArgb(0, 150, 255);
    public Color BorderPress => Color.FromArgb(0, 110, 190);

    // Background colors
    public Color Background => Color.FromArgb(28, 28, 30);
    public Color BackgroundSecondary => Color.FromArgb(38, 38, 40);
    public Color BackgroundTertiary => Color.FromArgb(48, 48, 50);
    public Color BackgroundHover => Color.FromArgb(58, 58, 60);
    public Color BackgroundPress => Color.FromArgb(68, 68, 70);

    // Text colors
    public Color TextPrimary => Color.FromArgb(240, 240, 240);
    public Color TextSecondary => Color.FromArgb(180, 180, 180);
    public Color TextDisabled => Color.FromArgb(120, 120, 120);
    public Color TextOnPrimary => Color.White;

    // Semantic colors
    public Color Success => Color.FromArgb(60, 180, 60);
    public Color SuccessHover => Color.FromArgb(50, 160, 50);
    public Color SuccessPress => Color.FromArgb(40, 140, 40);
    public Color Warning => Color.FromArgb(255, 180, 0);
    public Color WarningHover => Color.FromArgb(230, 160, 0);
    public Color WarningPress => Color.FromArgb(200, 140, 0);
    public Color Error => Color.FromArgb(255, 80, 80);
    public Color ErrorHover => Color.FromArgb(230, 70, 70);
    public Color ErrorPress => Color.FromArgb(200, 60, 60);
    public Color Info => Color.FromArgb(0, 150, 255);
    public Color InfoHover => Color.FromArgb(0, 130, 220);
    public Color InfoPress => Color.FromArgb(0, 110, 190);

    // Progress bar colors
    public Color ProgressBar => Color.FromArgb(0, 150, 255);
    public Color ProgressBarBase => Color.FromArgb(60, 60, 60);
    public Color ProgressBarBorder => Color.FromArgb(80, 80, 80);

    // Toggle colors
    public Color ToggleOn => Color.FromArgb(0, 150, 255);
    public Color ToggleOff => Color.FromArgb(80, 80, 80);
    public Color ToggleLever => Color.White;
    public Color ToggleTrackOn => Color.FromArgb(0, 150, 255);
    public Color ToggleTrackOff => Color.FromArgb(80, 80, 80);

    // Gauge/Chart colors
    public Color GaugeBar => Color.FromArgb(0, 150, 255);
    public Color GaugeBase => Color.FromArgb(60, 60, 60);
    public Color GaugeBackground => Color.FromArgb(38, 38, 40);

    // Form/Window colors
    public Color FormTitleBar => Color.FromArgb(28, 28, 30);
    public Color FormTitleText => Color.FromArgb(240, 240, 240);
    public Color FormBorder => Color.FromArgb(60, 60, 60);
    public Color FormAccent => Color.FromArgb(0, 150, 255);
    public Color FormCaptionButtonHover => Color.FromArgb(58, 58, 60);
    public Color FormCloseButtonHover => Color.FromArgb(232, 17, 35);
    public Color FormBackground => Color.FromArgb(28, 28, 30);

    // Scrollbar colors
    public Color ScrollBarThumb => Color.FromArgb(100, 100, 100);
    public Color ScrollBarThumbHover => Color.FromArgb(130, 130, 130);
    public Color ScrollBarThumbPress => Color.FromArgb(160, 160, 160);
    public Color ScrollBarTrack => Color.FromArgb(38, 38, 40);

    // Card/Panel colors
    public Color CardBackground => Color.FromArgb(38, 38, 40);
    public Color CardBorder => Color.FromArgb(60, 60, 60);
    public Color CardShadow => Color.FromArgb(60, 0, 0, 0);

    // Divider/Separator
    public Color Divider => Color.FromArgb(60, 60, 60);

    // Focus ring
    public Color FocusRing => Color.FromArgb(0, 150, 255);
    public Color FocusRingSecondary => Color.FromArgb(80, 0, 150, 255);

    // Disabled state
    public Color DisabledBackground => Color.FromArgb(48, 48, 50);
    public Color DisabledText => Color.FromArgb(120, 120, 120);
    public Color DisabledBorder => Color.FromArgb(60, 60, 60);

    /// <summary>
    /// Resolves a color by its enum identifier.
    /// </summary>
    public Color Resolve(Colour colour)
    {
        return colour switch
        {
            // Primary
            Colour.Primary => Primary,
            Colour.PrimaryHover => PrimaryHover,
            Colour.PrimaryPress => PrimaryPress,
            Colour.PrimaryAlt => PrimaryAlt,
            Colour.PrimaryAltHover => PrimaryAltHover,
            Colour.PrimaryAltPress => PrimaryAltPress,

            // Foreground
            Colour.Foreground => Foreground,
            Colour.ForegroundHover => ForegroundHover,
            Colour.ForegroundPress => ForegroundPress,
            Colour.ForegroundPressMuted => ForegroundPressMuted,

            // Border
            Colour.Border => Border,
            Colour.BorderHover => BorderHover,
            Colour.BorderPress => BorderPress,

            // Background
            Colour.Background => Background,
            Colour.BackgroundSecondary => BackgroundSecondary,
            Colour.BackgroundTertiary => BackgroundTertiary,
            Colour.BackgroundHover => BackgroundHover,
            Colour.BackgroundPress => BackgroundPress,

            // Text
            Colour.TextPrimary => TextPrimary,
            Colour.TextSecondary => TextSecondary,
            Colour.TextDisabled => TextDisabled,
            Colour.TextOnPrimary => TextOnPrimary,

            // Semantic
            Colour.Success => Success,
            Colour.SuccessHover => SuccessHover,
            Colour.SuccessPress => SuccessPress,
            Colour.Warning => Warning,
            Colour.WarningHover => WarningHover,
            Colour.WarningPress => WarningPress,
            Colour.Error => Error,
            Colour.ErrorHover => ErrorHover,
            Colour.ErrorPress => ErrorPress,
            Colour.Info => Info,
            Colour.InfoHover => InfoHover,
            Colour.InfoPress => InfoPress,

            // Progress
            Colour.ProgressBar => ProgressBar,
            Colour.ProgressBarBase => ProgressBarBase,
            Colour.ProgressBarBorder => ProgressBarBorder,

            // Toggle
            Colour.ToggleOn => ToggleOn,
            Colour.ToggleOff => ToggleOff,
            Colour.ToggleLever => ToggleLever,
            Colour.ToggleTrackOn => ToggleTrackOn,
            Colour.ToggleTrackOff => ToggleTrackOff,

            // Gauge
            Colour.GaugeBar => GaugeBar,
            Colour.GaugeBase => GaugeBase,
            Colour.GaugeBackground => GaugeBackground,

            // Form
            Colour.FormTitleBar => FormTitleBar,
            Colour.FormTitleText => FormTitleText,
            Colour.FormBorder => FormBorder,
            Colour.FormAccent => FormAccent,
            Colour.FormCaptionButtonHover => FormCaptionButtonHover,
            Colour.FormCloseButtonHover => FormCloseButtonHover,
            Colour.FormBackground => FormBackground,

            // Scrollbar
            Colour.ScrollBarThumb => ScrollBarThumb,
            Colour.ScrollBarThumbHover => ScrollBarThumbHover,
            Colour.ScrollBarThumbPress => ScrollBarThumbPress,
            Colour.ScrollBarTrack => ScrollBarTrack,

            // Card
            Colour.CardBackground => CardBackground,
            Colour.CardBorder => CardBorder,
            Colour.CardShadow => CardShadow,

            // Divider
            Colour.Divider => Divider,

            // Focus
            Colour.FocusRing => FocusRing,
            Colour.FocusRingSecondary => FocusRingSecondary,

            // Disabled
            Colour.DisabledBackground => DisabledBackground,
            Colour.DisabledText => DisabledText,
            Colour.DisabledBorder => DisabledBorder,

            _ => Color.Magenta, // Debug color for missing cases
        };
    }
}