namespace Zidimi.Core.Commands;

/// <summary>Provides details about an exception raised while an asynchronous command was invoked through <see cref="System.Windows.Input.ICommand"/>.</summary>
public sealed class CommandExecutionFailedEventArgs : EventArgs
{
    public CommandExecutionFailedEventArgs(Exception exception)
    {
        Exception = exception ?? throw new ArgumentNullException(nameof(exception));
    }

    public Exception Exception { get; }
}
