using Zidimi.Windows.Interop.Windowing;

namespace Zidimi.Windows.Windowing;

/// <summary>
/// Thin, managed facade over common User32 window operations.
/// Native structs remain internal to the Windows assembly.
/// </summary>
public static class WindowApi
{
    public static bool TryGetCursorPosition(out ScreenPoint position)
    {
        if (WindowNative.GetCursorPos(out var nativePoint))
        {
            position = new ScreenPoint(nativePoint.X, nativePoint.Y);
            return true;
        }

        position = default;
        return false;
    }

    public static IntPtr FindWindow(
        string? className = null,
        string? windowTitle = null)
        => WindowNative.FindWindow(className, windowTitle);

    public static IntPtr FindChildWindow(
        IntPtr parentHandle,
        IntPtr childAfterHandle = default,
        string? className = null,
        string? windowTitle = null)
        => WindowNative.FindWindowEx(
            parentHandle,
            childAfterHandle,
            className,
            windowTitle);

    public static bool ShowWindow(
        IntPtr windowHandle,
        WindowShowState state)
        => WindowNative.ShowWindow(windowHandle, (int)state);

    public static bool SetWindowPosition(
        IntPtr windowHandle,
        IntPtr insertAfterHandle,
        int x,
        int y,
        int width,
        int height,
        WindowPositionFlags flags = WindowPositionFlags.None)
        => WindowNative.SetWindowPos(
            windowHandle,
            insertAfterHandle,
            x,
            y,
            width,
            height,
            (uint)flags);

    public static bool TryGetWindowBounds(
        IntPtr windowHandle,
        out WindowBounds bounds)
        => TryGetBounds(windowHandle, clientArea: false, out bounds);

    public static bool TryGetClientBounds(
        IntPtr windowHandle,
        out WindowBounds bounds)
        => TryGetBounds(windowHandle, clientArea: true, out bounds);

    public static IntPtr GetForegroundWindow()
        => WindowNative.GetForegroundWindow();

    public static bool SetForegroundWindow(IntPtr windowHandle)
        => WindowNative.SetForegroundWindow(windowHandle);

    public static bool IsVisible(IntPtr windowHandle)
        => WindowNative.IsWindowVisible(windowHandle);

    public static bool IsMinimized(IntPtr windowHandle)
        => WindowNative.IsIconic(windowHandle);

    public static bool TryGetProcessId(
        IntPtr windowHandle,
        out int processId)
    {
        var threadId = WindowNative.GetWindowThreadProcessId(
            windowHandle,
            out var nativeProcessId);

        processId = unchecked((int)nativeProcessId);
        return threadId != 0;
    }

    public static IntPtr SendMessage(
        IntPtr windowHandle,
        uint message,
        IntPtr wParam = default,
        IntPtr lParam = default)
        => WindowNative.SendMessage(
            windowHandle,
            message,
            wParam,
            lParam);

    public static bool PostMessage(
        IntPtr windowHandle,
        uint message,
        IntPtr wParam = default,
        IntPtr lParam = default)
        => WindowNative.PostMessage(
            windowHandle,
            message,
            wParam,
            lParam);

    public static bool TryGetNearestMonitor(
        IntPtr windowHandle,
        out MonitorInfo? monitor)
    {
        var monitorHandle = WindowNative.MonitorFromWindow(
            windowHandle,
            WindowNative.MonitorDefaultToNearest);

        if (monitorHandle == IntPtr.Zero)
        {
            monitor = null;
            return false;
        }

        var nativeInfo = NativeMonitorInfo.Create();
        if (!WindowNative.GetMonitorInfo(monitorHandle, ref nativeInfo))
        {
            monitor = null;
            return false;
        }

        monitor = new MonitorInfo(
            ToBounds(nativeInfo.Monitor),
            ToBounds(nativeInfo.WorkArea),
            (nativeInfo.Flags & 0x00000001u) != 0);

        return true;
    }

    public static uint GetDpi(IntPtr windowHandle)
        => WindowNative.GetDpiForWindow(windowHandle);

    public static int GetSystemMetric(int index)
        => WindowNative.GetSystemMetrics(index);

    private static WindowBounds ToBounds(NativeRect bounds)
        => new(
            bounds.Left,
            bounds.Top,
            bounds.Right,
            bounds.Bottom);

    private static bool TryGetBounds(
        IntPtr windowHandle,
        bool clientArea,
        out WindowBounds bounds)
    {
        NativeRect nativeBounds;
        var succeeded = clientArea
            ? WindowNative.GetClientRect(windowHandle, out nativeBounds)
            : WindowNative.GetWindowRect(windowHandle, out nativeBounds);

        if (succeeded)
        {
            bounds = new WindowBounds(
                nativeBounds.Left,
                nativeBounds.Top,
                nativeBounds.Right,
                nativeBounds.Bottom);
            return true;
        }

        bounds = default;
        return false;
    }
}
