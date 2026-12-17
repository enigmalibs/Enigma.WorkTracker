using CommunityToolkit.Mvvm.Input;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// A page view model whose data F5 reloads. The window runs <see cref="RefreshCommand"/>, the command of the
/// page's Refresh button, so both share one "running" state.
/// </summary>
public interface IRefreshablePage
{
    IAsyncRelayCommand RefreshCommand { get; }
}
