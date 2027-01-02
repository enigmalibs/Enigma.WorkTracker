using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// The Shell section of the Settings page: the navigation bar and the title bar. The window is bound to this object, so
/// a change shows at once; it is saved at once too.
/// </summary>
public sealed class ShellSettingsViewModel : ObservableObject, ISettingsSection
{
    private readonly IAppSettingsStore _settings;
    private readonly IUserFeedback _feedback;

    // Every property reads and replaces this one value: it is what is saved.
    private ShellSettings _shell;

    public ShellSettingsViewModel(IAppSettingsStore settings, IUserFeedback feedback)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _feedback = feedback;
        _shell = settings.Current.Shell;
    }

    public IReadOnlyList<EditorOption<NavigationBarSide>> Sides { get; } =
    [
        new(NavigationBarSide.Left, "Left"),
        new(NavigationBarSide.Right, "Right"),
        new(NavigationBarSide.Top, "Top"),
        new(NavigationBarSide.Bottom, "Bottom"),
    ];

    public IReadOnlyList<EditorOption<NavigationBarStyle>> Styles { get; } =
    [
        new(NavigationBarStyle.SmallIconWithTooltip, "Small icons"),
        new(NavigationBarStyle.SmallIconWithTitle, "Small icons with names"),
        new(NavigationBarStyle.LargeIconWithTooltip, "Large icons"),
        new(NavigationBarStyle.LargeIconWithTitle, "Large icons with names"),
    ];

    public EditorOption<NavigationBarSide>? SelectedSide
    {
        get => Sides.FirstOrDefault(option => option.Value == _shell.NavigationSide);
        set
        {
            if (value is not null)
            {
                Change(_shell with { NavigationSide = value.Value });
                OnPropertyChanged(nameof(Placement));
            }
        }
    }

    public EditorOption<NavigationBarStyle>? SelectedStyle
    {
        get => Styles.FirstOrDefault(option => option.Value == _shell.NavigationStyle);
        set
        {
            if (value is not null)
            {
                Change(_shell with { NavigationStyle = value.Value });
                OnPropertyChanged(nameof(DisplayMode));
            }
        }
    }

    public bool ShowIcon
    {
        get => _shell.ShowIcon;
        set => Change(_shell with { ShowIcon = value });
    }

    public bool ShowTitle
    {
        get => _shell.ShowTitle;
        set => Change(_shell with { ShowTitle = value });
    }

    public bool ShowThemeButton
    {
        get => _shell.ShowThemeButton;
        set => Change(_shell with { ShowThemeButton = value });
    }

    public bool ShowAboutButton
    {
        get => _shell.ShowAboutButton;
        set => Change(_shell with { ShowAboutButton = value });
    }

    public bool ShowSettingsButton
    {
        get => _shell.ShowSettingsButton;
        set => Change(_shell with { ShowSettingsButton = value });
    }

    /// <summary><see cref="SelectedSide"/> as the window takes it.</summary>
    public Dock Placement => _shell.NavigationSide switch
    {
        NavigationBarSide.Right => Dock.Right,
        NavigationBarSide.Top => Dock.Top,
        NavigationBarSide.Bottom => Dock.Bottom,
        _ => Dock.Left,
    };

    /// <summary><see cref="SelectedStyle"/> as the navigation bar takes it.</summary>
    public NavigationDisplayMode DisplayMode => _shell.NavigationStyle switch
    {
        NavigationBarStyle.SmallIconWithTitle => NavigationDisplayMode.SmallIconWithTitleBeside,
        NavigationBarStyle.LargeIconWithTooltip => NavigationDisplayMode.LargeIconWithTooltip,
        NavigationBarStyle.LargeIconWithTitle => NavigationDisplayMode.LargeIconWithTitleBelow,
        _ => NavigationDisplayMode.SmallIconWithTooltip,
    };

    private void Change(ShellSettings shell, [CallerMemberName] string? property = null)
    {
        if (shell == _shell)
        {
            return;
        }

        _shell = shell;
        OnPropertyChanged(property);
        _settings.SaveAsync(_settings.Current with { Shell = shell }).Observe(_feedback, "The shell settings could not be saved");
    }
}
