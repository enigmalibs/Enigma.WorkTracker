namespace Enigma.WorkTracker.Core.Reminders;

/// <summary>Why a task needs attention. The order of the kinds is the order the rules are tried in.</summary>
public enum ReminderKind
{
    TaskOverdue,
    TaskDueToday,
    TaskBlocked,
    TaskDueSoon,
    TaskHighPriority,
    TaskToTest,
    TaskWaitingStale,
}
