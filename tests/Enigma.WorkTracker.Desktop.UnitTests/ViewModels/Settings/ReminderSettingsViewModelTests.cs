using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class ReminderSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new(new AppSettings { Reminders = new ReminderSettings { DueSoonDays = 3, WaitingStaleDays = 7 } });
    private readonly RecordingFeedback _feedback = new();
    private readonly ReminderSettingsViewModel _section;

    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();

    public ReminderSettingsViewModelTests()
        => _section = new ReminderSettingsViewModel(_settings, _feedback, new UiTimerFactory(_time, _dispatcher));

    [Fact]
    public void Opening_ShowsTheSavedValues_AndSavesNothing()
    {
        Assert.Equal((3, 7), (_section.DueSoonDays, _section.WaitingStaleDays));
        Assert.Equal(0, _settings.Saves);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    public void AValidValue_IsSaved(int days)
    {
        _section.DueSoonDays = days;
        Pause();

        Assert.False(_section.HasErrors);
        Assert.Equal(new ReminderSettings { DueSoonDays = days, WaitingStaleDays = 7 }, _settings.Current.Reminders);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    [InlineData(null)]
    public void AnInvalidValue_IsShown_AndNotSaved(int? days)
    {
        _section.DueSoonDays = days;
        Pause();

        Assert.True(_section.HasErrors);
        Assert.Equal(3, _settings.Current.Reminders.DueSoonDays);

        // The other value is still saved.
        _section.WaitingStaleDays = 10;
        Pause();
        Assert.Equal(new ReminderSettings { DueSoonDays = 3, WaitingStaleDays = 10 }, _settings.Current.Reminders);
    }

    [Fact]
    public void AFailedSave_IsShown()
    {
        _settings.SaveFailure = new IOException("disk full");

        _section.DueSoonDays = 5;
        Pause();

        Assert.Equal([_settings.SaveFailure], _feedback.Exceptions);
    }

    [Fact]
    public async Task ATypedNumber_IsSavedOnce_AfterAPause_OrWhenThePageIsLeft()
    {
        _section.DueSoonDays = 1;
        Pass(ReminderSettingsViewModel.TypingPause / 2);
        _section.DueSoonDays = 14;
        Pass(ReminderSettingsViewModel.TypingPause / 2);
        Assert.Equal(0, _settings.Saves);

        Pass(ReminderSettingsViewModel.TypingPause / 2);
        Assert.Equal((1, 14), (_settings.Saves, _settings.Current.Reminders.DueSoonDays));

        _section.WaitingStaleDays = 21;
        await _section.CommitAsync();
        Assert.Equal((2, 21), (_settings.Saves, _settings.Current.Reminders.WaitingStaleDays));

        Pause();
        Assert.Equal(2, _settings.Saves);
    }

    private void Pause() => Pass(ReminderSettingsViewModel.TypingPause);

    private void Pass(TimeSpan time)
    {
        _time.Advance(time);
        _dispatcher.Run();
    }
}
