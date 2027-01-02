using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>The Appearance section of the Settings page: the theme, applied and saved at once. The title bar changes it too.</summary>
public sealed class AppearanceSettingsViewModel : ObservableObject, ISettingsSection
{
    private readonly IAppSettingsStore _settings;
    private readonly IThemeService _theme;
    private readonly IUserFeedback _feedback;
    private readonly bool _isLoaded;

    public AppearanceSettingsViewModel(IAppSettingsStore settings, IThemeService theme, IUserFeedback feedback)
    {
        _settings = settings;
        _theme = theme;
        _feedback = feedback;
        SelectedTheme = settings.Current.Theme;
        _isLoaded = true;
    }

    public IReadOnlyList<AppTheme> Themes { get; } = Enum.GetValues<AppTheme>();

    public AppTheme SelectedTheme
    {
        get;
        set
        {
            // Not compared with the saved theme: after a save that failed, going back to it must still be applied.
            if (SetProperty(ref field, value) && _isLoaded)
            {
                ApplyAsync(value).Observe(_feedback, "The theme could not be saved");
            }
        }
    }

    private async Task ApplyAsync(AppTheme theme)
    {
        _theme.Apply(theme);
        await _settings.SaveAsync(_settings.Current with { Theme = theme });
    }
}
