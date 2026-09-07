namespace Zidimi.Core.Common;

/// <summary>
/// Thread-safe base implementation of IDisposable and IAsyncDisposable.
/// </summary>
public abstract class DisposableBase : IDisposable, IAsyncDisposable
{
    private int _isDisposed;

    public bool IsDisposed => Volatile.Read(ref _isDisposed) == 1;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            await DisposeAsyncCore().ConfigureAwait(false);
            Dispose(false);
            GC.SuppressFinalize(this);
        }
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    protected virtual ValueTask DisposeAsyncCore()
    {
        return ValueTask.CompletedTask;
    }
}
