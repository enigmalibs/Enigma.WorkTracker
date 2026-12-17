using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>The Appearance section of the Settings page: the theme, applied and saved at once.</summary>
public sealed class AppearanceSettingsViewModel : ObservableObject
{
    private readonly IAppSettingsStore _settings;
    private readonly IThemeService _theme;
    private readonly IUserFeedback _feedback;

    public AppearanceSettingsViewModel(IAppSettingsStore settings, IThemeService theme, IUserFeedback feedback)
    {
        _settings = settings;
        _theme = theme;
        _feedback = feedback;
        SelectedTheme = settings.Current.Theme;
    }

    public IReadOnlyList<AppTheme> Themes { get; } = Enum.GetValues<AppTheme>();

    public AppTheme SelectedTheme
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && value != _settings.Current.Theme)
            {
                _ = ApplyAsync(value);
            }
        }
    }

    private async Task ApplyAsync(AppTheme theme)
    {
        try
        {
            _theme.Apply(theme);
            await _settings.SaveAsync(_settings.Current with { Theme = theme });
        }
        catch (Exception exception)
        {
            _feedback.Error($"The theme could not be saved: {exception.Message}", exception);
        }
    }
}
