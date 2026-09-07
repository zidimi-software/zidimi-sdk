using Zidimi.UI.Wpf.Controls.MessageBox;

namespace Zidimi.UI.Wpf.Services.Dialogs;

public sealed class DialogService : IDialogService
{
    public Task ShowMessageAsync(
        string title,
        string message,
        Window? owner = null)
    {
        ZidimiMessageBox.Show(
            owner ?? Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        return Task.CompletedTask;
    }

    public Task<bool> ShowConfirmAsync(
        string title,
        string message,
        Window? owner = null)
    {
        var result = ZidimiMessageBox.Show(
            owner ?? Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        return Task.FromResult(result == MessageBoxResult.Yes);
    }

    public Task ShowErrorAsync(
        string title,
        string message,
        Window? owner = null)
    {
        ZidimiMessageBox.Show(
            owner ?? Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        return Task.CompletedTask;
    }
}
