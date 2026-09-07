namespace Zidimi.Core.Mvvm;

public interface INavigationAware
{
    Task OnNavigatedToAsync(
        object? parameter = null,
        CancellationToken cancellationToken = default);

    Task OnNavigatingFromAsync(
        CancellationToken cancellationToken = default);
}
