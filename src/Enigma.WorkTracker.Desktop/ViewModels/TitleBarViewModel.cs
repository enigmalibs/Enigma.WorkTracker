using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;

namespace Enigma.WorkTracker.Desktop.ViewModels;

/// <summary>The buttons of the title bar: the light or dark theme, the About dialog and the Settings page.</summary>
public sealed class TitleBarViewModel : ObservableObject
{
    private readonly AppearanceSettingsViewModel _appearance;
    private readonly IThemeService _theme;
    private readonly IPageNavigator _navigator;

    public TitleBarViewModel(AppearanceSettingsViewModel appearance, IThemeService theme, IAboutDialogService about, IPageNavigator navigator)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(about);
        _appearance = appearance;
        _theme = theme;
        _navigator = navigator;
        SwitchThemeCommand = new RelayCommand(OnSwitchTheme);
        OpenAboutCommand = new AsyncRelayCommand(about.ShowAsync);
        OpenSettingsCommand = new RelayCommand(OnOpenSettings);
        theme.Changed += OnThemeChanged;
    }

    /// <summary>Whether the dark theme is on screen.</summary>
    public bool IsDark => _theme.IsDark;

    /// <summary>What <see cref="SwitchThemeCommand"/> does now.</summary>
    public string SwitchThemeText => IsDark ? "Switch to the light theme" : "Switch to the dark theme";

    /// <summary>
    /// Goes to the other theme than the one on screen, as if it was chosen on the Settings page: a system theme is
    /// then no longer followed.
    /// </summary>
    public RelayCommand SwitchThemeCommand { get; }

    /// <summary>Opens the About dialog: the version, the build and the copyright.</summary>
    public AsyncRelayCommand OpenAboutCommand { get; }

    public RelayCommand OpenSettingsCommand { get; }

    private void OnSwitchTheme() => _appearance.SelectedTheme = IsDark ? AppTheme.Light : AppTheme.Dark;

    private void OnOpenSettings() => _navigator.NavigateTo(AppPage.Settings);

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(SwitchThemeText));
    }
}
