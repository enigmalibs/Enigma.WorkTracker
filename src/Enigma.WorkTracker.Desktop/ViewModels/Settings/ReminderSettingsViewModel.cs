using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>The reminder thresholds. A valid change is saved at once; the Dashboard uses it at its next load.</summary>
public sealed class ReminderSettingsViewModel : ObservableValidator
{
    private readonly IAppSettingsStore _settings;
    private readonly IUserFeedback _feedback;
    private bool _loading;

    public ReminderSettingsViewModel(IAppSettingsStore settings, IUserFeedback feedback)
    {
        _settings = settings;
        _feedback = feedback;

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

    private void OnChanged()
    {
        if (!_loading)
        {
            _ = SaveAsync();
        }
    }

    private async Task SaveAsync()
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

        try
        {
            await _settings.SaveAsync(_settings.Current with { Reminders = updated });
        }
        catch (Exception exception)
        {
            _feedback.Error($"The reminder settings could not be saved: {exception.Message}", exception);
        }
    }

    private int ValidOr(int? value, string propertyName, int fallback)
        => value is { } days && !GetErrors(propertyName).GetEnumerator().MoveNext() ? days : fallback;
}
