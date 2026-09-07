using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Windowing;

internal enum NativeDwmWindowAttribute
{
    NonClientRenderingEnabled = 1,
    NonClientRenderingPolicy = 2,
    TransitionsForceDisabled = 3,
    AllowNonClientPaint = 4,
    CaptionButtonBounds = 5,
    NonClientRtlLayout = 6,
    ForceIconicRepresentation = 7,
    Flip3DPolicy = 8,
    ExtendedFrameBounds = 9,
    HasIconicBitmap = 10,
    DisallowPeek = 11,
    ExcludedFromPeek = 12,
    Cloak = 13,
    Cloaked = 14,
    FreezeRepresentation = 15,
    PassiveUpdateMode = 16,
    UseHostBackdropBrush = 17,
    UseImmersiveDarkMode = 20,
    WindowCornerPreference = 33,
    BorderColor = 34,
    CaptionColor = 35,
    TextColor = 36,
    VisibleFrameBorderThickness = 37,
    SystemBackdropType = 38,
    MicaEffect = 1029
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeWindowMargins
{
    internal int LeftWidth;
    internal int RightWidth;
    internal int TopHeight;
    internal int BottomHeight;
}

internal static class DwmNative
{
    [DllImport("dwmapi.dll")]
    internal static extern int DwmSetWindowAttribute(
        IntPtr windowHandle,
        NativeDwmWindowAttribute attribute,
        ref int value,
        int valueSize);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmExtendFrameIntoClientArea(
        IntPtr windowHandle,
        ref NativeWindowMargins margins);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmIsCompositionEnabled(
        [MarshalAs(UnmanagedType.Bool)] out bool enabled);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmGetWindowAttribute(
        IntPtr windowHandle,
        NativeDwmWindowAttribute attribute,
        out int value,
        int valueSize);
}
