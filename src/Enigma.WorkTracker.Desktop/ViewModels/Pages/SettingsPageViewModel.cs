using System;
using System.Collections.Generic;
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
    public SettingsPageViewModel(IEnumerable<ISettingsSection> sections, IAboutDialogService about)
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(about);
        Sections = [.. sections];
        OpenAboutCommand = new AsyncRelayCommand(about.ShowAsync);
    }

    /// <summary>The sections, from the top of the page down.</summary>
    public IReadOnlyList<ISettingsSection> Sections { get; }

    /// <summary>Opens the About dialog: the version, the build and the copyright.</summary>
    public AsyncRelayCommand OpenAboutCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
