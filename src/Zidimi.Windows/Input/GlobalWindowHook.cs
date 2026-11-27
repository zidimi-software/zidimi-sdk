using System.ComponentModel;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Input;

namespace Zidimi.Windows.Input;

/// <summary>
/// Observes system-wide window accessibility events without DLL injection by using SetWinEventHook.
/// This is intentionally separate from NativeHookBase because WinEvent hooks have a different native lifecycle.
/// </summary>
public sealed class GlobalWindowHook : IDisposable
{
    private readonly NativeWinEventProc _callback;
    private readonly object _gate = new();
    private IntPtr _hookHandle;
    private bool _disposed;

    public GlobalWindowHook(uint eventMin = GlobalInputNative.WinEventMin, uint eventMax = GlobalInputNative.WinEventMax, bool startImmediately = true)
    {
        if (eventMin > eventMax) throw new ArgumentOutOfRangeException(nameof(eventMin));
        EventMin = eventMin;
        EventMax = eventMax;
        _callback = OnWinEvent;
        if (startImmediately) Start();
    }

    public uint EventMin { get; }
    public uint EventMax { get; }
    public bool IsRunning
    {
        get { lock (_gate) return _hookHandle != IntPtr.Zero; }
    }

    public event EventHandler<GlobalWindowEventArgs>? WindowEvent;
    public event EventHandler<GlobalHookErrorEventArgs>? CallbackError;

    public void Start()
    {
        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            if (_hookHandle != IntPtr.Zero) return;

            _hookHandle = GlobalInputNative.SetWinEventHook(
                EventMin,
                EventMax,
                IntPtr.Zero,
                _callback,
                0,
                0,
                GlobalInputNative.WinEventOutOfContext | GlobalInputNative.WinEventSkipOwnProcess);

            if (_hookHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to install the global window event hook.");
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            StopCore(throwOnFailure: true);
        }
    }

    private void OnWinEvent(IntPtr hookHandle, uint eventType, IntPtr hwnd, int objectId, int childId, uint threadId, uint eventTime)
    {
        try
        {
            if (hwnd != IntPtr.Zero)
                WindowEvent?.Invoke(this, new GlobalWindowEventArgs(eventType, hwnd, objectId, childId, threadId, eventTime));
        }
        catch (Exception exception)
        {
            try { CallbackError?.Invoke(this, new GlobalHookErrorEventArgs(exception)); }
            catch (Exception) { }
        }
    }

    private void StopCore(bool throwOnFailure)
    {
        if (_hookHandle == IntPtr.Zero) return;
        IntPtr handle = _hookHandle;
        if (!GlobalInputNative.UnhookWinEvent(handle))
        {
            int error = Marshal.GetLastWin32Error();
            if (throwOnFailure)
                throw new Win32Exception(error, "Failed to remove the global window event hook.");
            return;
        }
        _hookHandle = IntPtr.Zero;
    }

    ~GlobalWindowHook()
    {
        lock (_gate) StopCore(throwOnFailure: false);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            StopCore(throwOnFailure: true);
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
