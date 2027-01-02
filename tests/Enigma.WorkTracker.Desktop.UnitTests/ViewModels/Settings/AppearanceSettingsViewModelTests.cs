using System.IO;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class AppearanceSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new(new AppSettings { Theme = AppTheme.Light });
    private readonly RecordingTheme _theme = new();
    private readonly RecordingFeedback _feedback = new();

    [Fact]
    public void Opening_ShowsTheSavedTheme_AndSavesNothing()
    {
        AppearanceSettingsViewModel section = new(_settings, _theme, _feedback);

        Assert.Equal(AppTheme.Light, section.SelectedTheme);
        Assert.Empty(_theme.Applied);
        Assert.Equal(0, _settings.Saves);
    }

    [Fact]
    public void AChoice_IsAppliedAndSaved()
    {
        AppearanceSettingsViewModel section = new(_settings, _theme, _feedback);

        section.SelectedTheme = AppTheme.Dark;

        Assert.Equal([AppTheme.Dark], _theme.Applied);
        Assert.Equal(AppTheme.Dark, _settings.Current.Theme);
    }

    [Fact]
    public void AFailedSave_IsShown()
    {
        AppearanceSettingsViewModel section = new(_settings, _theme, _feedback);
        IOException failure = new("disk full");
        _settings.SaveFailure = failure;

        section.SelectedTheme = AppTheme.Dark;

        Assert.Equal("Error", Assert.Single(_feedback.Shown).Kind);
        Assert.Equal([failure], _feedback.Exceptions);
    }

    [Fact]
    public void AfterAFailedSave_GoingBack_IsStillApplied()
    {
        AppearanceSettingsViewModel section = new(_settings, _theme, _feedback);
        _settings.SaveFailure = new IOException("disk full");

        section.SelectedTheme = AppTheme.Dark;
        section.SelectedTheme = AppTheme.Light;

        Assert.Equal([AppTheme.Dark, AppTheme.Light], _theme.Applied);
    }
}
