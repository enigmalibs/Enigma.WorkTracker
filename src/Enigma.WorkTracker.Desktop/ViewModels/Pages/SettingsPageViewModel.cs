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
    private readonly IUserFeedback _feedback;

    public SettingsPageViewModel(IEnumerable<ISettingsSection> sections, IAboutDialogService about, IUserFeedback feedback)
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(about);
        _feedback = feedback;
        Sections = [.. sections];
        OpenAboutCommand = new AsyncRelayCommand(about.ShowAsync);
    }

    /// <summary>The sections, from the top of the page down.</summary>
    public IReadOnlyList<ISettingsSection> Sections { get; }

    /// <summary>Opens the About dialog: the version, the build and the copyright.</summary>
    public AsyncRelayCommand OpenAboutCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync()
    {
        CommitAsync().Observe(_feedback, "The settings could not be saved");
        return Task.FromResult(true);
    }

    /// <summary>Saves what was typed and is not saved yet: the page is left, or the application ends.</summary>
    public async Task CommitAsync()
    {
        // One after the other: each writes the whole settings with its own part changed.
        foreach (ISettingsSection section in Sections)
        {
            await section.CommitAsync();
        }
    }
}
