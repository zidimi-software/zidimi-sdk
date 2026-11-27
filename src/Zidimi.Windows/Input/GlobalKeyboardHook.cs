using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Input;

namespace Zidimi.Windows.Input;

/// <summary>Low-level global keyboard hook with thread-safe hot-key registration and shared lifecycle handling.</summary>
public sealed class GlobalKeyboardHook : NativeHookBase
{
    private readonly Dictionary<(GlobalKeyModifiers Modifiers, int VirtualKeyCode), Action> _hotKeys = [];
    private readonly object _hotKeyGate = new();

    protected override int HookId => InputNative.LowLevelKeyboardHook;

    public GlobalKeyboardHook(bool startImmediately = true)
    {
        if (startImmediately) Start();
    }

    public event EventHandler<GlobalKeyEventArgs>? KeyDown;
    public event EventHandler<GlobalKeyEventArgs>? KeyUp;

    public void RegisterHotKey(GlobalKeyModifiers modifiers, int virtualKeyCode, Action callback)
    {
        ThrowIfDisposed();
        if (callback is null) throw new ArgumentNullException(nameof(callback));
        if (virtualKeyCode is < 0 or > 0xFF) throw new ArgumentOutOfRangeException(nameof(virtualKeyCode));

        lock (_hotKeyGate)
            _hotKeys[(modifiers, virtualKeyCode)] = callback;
    }

    public bool UnregisterHotKey(GlobalKeyModifiers modifiers, int virtualKeyCode)
    {
        lock (_hotKeyGate)
            return _hotKeys.Remove((modifiers, virtualKeyCode));
    }

    protected override IntPtr OnHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && lParam != IntPtr.Zero)
        {
            var nativeEvent = Marshal.PtrToStructure<NativeKeyboardHookData>(lParam);
            var message = wParam.ToInt32();
            bool isKeyDown = message is InputNative.KeyDownMessage or InputNative.SystemKeyDownMessage;
            bool isKeyUp = message is InputNative.KeyUpMessage or InputNative.SystemKeyUpMessage;

            if (isKeyDown || isKeyUp)
            {
                var modifiers = GetCurrentModifiers();
                var eventArgs = new GlobalKeyEventArgs((int)nativeEvent.VirtualKeyCode, modifiers, isKeyDown);

                if (isKeyDown)
                {
                    KeyDown?.Invoke(this, eventArgs);

                    Action? hotKeyAction;
                    lock (_hotKeyGate)
                        _hotKeys.TryGetValue((modifiers, eventArgs.VirtualKeyCode), out hotKeyAction);

                    hotKeyAction?.Invoke();
                }
                else
                {
                    KeyUp?.Invoke(this, eventArgs);
                }

                if (eventArgs.Handled) return new IntPtr(1);
            }
        }

        return CallNextHook(code, wParam, lParam);
    }

    private static GlobalKeyModifiers GetCurrentModifiers()
    {
        var modifiers = GlobalKeyModifiers.None;
        if (IsVirtualKeyPressed(InputNative.AltVirtualKey)) modifiers |= GlobalKeyModifiers.Alt;
        if (IsVirtualKeyPressed(InputNative.ControlVirtualKey)) modifiers |= GlobalKeyModifiers.Control;
        if (IsVirtualKeyPressed(InputNative.ShiftVirtualKey)) modifiers |= GlobalKeyModifiers.Shift;
        if (IsVirtualKeyPressed(InputNative.LeftWindowsVirtualKey) || IsVirtualKeyPressed(InputNative.RightWindowsVirtualKey))
            modifiers |= GlobalKeyModifiers.Windows;
        return modifiers;
    }

    private static bool IsVirtualKeyPressed(int virtualKey)
        => (InputNative.GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    protected override void DisposeManaged()
    {
        lock (_hotKeyGate) _hotKeys.Clear();
    }
}
