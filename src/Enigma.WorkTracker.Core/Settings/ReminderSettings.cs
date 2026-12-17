namespace Enigma.WorkTracker.Core.Settings;

/// <summary>The thresholds of the reminder rules, in days.</summary>
public sealed record ReminderSettings
{
    /// <summary>A task due within this many days (after today) is "due soon".</summary>
    public int DueSoonDays { get; init; } = 3;

    /// <summary>A task waiting unchanged for at least this many days is "stale".</summary>
    public int WaitingStaleDays { get; init; } = 7;
}
