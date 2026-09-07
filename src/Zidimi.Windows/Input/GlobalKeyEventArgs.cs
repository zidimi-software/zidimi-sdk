using System.ComponentModel;

namespace Zidimi.Windows.Input;

public sealed class GlobalKeyEventArgs : HandledEventArgs
{
    public GlobalKeyEventArgs(
        int virtualKeyCode,
        GlobalKeyModifiers modifiers,
        bool isKeyDown)
    {
        VirtualKeyCode = virtualKeyCode;
        Modifiers = modifiers;
        IsKeyDown = isKeyDown;
    }

    public int VirtualKeyCode { get; }
    public GlobalKeyModifiers Modifiers { get; }
    public bool IsKeyDown { get; }
}
