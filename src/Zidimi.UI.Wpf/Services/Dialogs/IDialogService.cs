namespace Zidimi.UI.Wpf.Services.Dialogs;

public interface IDialogService
{
    Task ShowMessageAsync(
        string title,
        string message,
        Window? owner = null);

    Task<bool> ShowConfirmAsync(
        string title,
        string message,
        Window? owner = null);

    Task ShowErrorAsync(
        string title,
        string message,
        Window? owner = null);
}
