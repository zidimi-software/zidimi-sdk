using System.ComponentModel;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Input;
using Zidimi.Windows.Interop.Processes;

namespace Zidimi.Windows.Input;

/// <summary>Shared lifecycle and native callback boundary for low-level global Windows hooks.</summary>
public abstract class NativeHookBase : IDisposable
{
    private readonly NativeLowLevelHookProcedure _hookProcedure;
    private readonly object _lifecycleGate = new();
    private IntPtr _hookHandle;
    private bool _disposed;

    protected NativeHookBase()
        => _hookProcedure = DispatchHookCallback;

    protected abstract int HookId { get; }

    protected void ThrowIfDisposed() { if (_disposed) throw new ObjectDisposedException((this).ToString()); }

    public event EventHandler<Zidimi.Windows.Input.GlobalHookErrorEventArgs>? CallbackError;

    public bool IsRunning
    {
        get
        {
            lock (_lifecycleGate) return _hookHandle != IntPtr.Zero;
        }
    }

    protected IntPtr HookHandle
    {
        get
        {
            lock (_lifecycleGate) return _hookHandle;
        }
    }

    protected abstract IntPtr OnHookCallback(int code, IntPtr wParam, IntPtr lParam);

    public void Start()
    {
        lock (_lifecycleGate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            if (_hookHandle != IntPtr.Zero) return;

            _hookHandle = InputNative.SetWindowsHookEx(
                HookId,
                _hookProcedure,
                ProcessNative.GetModuleHandle(null),
                threadId: 0);

            if (_hookHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to install global Windows hook {HookId}.");
        }
    }

    public void Stop()
    {
        lock (_lifecycleGate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            StopCore(throwOnFailure: true);
        }
    }

    protected IntPtr CallNextHook(int code, IntPtr wParam, IntPtr lParam)
        => InputNative.CallNextHookEx(HookHandle, code, wParam, lParam);

    private IntPtr DispatchHookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            var result = OnHookCallback(code, wParam, lParam);
            return result;
        }
        catch (Exception exception)
        {
            ReportCallbackError(exception);
            return CallNextHook(code, wParam, lParam);
        }
    }

    protected void ReportCallbackError(Exception exception)
    {
        try { CallbackError?.Invoke(this, new Zidimi.Windows.Input.GlobalHookErrorEventArgs(exception)); }
        catch (Exception) { }
    }

    private bool StopCore(bool throwOnFailure)
    {
        if (_hookHandle == IntPtr.Zero) return true;

        IntPtr handle = _hookHandle;
        if (!InputNative.UnhookWindowsHookEx(handle))
        {
            int error = Marshal.GetLastWin32Error();
            if (throwOnFailure)
                throw new Win32Exception(error, "Failed to remove the global Windows hook.");
            return false;
        }

        _hookHandle = IntPtr.Zero;
        return true;
    }

    ~NativeHookBase()
    {
        lock (_lifecycleGate)
            StopCore(throwOnFailure: false);
    }

    protected virtual void DisposeManaged() { }

    public void Dispose()
    {
        lock (_lifecycleGate)
        {
            if (_disposed) return;
            StopCore(throwOnFailure: true);
            _disposed = true;
            DisposeManaged();
            GC.SuppressFinalize(this);
        }
    }
}
