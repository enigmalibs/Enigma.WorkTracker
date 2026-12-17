using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Dashboard page. A placeholder until the reminders are shown here.</summary>
public sealed class DashboardPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    public DashboardPageViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(() => Task.CompletedTask);
    }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
