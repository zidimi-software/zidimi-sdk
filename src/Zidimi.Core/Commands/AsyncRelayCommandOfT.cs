using System.Diagnostics;
using System.Windows.Input;

namespace Zidimi.Core.Commands;

/// <summary>Generic asynchronous command with execution state tracking and cancellation support.</summary>
public class AsyncRelayCommand<T> : ICommand
{
    private readonly Func<T?, CancellationToken, Task> _execute;
    private readonly Predicate<T?>? _canExecute;
    private readonly Action<Exception>? _onException;
    private readonly AsyncCommandExecutor _executor = new();

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManagerShim.RequerySuggested += value;
        remove => CommandManagerShim.RequerySuggested -= value;
    }

    public event EventHandler<CommandExecutionFailedEventArgs>? ExecutionFailed;

    public bool IsExecuting => _executor.IsExecuting;

    public AsyncRelayCommand(Func<T?, Task> execute, Predicate<T?>? canExecute = null, Action<Exception>? onException = null)
        : this((param, _) => execute(param), canExecute, onException)
    {
    }

    public AsyncRelayCommand(Func<T?, CancellationToken, Task> execute, Predicate<T?>? canExecute = null, Action<Exception>? onException = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
        _onException = onException;
    }

    public bool CanExecute(object? parameter)
    {
        if (IsExecuting || !TryConvertParameter(parameter, out var converted))
            return false;

        return _canExecute?.Invoke(converted) ?? true;
    }

    public async void Execute(object? parameter)
    {
        if (!TryConvertParameter(parameter, out var converted))
            return;

        try
        {
            await ExecuteAsync(converted).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            ReportExecutionFailure(exception);
        }
    }

    public Task ExecuteAsync(T? parameter)
        => _executor.ExecuteAsync(ct => _execute(parameter, ct), _canExecute is null ? null : () => _canExecute(parameter), _onException);

    public void Cancel() => _executor.Cancel();

    public void RaiseCanExecuteChanged() => CommandManagerShim.InvalidateRequerySuggested();

    private static bool TryConvertParameter(object? parameter, out T? converted)
    {
        if (parameter is T value)
        {
            converted = value;
            return true;
        }

        if (parameter is null && (default(T) is null || typeof(T).IsValueType))
        {
            converted = default;
            return true;
        }

        converted = default;
        return false;
    }

    private void ReportExecutionFailure(Exception exception)
    {
        try
        {
            ExecutionFailed?.Invoke(this, new CommandExecutionFailedEventArgs(exception));
        }
        catch (Exception notificationException)
        {
            Trace.TraceError("An AsyncRelayCommand<T>.ExecutionFailed subscriber threw: {0}", notificationException);
        }

        if (ExecutionFailed is null)
            Trace.TraceError("Unhandled asynchronous command exception: {0}", exception);
    }
}
