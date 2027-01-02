namespace Zidimi.UI.WinForms.Enums;

/// <summary>
/// Animation mode for controls.
/// </summary>
public enum AnimationMode
{
    /// <summary>No animation.</summary>
    None = 0,

    /// <summary>Color transition animation (hover/press).</summary>
    ColorTransition = 1,

    /// <summary>Ripple effect animation (Material Design style).</summary>
    Ripple = 2,

    /// <summary>Scale/zoom animation.</summary>
    Scale = 3,

    /// <summary>Fade in/out animation.</summary>
    Fade = 4,

    /// <summary>Slide animation.</summary>
    Slide = 5,
}

/// <summary>
/// Animation direction.
/// </summary>
public enum AnimationDirection
{
    /// <summary>Animation plays forward (0 to 1).</summary>
    In = 0,

    /// <summary>Animation plays backward (1 to 0).</summary>
    Out = 1,

    /// <summary>Animation plays in then out.</summary>
    InOut = 2,

    /// <summary>Animation plays out then in.</summary>
    OutIn = 3,

    /// <summary>Animation loops in-out-in.</summary>
    InOutIn = 4,

    /// <summary>Animation loops out-in-out.</summary>
    InOutOut = 5,

    /// <summary>Animation loops in-out repeatedly.</summary>
    InOutRepeating = 6,

    /// <summary>Animation loops in-out repeatedly starting with in.</summary>
    InOutRepeatingIn = 7,

    /// <summary>Animation loops in-out repeatedly starting with out.</summary>
    InOutRepeatingOut = 8,
}

/// <summary>
/// Animation easing type.
/// </summary>
public enum AnimationType
{
    /// <summary>Linear interpolation.</summary>
    Linear = 0,

    /// <summary>Ease in (slow start).</summary>
    EaseIn = 1,

    /// <summary>Ease out (slow end).</summary>
    EaseOut = 2,

    /// <summary>Ease in-out (slow start and end).</summary>
    EaseInOut = 3,

    /// <summary>Custom quadratic easing.</summary>
    CustomQuadratic = 4,

    /// <summary>Cubic easing.</summary>
    Cubic = 5,

    /// <summary>Quartic easing.</summary>
    Quartic = 6,

    /// <summary>Quintic easing.</summary>
    Quintic = 7,

    /// <summary>Sine easing.</summary>
    Sine = 8,

    /// <summary>Exponential easing.</summary>
    Exponential = 9,

    /// <summary>Circular easing.</summary>
    Circular = 10,

    /// <summary>Back easing (overshoot).</summary>
    Back = 11,

    /// <summary>Elastic easing.</summary>
    Elastic = 12,

    /// <summary>Bounce easing.</summary>
    Bounce = 13,
}

/// <summary>
/// Button style types.
/// </summary>
public enum ButtonStyle
{
    /// <summary>Primary action button (filled, brand color).</summary>
    Primary = 0,

    /// <summary>Default button (filled, neutral color).</summary>
    Default = 1,

    /// <summary>Outlined button (border only).</summary>
    Outline = 2,

    /// <summary>Text button (no fill, no border).</summary>
    Text = 3,

    /// <summary>Destructive/danger button (red).</summary>
    Danger = 4,

    /// <summary>Success button (green).</summary>
    Success = 5,

    /// <summary>Warning button (amber).</summary>
    Warning = 6,

    /// <summary>Info button (blue).</summary>
    Info = 7,

    /// <summary>Ghost button (subtle, minimal).</summary>
    Ghost = 8,

    /// <summary>Link button (styled as hyperlink).</summary>
    Link = 9,
}

/// <summary>
/// Button layout modes.
/// </summary>
public enum ButtonLayoutMode
{
    /// <summary>Standard horizontal layout: [icon] text.</summary>
    Standard = 0,

    /// <summary>Vertical layout: icon above text.</summary>
    Vertical = 1,

    /// <summary>Vertical layout with subtitle: icon, text, subtitle.</summary>
    VerticalWithSubtitle = 2,

    /// <summary>Icon only (no text).</summary>
    IconOnly = 3,

    /// <summary>Text only (no icon).</summary>
    TextOnly = 4,
}

/// <summary>
/// Shape types for controls.
/// </summary>
public enum ShapeType
{
    /// <summary>Rectangle with sharp corners.</summary>
    Rectangle = 0,

    /// <summary>Rectangle with rounded corners.</summary>
    RoundedRectangle = 1,

    /// <summary>Fully circular/elliptical.</summary>
    Circular = 2,

    /// <summary>Pill/stadium shape (fully rounded ends).</summary>
    Pill = 3,
}

/// <summary>
/// Visual state of a control.
/// </summary>
public enum ControlVisualState
{
    /// <summary>Normal/resting state.</summary>
    Normal = 0,

    /// <summary>Mouse hover state.</summary>
    Hover = 1,

    /// <summary>Mouse pressed state.</summary>
    Pressed = 2,

    /// <summary>Focused state (keyboard).</summary>
    Focused = 3,

    /// <summary>Disabled state.</summary>
    Disabled = 4,

    /// <summary>Selected/active state.</summary>
    Selected = 5,

    /// <summary>Error/validation error state.</summary>
    Error = 6,

    /// <summary>Warning state.</summary>
    Warning = 7,

    /// <summary>Success state.</summary>
    Success = 8,
}

/// <summary>
/// Text alignment options.
/// </summary>
public enum TextAlignment
{
    /// <summary>Top-left alignment.</summary>
    TopLeft = 0,

    /// <summary>Top-center alignment.</summary>
    TopCenter = 1,

    /// <summary>Top-right alignment.</summary>
    TopRight = 2,

    /// <summary>Middle-left alignment.</summary>
    MiddleLeft = 3,

    /// <summary>Middle-center alignment.</summary>
    MiddleCenter = 4,

    /// <summary>Middle-right alignment.</summary>
    MiddleRight = 5,

    /// <summary>Bottom-left alignment.</summary>
    BottomLeft = 6,

    /// <summary>Bottom-center alignment.</summary>
    BottomCenter = 7,

    /// <summary>Bottom-right alignment.</summary>
    BottomRight = 8,
}