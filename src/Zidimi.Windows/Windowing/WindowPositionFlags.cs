namespace Zidimi.Windows.Windowing;

[Flags]
public enum WindowPositionFlags : uint
{
    None = 0,
    NoSize = 0x0001,
    NoMove = 0x0002,
    NoZOrder = 0x0004,
    NoRedraw = 0x0008,
    NoActivate = 0x0010,
    FrameChanged = 0x0020,
    ShowWindow = 0x0040,
    HideWindow = 0x0080
}
