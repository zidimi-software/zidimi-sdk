namespace Zidimi.Windows.Input;

/// <summary>Reports a managed exception that occurred while dispatching a low-level hook callback.</summary>
public sealed class GlobalHookErrorEventArgs : EventArgs
{
    public GlobalHookErrorEventArgs(Exception exception) => Exception = exception;
    public Exception Exception { get; }
}
