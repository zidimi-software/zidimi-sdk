using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Common;

namespace Zidimi.Windows.Interop.Input;

internal delegate void NativeWinEventProc(IntPtr hookHandle, uint eventType, IntPtr hwnd, int objectId, int childId, uint threadId, uint eventTime);
internal delegate IntPtr NativeWindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRawInputDevice
{
    internal ushort UsagePage;
    internal ushort Usage;
    internal uint Flags;
    internal IntPtr TargetWindow;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRawInputHeader
{
    internal uint Type;
    internal uint Size;
    internal IntPtr Device;
    internal IntPtr WParam;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NativeWindowClass
{
    internal uint Style;
    internal NativeWindowProc WindowProc;
    internal int ClassExtraBytes;
    internal int WindowExtraBytes;
    internal IntPtr Instance;
    internal IntPtr Icon;
    internal IntPtr Cursor;
    internal IntPtr Background;
    internal string? MenuName;
    internal string ClassName;
}

internal static class GlobalInputNative
{
    internal const uint WinEventOutOfContext = 0x0000;
    internal const uint WinEventSkipOwnProcess = 0x0002;
    internal const uint WinEventMin = 0x00000001;
    internal const uint WinEventMax = 0x7FFFFFFF;

    internal const uint RawInput = 0x00FF;
    internal const uint RawInputData = 0x10000003;
    internal const uint RawInputSink = 0x00000100;
    internal const uint RawInputDeviceNotify = 0x00002000;
    internal const uint RemoveRawInputDevices = 0x00000001;

    internal const uint MouseUsagePage = 0x01;
    internal const uint MouseUsage = 0x02;
    internal const uint KeyboardUsagePage = 0x01;
    internal const uint KeyboardUsage = 0x06;
    internal const int MessageQuit = 0x0012;
    internal const int MessageClose = 0x0010;
    internal static readonly IntPtr MessageOnlyWindow = new(-3);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr moduleHandle,
        NativeWinEventProc callback,
        uint processId,
        uint threadId,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWinEvent(IntPtr hookHandle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RegisterRawInputDevices(
        [In] NativeRawInputDevice[] devices,
        uint deviceCount,
        uint deviceSize);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint GetRawInputData(
        IntPtr rawInput,
        uint command,
        IntPtr data,
        ref uint dataSize,
        uint headerSize);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern ushort RegisterClass([In] ref NativeWindowClass windowClass);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern IntPtr CreateWindowEx(
        uint extendedStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        IntPtr parent,
        IntPtr menu,
        IntPtr instance,
        IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyWindow(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern int GetMessage(out NativeMessage message, IntPtr hwnd, uint minFilter, uint maxFilter);

    [DllImport("user32.dll")]
    internal static extern IntPtr DefWindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool TranslateMessage(ref NativeMessage message);

    [DllImport("user32.dll")]
    internal static extern IntPtr DispatchMessage(ref NativeMessage message);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PostThreadMessage(uint threadId, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMessage
    {
        internal IntPtr Hwnd;
        internal uint Message;
        internal IntPtr WParam;
        internal IntPtr LParam;
        internal uint Time;
        internal NativePoint Point;
    }
}
