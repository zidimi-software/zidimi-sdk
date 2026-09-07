using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Windowing;

namespace Zidimi.Windows.Windowing;

/// <summary>
/// Managed facade for the legacy User32 window accent policy used by older
/// Windows backdrop implementations. Prefer <see cref="WindowCompositionApi"/>
/// for supported DWM attributes when possible.
/// </summary>
public static class WindowAccentApi
{
    public static bool SetAccent(
        IntPtr windowHandle,
        WindowAccentState state,
        uint flags = 0,
        uint gradientColor = 0,
        uint animationId = 0)
    {
        var policy = new NativeAccentPolicy
        {
            State = (NativeAccentState)state,
            Flags = flags,
            GradientColor = gradientColor,
            AnimationId = animationId
        };

        var size = Marshal.SizeOf<NativeAccentPolicy>();
        var policyPointer = Marshal.AllocHGlobal(size);

        try
        {
            Marshal.StructureToPtr(policy, policyPointer, fDeleteOld: false);

            var data = new NativeWindowCompositionAttributeData
            {
                Attribute = NativeWindowCompositionAttribute.AccentPolicy,
                Data = policyPointer,
                DataSize = size
            };

            return WindowNative.SetWindowCompositionAttribute(
                windowHandle,
                ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(policyPointer);
        }
    }
}
