using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class ShellSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new(new AppSettings
    {
        Theme = AppTheme.Dark,
        Shell = new ShellSettings { NavigationSide = NavigationBarSide.Right, ShowTitle = false },
    });

    private readonly RecordingFeedback _feedback = new();

    [Fact]
    public void Opening_ShowsTheSavedSettings_AndSavesNothing()
    {
        ShellSettingsViewModel section = new(_settings, _feedback);

        Assert.Equal(("Right", "Small icons", false, true), (section.SelectedSide?.Label, section.SelectedStyle?.Label, section.ShowTitle, section.ShowIcon));
        Assert.Equal((Dock.Right, NavigationDisplayMode.SmallIconWithTooltip), (section.Placement, section.DisplayMode));
        Assert.Equal(0, _settings.Saves);
    }

    [Fact]
    public void EveryChange_IsSaved_AndLeavesTheOtherSettingsAlone()
    {
        ShellSettingsViewModel section = new(_settings, _feedback);

        section.SelectedSide = section.Sides.Single(option => option.Value == NavigationBarSide.Bottom);
        section.SelectedStyle = section.Styles.Single(option => option.Value == NavigationBarStyle.LargeIconWithTooltip);
        section.ShowTitle = true;
        section.ShowIcon = false;
        section.ShowThemeButton = false;
        section.ShowAboutButton = false;
        section.ShowSettingsButton = false;
        section.ShowSettingsButton = false;

        ShellSettings expected = new()
        {
            NavigationSide = NavigationBarSide.Bottom,
            NavigationStyle = NavigationBarStyle.LargeIconWithTooltip,
            ShowTitle = true,
            ShowIcon = false,
            ShowThemeButton = false,
            ShowAboutButton = false,
            ShowSettingsButton = false,
        };
        Assert.Equal(new AppSettings { Theme = AppTheme.Dark, Shell = expected }, _settings.Current);
        Assert.Equal(7, _settings.Saves);
    }

    [Fact]
    public void EverySideAndStyle_HasItsOwnPlaceInTheWindow()
    {
        ShellSettingsViewModel section = new(_settings, _feedback);
        List<string?> changed = [];
        section.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        HashSet<Dock> placements = [];
        HashSet<NavigationDisplayMode> modes = [];

        foreach (var side in section.Sides)
        {
            section.SelectedSide = side;
            placements.Add(section.Placement);
        }

        foreach (var style in section.Styles)
        {
            section.SelectedStyle = style;
            modes.Add(section.DisplayMode);
        }

        Assert.Equal((Enum.GetValues<NavigationBarSide>().Length, Enum.GetValues<NavigationBarStyle>().Length), (placements.Count, modes.Count));
        Assert.Superset(new HashSet<string?> { nameof(section.Placement), nameof(section.DisplayMode) }, changed.ToHashSet());
    }

    [Fact]
    public void AListThatLosesItsSelection_ChangesNothing()
    {
        ShellSettingsViewModel section = new(_settings, _feedback);

        section.SelectedSide = null;
        section.SelectedStyle = null;

        Assert.Equal((Dock.Right, 0), (section.Placement, _settings.Saves));
    }

    [Fact]
    public void AFailedSave_IsShown_AndTheChoiceStays()
    {
        ShellSettingsViewModel section = new(_settings, _feedback);
        IOException failure = new("disk full");
        _settings.SaveFailure = failure;

        section.ShowIcon = false;

        Assert.False(section.ShowIcon);
        Assert.Equal("Error", Assert.Single(_feedback.Shown).Kind);
        Assert.Equal([failure], _feedback.Exceptions);
    }
}
