using System.IO;
using System.Windows.Media;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Shell.Icons;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

public partial class FileSystemTreeItem
{
    private void RunOnUi(Action action)
    {
        var dispatcher = _dispatcher ?? Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.HasShutdownStarted)
            dispatcher.BeginInvoke(action, DispatcherPriority.Background);
        else
            action();
    }

    private Task RunOnUiAsync(Action action)
    {
        var dispatcher = _dispatcher ?? Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted)
        {
            action();
            return Task.CompletedTask;
        }

        return dispatcher.InvokeAsync(action, DispatcherPriority.Background).Task;
    }

    private void CancelCurrentLoad()
    {
        try
        {
            _loadCancellation?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // A completed load may race with refresh/disposal.
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        _loadVersion++;
        CancelCurrentLoad();
        _loadCancellation?.Dispose();
        _loadCancellation = null;

        _watcher.Dispose();

        foreach (var child in Children)
        {
            if (ReferenceEquals(child, _dummyChild))
                continue;

            child.CheckChanged -= ForwardChildCheckChanged;
            child.Dispose();
        }

        Children.Clear();
        Parent = null;
    }


    private static bool IsRecoverableFileSystemError(Exception exception)
        => exception is UnauthorizedAccessException
            or IOException
            or System.Security.SecurityException
            or ArgumentException
            or NotSupportedException;
}
