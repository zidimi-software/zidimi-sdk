namespace Zidimi.Windows.Input;

public sealed class GlobalWindowEventArgs : EventArgs
{
    public GlobalWindowEventArgs(uint eventType, IntPtr windowHandle, int objectId, int childId, uint threadId, uint eventTime)
    {
        EventType = eventType;
        WindowHandle = windowHandle;
        ObjectId = objectId;
        ChildId = childId;
        ThreadId = threadId;
        EventTime = eventTime;
    }

    public uint EventType { get; }
    public IntPtr WindowHandle { get; }
    public int ObjectId { get; }
    public int ChildId { get; }
    public uint ThreadId { get; }
    public uint EventTime { get; }
}
