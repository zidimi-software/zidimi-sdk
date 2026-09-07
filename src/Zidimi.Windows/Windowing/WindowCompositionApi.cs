using Zidimi.Windows.Interop.Windowing;

namespace Zidimi.Windows.Windowing;

/// <summary>
/// Thin DWM facade for window composition/backdrop configuration.
/// Methods return the native HRESULT so callers can decide their own policy.
/// </summary>
public static class WindowCompositionApi
{
    public static bool IsCompositionEnabled()
        => DwmNative.DwmIsCompositionEnabled(out var enabled) >= 0
           && enabled;

    public static int SetAttribute(
        IntPtr windowHandle,
        WindowAttribute attribute,
        int value)
    {
        var nativeValue = value;
        return DwmNative.DwmSetWindowAttribute(
            windowHandle,
            (NativeDwmWindowAttribute)attribute,
            ref nativeValue,
            sizeof(int));
    }

    public static int GetAttribute(
        IntPtr windowHandle,
        WindowAttribute attribute,
        out int value)
        => DwmNative.DwmGetWindowAttribute(
            windowHandle,
            (NativeDwmWindowAttribute)attribute,
            out value,
            sizeof(int));

    public static int SetImmersiveDarkMode(
        IntPtr windowHandle,
        bool enabled)
        => SetAttribute(
            windowHandle,
            WindowAttribute.UseImmersiveDarkMode,
            enabled ? 1 : 0);

    public static int SetCornerPreference(
        IntPtr windowHandle,
        WindowCornerPreference preference)
        => SetAttribute(
            windowHandle,
            WindowAttribute.WindowCornerPreference,
            (int)preference);

    public static int SetBackdrop(
        IntPtr windowHandle,
        WindowBackdropType backdropType)
        => SetAttribute(
            windowHandle,
            WindowAttribute.SystemBackdropType,
            (int)backdropType);

    public static int ExtendFrame(
        IntPtr windowHandle,
        WindowMargins margins)
    {
        var nativeMargins = new NativeWindowMargins
        {
            LeftWidth = margins.Left,
            RightWidth = margins.Right,
            TopHeight = margins.Top,
            BottomHeight = margins.Bottom
        };

        return DwmNative.DwmExtendFrameIntoClientArea(
            windowHandle,
            ref nativeMargins);
    }
}
