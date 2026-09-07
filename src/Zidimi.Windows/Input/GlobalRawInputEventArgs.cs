namespace Zidimi.Windows.Input;

public enum GlobalRawInputDeviceType
{
    Mouse = 0,
    Keyboard = 1,
    Hid = 2
}

public sealed class GlobalRawInputEventArgs : EventArgs
{
    public GlobalRawInputEventArgs(GlobalRawInputDeviceType deviceType, IntPtr deviceHandle, IntPtr sourceWindow, byte[] data)
    {
        DeviceType = deviceType;
        DeviceHandle = deviceHandle;
        SourceWindow = sourceWindow;
        Data = data;
    }

    public GlobalRawInputDeviceType DeviceType { get; }
    public IntPtr DeviceHandle { get; }
    public IntPtr SourceWindow { get; }
    public byte[] Data { get; }
}
