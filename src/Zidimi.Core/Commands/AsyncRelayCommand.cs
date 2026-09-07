using System.Diagnostics;
using System.Windows.Input;

namespace Zidimi.Core.Commands;

/// <summary>
/// An asynchronous command with execution state tracking and cancellation support.
/// Exceptions from explicit <see cref="ExecuteAsync"/> calls are propagated unless an exception handler was supplied;
/// exceptions from the <see cref="ICommand"/> entry point are surfaced through <see cref="ExecutionFailed"/>.
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<CancellationToken, Task> _execute;
    private readonly Func<bool>? _canExecute;
    private readonly Action<Exception>? _onException;
    private readonly AsyncCommandExecutor _executor = new();

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManagerShim.RequerySuggested += value;
        remove => CommandManagerShim.RequerySuggested -= value;
    }

    public event EventHandler<CommandExecutionFailedEventArgs>? ExecutionFailed;

    public bool IsExecuting => _executor.IsExecuting;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null, Action<Exception>? onException = null)
        : this(_ => execute(), canExecute, onException)
    {
    }

    public AsyncRelayCommand(Func<CancellationToken, Task> execute, Func<bool>? canExecute = null, Action<Exception>? onException = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
        _onException = onException;
    }

    public bool CanExecute(object? parameter) => !IsExecuting && (_canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter)
    {
        try
        {
            await ExecuteAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            ReportExecutionFailure(exception);
        }
    }

    public Task ExecuteAsync()
        => _executor.ExecuteAsync(_execute, _canExecute, _onException);

    public void Cancel() => _executor.Cancel();

    public void RaiseCanExecuteChanged() => CommandManagerShim.InvalidateRequerySuggested();

    private void ReportExecutionFailure(Exception exception)
    {
        try
        {
            ExecutionFailed?.Invoke(this, new CommandExecutionFailedEventArgs(exception));
        }
        catch (Exception notificationException)
        {
            Trace.TraceError("An AsyncRelayCommand.ExecutionFailed subscriber threw: {0}", notificationException);
        }

        if (ExecutionFailed is null)
            Trace.TraceError("Unhandled asynchronous command exception: {0}", exception);
    }
}
