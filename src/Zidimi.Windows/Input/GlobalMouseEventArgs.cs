using System.ComponentModel;

namespace Zidimi.Windows.Input;

public sealed class GlobalMouseEventArgs : HandledEventArgs
{
    public GlobalMouseEventArgs(
        int x,
        int y,
        GlobalMouseButtons button,
        int wheelDelta = 0)
    {
        X = x;
        Y = y;
        Button = button;
        WheelDelta = wheelDelta;
    }

    public int X { get; }
    public int Y { get; }
    public GlobalMouseButtons Button { get; }
    public int WheelDelta { get; }
}
