using System.Diagnostics;

namespace Zidimi.Core.Commands;

/// <summary>Shared concurrency/cancellation lifecycle used by typed and untyped async commands.</summary>
internal sealed class AsyncCommandExecutor
{
    private CancellationTokenSource? _cts;
    private int _executionState;

    internal bool IsExecuting => Volatile.Read(ref _executionState) != 0;

    internal async Task ExecuteAsync(
        Func<CancellationToken, Task> execute,
        Func<bool>? canExecute,
        Action<Exception>? onException)
    {
        if (!(canExecute?.Invoke() ?? true))
            return;

        if (Interlocked.CompareExchange(ref _executionState, 1, 0) != 0)
            return;

        CommandManagerShim.InvalidateRequerySuggested();
        var cts = new CancellationTokenSource();
        Volatile.Write(ref _cts, cts);

        try
        {
            await execute(cts.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // User-requested cancellation is a normal command outcome.
        }
        catch (Exception exception)
        {
            if (onException is not null)
            {
                onException(exception);
                return;
            }

            throw;
        }
        finally
        {
            Interlocked.CompareExchange(ref _cts, null, cts);
            cts.Dispose();
            Volatile.Write(ref _executionState, 0);
            CommandManagerShim.InvalidateRequerySuggested();
        }
    }

    internal void Cancel()
    {
        var cts = Volatile.Read(ref _cts);
        if (cts is null)
            return;

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            Trace.TraceError("Async command cancellation raced with command disposal.");
        }
    }
}
