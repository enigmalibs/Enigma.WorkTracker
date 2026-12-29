namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>How urgent a reminder is; <see cref="Critical"/> sorts first.</summary>
public enum ReminderSeverity
{
    Critical,
    High,
    Medium,
    Low,
}
