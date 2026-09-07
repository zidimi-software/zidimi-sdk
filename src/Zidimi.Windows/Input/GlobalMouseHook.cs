using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Input;

namespace Zidimi.Windows.Input;

/// <summary>Low-level global mouse hook with shared lifecycle and callback protection.</summary>
public sealed class GlobalMouseHook : NativeHookBase
{
    private const uint XButton1Value = 1;
    private const uint XButton2Value = 2;

    protected override int HookId => InputNative.LowLevelMouseHook;

    public GlobalMouseHook(bool startImmediately = true)
    {
        if (startImmediately) Start();
    }

    public event EventHandler<GlobalMouseEventArgs>? MouseDown;
    public event EventHandler<GlobalMouseEventArgs>? MouseUp;
    public event EventHandler<GlobalMouseEventArgs>? MouseMove;
    public event EventHandler<GlobalMouseEventArgs>? MouseWheel;

    protected override IntPtr OnHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && lParam != IntPtr.Zero)
        {
            var nativeEvent = Marshal.PtrToStructure<NativeMouseHookData>(lParam);
            var message = wParam.ToInt32();
            var eventArgs = CreateEventArgs(message, nativeEvent);

            if (eventArgs != null)
            {
                RaiseEvent(message, eventArgs);
                if (eventArgs.Handled) return new IntPtr(1);
            }
        }

        return CallNextHook(code, wParam, lParam);
    }

    private static GlobalMouseEventArgs? CreateEventArgs(int message, NativeMouseHookData nativeEvent)
    {
        var x = nativeEvent.Point.X;
        var y = nativeEvent.Point.Y;

        return message switch
        {
            InputNative.MouseMoveMessage => new GlobalMouseEventArgs(x, y, GlobalMouseButtons.None),
            InputNative.LeftButtonDownMessage or InputNative.LeftButtonUpMessage => new GlobalMouseEventArgs(x, y, GlobalMouseButtons.Left),
            InputNative.RightButtonDownMessage or InputNative.RightButtonUpMessage => new GlobalMouseEventArgs(x, y, GlobalMouseButtons.Right),
            InputNative.MiddleButtonDownMessage or InputNative.MiddleButtonUpMessage => new GlobalMouseEventArgs(x, y, GlobalMouseButtons.Middle),
            InputNative.XButtonDownMessage or InputNative.XButtonUpMessage => new GlobalMouseEventArgs(x, y, GetXButton(nativeEvent.MouseData)),
            InputNative.MouseWheelMessage => new GlobalMouseEventArgs(x, y, GlobalMouseButtons.None, unchecked((short)(nativeEvent.MouseData >> 16))),
            _ => null
        };
    }

    private static GlobalMouseButtons GetXButton(uint mouseData)
        => (mouseData >> 16) switch
        {
            XButton1Value => GlobalMouseButtons.XButton1,
            XButton2Value => GlobalMouseButtons.XButton2,
            _ => GlobalMouseButtons.None
        };

    private void RaiseEvent(int message, GlobalMouseEventArgs eventArgs)
    {
        switch (message)
        {
            case InputNative.MouseMoveMessage:
                MouseMove?.Invoke(this, eventArgs);
                break;
            case InputNative.MouseWheelMessage:
                MouseWheel?.Invoke(this, eventArgs);
                break;
            case InputNative.LeftButtonDownMessage:
            case InputNative.RightButtonDownMessage:
            case InputNative.MiddleButtonDownMessage:
            case InputNative.XButtonDownMessage:
                MouseDown?.Invoke(this, eventArgs);
                break;
            case InputNative.LeftButtonUpMessage:
            case InputNative.RightButtonUpMessage:
            case InputNative.MiddleButtonUpMessage:
            case InputNative.XButtonUpMessage:
                MouseUp?.Invoke(this, eventArgs);
                break;
        }
    }
}
