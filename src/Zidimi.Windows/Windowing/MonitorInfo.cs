namespace Zidimi.Windows.Windowing;

public sealed record MonitorInfo(
    WindowBounds Bounds,
    WindowBounds WorkArea,
    bool IsPrimary);
