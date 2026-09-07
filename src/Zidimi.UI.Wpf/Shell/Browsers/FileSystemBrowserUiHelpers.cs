using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zidimi.UI.Wpf.Shell.Localization;

namespace Zidimi.UI.Wpf.Shell.Browsers;

/// <summary>Shared WPF-only helpers used by the two filesystem browser presentations.</summary>
internal static class FileSystemBrowserUiHelpers
{

    /// <summary>Runs an async WPF event operation without allowing exceptions to escape through async void.</summary>
    internal static async void RunAsync(Func<Task> operation, Action<Exception>? onError = null)
    {
        try
        {
            await operation().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            if (onError is not null)
                onError(exception);
            else
                Trace.TraceError("Unhandled WPF browser event exception: {0}", exception);
        }
    }

    internal static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    internal static TreeViewItem? FindSelectedContainer(ItemsControl parent)
    {
        foreach (var item in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(item) is not TreeViewItem container)
                continue;

            if (container.IsSelected)
                return container;

            var nested = FindSelectedContainer(container);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    internal static void CopySelectionToClipboard(IReadOnlyCollection<string> checkedPaths, string? selectedPath)
    {
        string text = checkedPaths.Count > 0
            ? string.Join(Environment.NewLine, checkedPaths)
            : selectedPath ?? string.Empty;

        if (string.IsNullOrWhiteSpace(text))
            return;

        try
        {
            Clipboard.SetText(text);
        }
        catch (ExternalException exception)
        {
            ShowShellError(ShellLocalization.Format(
                "Lng.Shell.CopyFailed",
                "Failed to copy to the clipboard: {0}",
                exception.Message));
        }
    }

    internal static void ShowShellError(string message)
    {
        MessageBox.Show(
            message,
            ShellLocalization.Get("Lng.Shell.ErrorTitle", "Error"),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
