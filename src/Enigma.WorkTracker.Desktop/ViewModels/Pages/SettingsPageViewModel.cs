using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Settings page: one section ViewModel per settings area, and the way to the About dialog.</summary>
public sealed class SettingsPageViewModel : ObservableObject, INavigationViewModel
{
    public SettingsPageViewModel(SettingsSections sections, IAboutDialogService about)
    {
        Appearance = sections.Appearance;
        Storage = sections.Storage;
        Reminders = sections.Reminders;
        Assistant = sections.Assistant;
        SignIn = sections.SignIn;
        FileAccess = sections.FileAccess;
        OpenAboutCommand = new AsyncRelayCommand(about.ShowAsync);
    }

    public AppearanceSettingsViewModel Appearance { get; }

    public StorageSettingsViewModel Storage { get; }

    public ReminderSettingsViewModel Reminders { get; }

    public AssistantSettingsViewModel Assistant { get; }

    public AssistantSignInSettingsViewModel SignIn { get; }

    public AssistantFileAccessSettingsViewModel FileAccess { get; }

    /// <summary>Opens the About dialog: the version, the build and the copyright.</summary>
    public AsyncRelayCommand OpenAboutCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
