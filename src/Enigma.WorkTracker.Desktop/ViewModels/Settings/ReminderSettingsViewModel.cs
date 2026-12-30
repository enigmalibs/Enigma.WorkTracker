using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// The reminder thresholds. A valid change is saved once the typing pauses; the Dashboard uses it at its next load.
/// </summary>
public sealed class ReminderSettingsViewModel : ObservableValidator, ISettingsSection
{
    /// <summary>The pause after which a typed number is saved.</summary>
    internal static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(800);

    private readonly IAppSettingsStore _settings;
    private readonly IUserFeedback _feedback;
    private readonly UiTimer _typing;
    private bool _loading;

    public ReminderSettingsViewModel(IAppSettingsStore settings, IUserFeedback feedback, UiTimerFactory timers)
    {
        ArgumentNullException.ThrowIfNull(timers);
        _settings = settings;
        _feedback = feedback;
        _typing = timers.Create(() => CommitAsync().Observe(_feedback, "The reminder settings could not be saved"));

        _loading = true;
        ReminderSettings current = settings.Current.Reminders;
        DueSoonDays = current.DueSoonDays;
        WaitingStaleDays = current.WaitingStaleDays;
        _loading = false;
    }

    [Required(ErrorMessage = "Enter a number of days.")]
    [Range(1, 60, ErrorMessage = "Enter a value from 1 to 60.")]
    public int? DueSoonDays { get; set { if (SetProperty(ref field, value, true)) OnChanged(); } }

    [Required(ErrorMessage = "Enter a number of days.")]
    [Range(1, 60, ErrorMessage = "Enter a value from 1 to 60.")]
    public int? WaitingStaleDays { get; set { if (SetProperty(ref field, value, true)) OnChanged(); } }

    public async Task CommitAsync()
    {
        // Each save carries every valid value, so a quick succession of edits cannot lose one.
        ReminderSettings stored = _settings.Current.Reminders;
        ReminderSettings updated = new()
        {
            DueSoonDays = ValidOr(DueSoonDays, nameof(DueSoonDays), stored.DueSoonDays),
            WaitingStaleDays = ValidOr(WaitingStaleDays, nameof(WaitingStaleDays), stored.WaitingStaleDays),
        };

        if (updated == stored)
        {
            return;
        }

        await _settings.SaveAsync(_settings.Current with { Reminders = updated });
    }

    private void OnChanged()
    {
        if (!_loading)
        {
            _typing.StartOnce(TypingPause);
        }
    }

    private int ValidOr(int? value, string propertyName, int fallback)
        => value is { } days && !GetErrors(propertyName).GetEnumerator().MoveNext() ? days : fallback;
}
