using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels;

public sealed class TitleBarViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new();
    private readonly RecordingTheme _theme = new();
    private readonly FakePageNavigator _navigator = new();
    private readonly CountingAbout _about = new();
    private readonly AppearanceSettingsViewModel _appearance;
    private readonly TitleBarViewModel _titleBar;

    public TitleBarViewModelTests()
    {
        _appearance = new AppearanceSettingsViewModel(_settings, _theme, new RecordingFeedback());
        _titleBar = new TitleBarViewModel(_appearance, _theme, _about, _navigator);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, AppTheme.Dark)]
    [InlineData(false, AppTheme.Dark, AppTheme.Light)]
    public void FromTheSystemsTheme_EachSwitch_GoesToTheOtherOne_AndIsSaved(bool systemIsDark, AppTheme first, AppTheme second)
    {
        _theme.SystemIsDark = systemIsDark;

        _titleBar.SwitchThemeCommand.Execute(null);
        Assert.Equal((first, first), (_settings.Current.Theme, _appearance.SelectedTheme));

        _titleBar.SwitchThemeCommand.Execute(null);
        Assert.Equal((second, second), (_settings.Current.Theme, _appearance.SelectedTheme));
        Assert.Equal([first, second], _theme.Applied);
    }

    [Fact]
    public void TheButton_SaysWhatItDoes_AlsoAfterTheSystemChanged()
    {
        List<string?> changed = [];
        _titleBar.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.Equal((false, "Switch to the dark theme"), (_titleBar.IsDark, _titleBar.SwitchThemeText));

        _theme.ChangeSystem(isDark: true);

        Assert.Equal((true, "Switch to the light theme"), (_titleBar.IsDark, _titleBar.SwitchThemeText));
        Assert.Equal([nameof(TitleBarViewModel.IsDark), nameof(TitleBarViewModel.SwitchThemeText)], changed);
    }

    [Fact]
    public async Task AboutAndSettings_AreOpened()
    {
        await _titleBar.OpenAboutCommand.ExecuteAsync(null);
        _titleBar.OpenSettingsCommand.Execute(null);

        Assert.Equal(1, _about.Shown);
        Assert.Equal(["Settings"], _navigator.Visited);
    }

    private sealed class CountingAbout : IAboutDialogService
    {
        public int Shown { get; private set; }

        public Task ShowAsync(CancellationToken cancellationToken = default)
        {
            Shown++;
            return Task.CompletedTask;
        }
    }
}
