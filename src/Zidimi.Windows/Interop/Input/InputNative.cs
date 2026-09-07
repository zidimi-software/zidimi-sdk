using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Common;

namespace Zidimi.Windows.Interop.Input;

internal delegate IntPtr NativeLowLevelHookProcedure(int code, IntPtr wParam, IntPtr lParam);

[StructLayout(LayoutKind.Sequential)]
internal struct NativeKeyboardHookData
{
    internal uint VirtualKeyCode;
    internal uint ScanCode;
    internal uint Flags;
    internal uint Time;
    internal UIntPtr ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeMouseHookData
{
    internal NativePoint Point;
    internal uint MouseData;
    internal uint Flags;
    internal uint Time;
    internal UIntPtr ExtraInfo;
}

internal static class InputNative
{
    internal const int LowLevelKeyboardHook = 13;
    internal const int LowLevelMouseHook = 14;

    internal const int KeyDownMessage = 0x0100;
    internal const int KeyUpMessage = 0x0101;
    internal const int SystemKeyDownMessage = 0x0104;
    internal const int SystemKeyUpMessage = 0x0105;

    internal const int MouseMoveMessage = 0x0200;
    internal const int LeftButtonDownMessage = 0x0201;
    internal const int LeftButtonUpMessage = 0x0202;
    internal const int RightButtonDownMessage = 0x0204;
    internal const int RightButtonUpMessage = 0x0205;
    internal const int MiddleButtonDownMessage = 0x0207;
    internal const int MiddleButtonUpMessage = 0x0208;
    internal const int MouseWheelMessage = 0x020A;
    internal const int XButtonDownMessage = 0x020B;
    internal const int XButtonUpMessage = 0x020C;

    internal const int ShiftVirtualKey = 0x10;
    internal const int ControlVirtualKey = 0x11;
    internal const int AltVirtualKey = 0x12;
    internal const int LeftWindowsVirtualKey = 0x5B;
    internal const int RightWindowsVirtualKey = 0x5C;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr SetWindowsHookEx(
        int hookId,
        NativeLowLevelHookProcedure hookProcedure,
        IntPtr moduleHandle,
        uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWindowsHookEx(IntPtr hookHandle);

    [DllImport("user32.dll")]
    internal static extern IntPtr CallNextHookEx(
        IntPtr hookHandle,
        int code,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("user32.dll")]
    internal static extern short GetAsyncKeyState(int virtualKey);
}
