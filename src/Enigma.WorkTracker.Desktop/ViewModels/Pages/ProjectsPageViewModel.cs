using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Projects page. A placeholder until projects and topics are shown here.</summary>
public sealed class ProjectsPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    public ProjectsPageViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(() => Task.CompletedTask);
    }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
