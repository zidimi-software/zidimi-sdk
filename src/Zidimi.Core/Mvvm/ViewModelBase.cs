namespace Zidimi.Core.Mvvm;

/// <summary>
/// Foundation ViewModel for all Zidimi application view models, providing busy tracking, title, and status management.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private string _title = string.Empty;
    private bool _isBusy;
    private string _busyMessage = string.Empty;
    private double _progress;
    private bool _isIndeterminate = true;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string BusyMessage
    {
        get => _busyMessage;
        set => SetProperty(ref _busyMessage, value);
    }

    public double Progress
    {
        get => _progress;
        set => SetProperty(ref _progress, value);
    }

    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set => SetProperty(ref _isIndeterminate, value);
    }

    public virtual Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    protected IDisposable SetBusyScope(string message = "Loading...", bool indeterminate = true)
    {
        IsBusy = true;
        BusyMessage = message;
        IsIndeterminate = indeterminate;
        return new BusyScope(() =>
        {
            IsBusy = false;
            BusyMessage = string.Empty;
            Progress = 0;
            IsIndeterminate = true;
        });
    }

    private sealed class BusyScope(Action onDispose) : IDisposable
    {
        private int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                onDispose();
        }
    }
}
