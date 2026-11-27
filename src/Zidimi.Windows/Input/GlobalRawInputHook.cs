using System.ComponentModel;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Input;
using Zidimi.Windows.Interop.Processes;

namespace Zidimi.Windows.Input;

/// <summary>
/// Receives raw keyboard and mouse input through a dedicated message-only window.
/// Raw Input is not a SetWindowsHookEx hook, so it intentionally does not derive from NativeHookBase.
/// </summary>
public sealed class GlobalRawInputHook : IDisposable
{
    private static readonly Dictionary<IntPtr, GlobalRawInputHook> Instances = [];
    private static readonly object InstancesGate = new();
    private static readonly NativeWindowProc WindowProcedure = StaticWindowProcedure;

    private readonly object _gate = new();
    private readonly ManualResetEventSlim _ready = new(false);
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _windowHandle;
    private ushort _windowClassAtom;
    private string? _className;
    private bool _disposed;
    private Exception? _startupException;

    public GlobalRawInputHook(bool startImmediately = true)
    {
        if (startImmediately) Start();
    }

    public bool IsRunning
    {
        get { lock (_gate) return _windowHandle != IntPtr.Zero; }
    }

    public event EventHandler<GlobalRawInputEventArgs>? RawInput;
    public event EventHandler<GlobalHookErrorEventArgs>? CallbackError;

    public void Start()
    {
        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            if (_windowHandle != IntPtr.Zero) return;
            if (_thread is { IsAlive: true }) return;

            _startupException = null;
            _ready.Reset();
            _thread = new Thread(MessageThread) { IsBackground = true, Name = "Zidimi.RawInput" };
            _thread.Start();
        }

        _ready.Wait();
        if (_startupException != null)
            throw new InvalidOperationException("Failed to initialize the raw input message window.", _startupException);
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException((this).ToString());
            StopCore();
        }
    }

    private void MessageThread()
    {
        _threadId = GlobalInputNative.GetCurrentThreadId();
        _className = $"Zidimi.RawInput.{Guid.NewGuid():N}";
        IntPtr instance = ProcessNative.GetModuleHandle(null);

        try
        {
            var windowClass = new NativeWindowClass
            {
                Style = 0,
                WindowProc = WindowProcedure,
                ClassExtraBytes = 0,
                WindowExtraBytes = 0,
                Instance = instance,
                Icon = IntPtr.Zero,
                Cursor = IntPtr.Zero,
                Background = IntPtr.Zero,
                MenuName = null,
                ClassName = _className
            };

            _windowClassAtom = GlobalInputNative.RegisterClass(ref windowClass);
            if (_windowClassAtom == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "RegisterClass failed for raw input window.");

            _windowHandle = GlobalInputNative.CreateWindowEx(
                0,
                _className,
                _className,
                0,
                0, 0, 0, 0,
                GlobalInputNative.MessageOnlyWindow,
                IntPtr.Zero,
                instance,
                IntPtr.Zero);

            if (_windowHandle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateWindowEx failed for raw input window.");

            lock (InstancesGate) Instances[_windowHandle] = this;

            var devices = new[]
            {
                new NativeRawInputDevice { UsagePage = 0x01, Usage = 0x02, Flags = GlobalInputNative.RawInputSink | GlobalInputNative.RawInputDeviceNotify, TargetWindow = _windowHandle },
                new NativeRawInputDevice { UsagePage = 0x01, Usage = 0x06, Flags = GlobalInputNative.RawInputSink | GlobalInputNative.RawInputDeviceNotify, TargetWindow = _windowHandle }
            };

            if (!GlobalInputNative.RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf<NativeRawInputDevice>()))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "RegisterRawInputDevices failed.");

            _ready.Set();

            while (GlobalInputNative.GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                GlobalInputNative.TranslateMessage(ref message);
                GlobalInputNative.DispatchMessage(ref message);
            }
        }
        catch (Exception exception)
        {
            _startupException = exception;
            _ready.Set();
        }
        finally
        {
            if (_windowHandle != IntPtr.Zero)
            {
                var devices = new[]
                {
                    new NativeRawInputDevice { UsagePage = 0x01, Usage = 0x02, Flags = GlobalInputNative.RemoveRawInputDevices, TargetWindow = IntPtr.Zero },
                    new NativeRawInputDevice { UsagePage = 0x01, Usage = 0x06, Flags = GlobalInputNative.RemoveRawInputDevices, TargetWindow = IntPtr.Zero }
                };
                GlobalInputNative.RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf<NativeRawInputDevice>());

                lock (InstancesGate) Instances.Remove(_windowHandle);
                GlobalInputNative.DestroyWindow(_windowHandle);
                _windowHandle = IntPtr.Zero;
            }
        }
    }

    private static IntPtr StaticWindowProcedure(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == GlobalInputNative.RawInput)
        {
            GlobalRawInputHook? instance;
            lock (InstancesGate) Instances.TryGetValue(hwnd, out instance);
            instance?.ProcessRawInput(hwnd, lParam);
        }
        return GlobalInputNative.DefWindowProc(hwnd, message, wParam, lParam);
    }

    private void ProcessRawInput(IntPtr hwnd, IntPtr rawInputHandle)
    {
        try
        {
            uint size = 0;
            uint headerSize = (uint)Marshal.SizeOf<NativeRawInputHeader>();
            if (GlobalInputNative.GetRawInputData(rawInputHandle, GlobalInputNative.RawInputData, IntPtr.Zero, ref size, headerSize) == uint.MaxValue || size == 0)
                return;

            IntPtr buffer = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                uint actualSize = size;
                if (GlobalInputNative.GetRawInputData(rawInputHandle, GlobalInputNative.RawInputData, buffer, ref actualSize, headerSize) == uint.MaxValue)
                    return;

                var header = Marshal.PtrToStructure<NativeRawInputHeader>(buffer);
                var dataLength = checked((int)actualSize);
                var data = new byte[dataLength];
                Marshal.Copy(buffer, data, 0, dataLength);
                var type = header.Type switch
                {
                    0 => GlobalRawInputDeviceType.Mouse,
                    1 => GlobalRawInputDeviceType.Keyboard,
                    _ => GlobalRawInputDeviceType.Hid
                };

                RawInput?.Invoke(this, new GlobalRawInputEventArgs(type, header.Device, hwnd, data));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception exception)
        {
            try { CallbackError?.Invoke(this, new GlobalHookErrorEventArgs(exception)); }
            catch (Exception) { }
        }
    }

    private void StopCore()
    {
        if (_threadId != 0)
            GlobalInputNative.PostThreadMessage(_threadId, (uint)GlobalInputNative.MessageQuit, IntPtr.Zero, IntPtr.Zero);

        var thread = _thread;
        if (thread is { IsAlive: true } && thread != Thread.CurrentThread)
            thread.Join(TimeSpan.FromSeconds(2));

        _thread = null;
        _threadId = 0;
    }

    ~GlobalRawInputHook()
    {
        lock (_gate) StopCore();
        _ready.Dispose();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            StopCore();
            _disposed = true;
            _ready.Dispose();
            GC.SuppressFinalize(this);
        }
    }

}