namespace Zidimi.UI.Wpf.Controls.ToastPopup;

/// <summary>
/// Specifies how multiple simultaneously active toast notifications are arranged.
/// </summary>
public enum ToastStackMode
{
    /// <summary>
    /// Linear vertical list where each new toast is positioned adjacent to the previous toast (Default).
    /// </summary>
    Linear = 0,

    /// <summary>
    /// Fanned card deck / book-pages spread style where toasts are fanned out evenly like playing cards or bent book pages.
    /// </summary>
    CardFan = 1
}

/// <summary>
/// Specifies the vertical stacking direction for linear toast notification lists.
/// </summary>
public enum ToastStackDirection
{
    /// <summary>
    /// Automatically selects direction based on position (Up for bottom placements, Down for top/center placements).
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Stacks upwards (Y = Base Y - previous toast heights).
    /// </summary>
    Up = 1,

    /// <summary>
    /// Stacks downwards (Y = Base Y + previous toast heights).
    /// </summary>
    Down = 2
}
