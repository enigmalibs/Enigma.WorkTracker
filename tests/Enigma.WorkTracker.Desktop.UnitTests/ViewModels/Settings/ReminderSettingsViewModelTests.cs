using System.IO;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class ReminderSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new(new AppSettings { Reminders = new ReminderSettings { DueSoonDays = 3, WaitingStaleDays = 7 } });
    private readonly RecordingFeedback _feedback = new();
    private readonly ReminderSettingsViewModel _section;

    public ReminderSettingsViewModelTests() => _section = new ReminderSettingsViewModel(_settings, _feedback);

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

        Assert.True(_section.HasErrors);
        Assert.Equal(3, _settings.Current.Reminders.DueSoonDays);

        // The other value is still saved.
        _section.WaitingStaleDays = 10;
        Assert.Equal(new ReminderSettings { DueSoonDays = 3, WaitingStaleDays = 10 }, _settings.Current.Reminders);
    }

    [Fact]
    public void AFailedSave_IsShown()
    {
        _settings.SaveFailure = new IOException("disk full");

        _section.DueSoonDays = 5;

        Assert.Equal([_settings.SaveFailure], _feedback.Exceptions);
    }
}
