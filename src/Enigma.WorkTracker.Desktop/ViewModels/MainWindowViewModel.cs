using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;

namespace Enigma.WorkTracker.Desktop.ViewModels;

/// <summary>
/// The shell's ViewModel: exposes the title bar's buttons, the shell's settings, the navigation state bound by the rail and the content area,
/// the assistant panel beside every page, and F5's refresh of the current page.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel(TitleBarViewModel titleBar, ShellSettingsViewModel shell, INavigationService navigation, AssistantPanelViewModel assistant, AssistantLauncher launcher)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        TitleBar = titleBar;
        Shell = shell;
        Navigation = navigation;
        Assistant = assistant;
        RefreshCommand = new AsyncRelayCommand(OnRefreshAsync);
        launcher.Requested += (_, suggestedPrompt) => Assistant.Open(suggestedPrompt);
    }

    public TitleBarViewModel TitleBar { get; }

    /// <summary>What the window shows around the page, and where; the Settings page changes it.</summary>
    public ShellSettingsViewModel Shell { get; }

    public INavigationService Navigation { get; }

    public AssistantPanelViewModel Assistant { get; }

    /// <summary>Runs the current page's Refresh when it has one (<see cref="IRefreshablePage"/>); nothing otherwise.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    private Task OnRefreshAsync()
        => Navigation.CurrentPage?.DataContext is IRefreshablePage page && page.RefreshCommand.CanExecute(null)
            ? page.RefreshCommand.ExecuteAsync(null)
            : Task.CompletedTask;
}
