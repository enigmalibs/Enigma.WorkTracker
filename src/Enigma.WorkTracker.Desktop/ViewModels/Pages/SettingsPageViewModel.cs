using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>The Settings page: one section ViewModel per settings area.</summary>
public sealed class SettingsPageViewModel : ObservableObject, INavigationViewModel
{
    public SettingsPageViewModel(SettingsSections sections)
    {
        Appearance = sections.Appearance;
        Storage = sections.Storage;
        Reminders = sections.Reminders;
        Assistant = sections.Assistant;
        FileAccess = sections.FileAccess;
    }

    public AppearanceSettingsViewModel Appearance { get; }

    public StorageSettingsViewModel Storage { get; }

    public ReminderSettingsViewModel Reminders { get; }

    public AssistantSettingsViewModel Assistant { get; }

    public AssistantFileAccessSettingsViewModel FileAccess { get; }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
