namespace Enigma.WorkTracker.Core.Domain;

/// <summary>How much of a follow-up's <see cref="FollowUp.OccurredAt"/> is known.</summary>
public enum FollowUpDatePrecision
{
    /// <summary>The date and the time are known; seconds and below are zero.</summary>
    Exact,

    /// <summary>The date is known, the time is not; the time is <c>00:00</c>.</summary>
    Day,

    /// <summary>The date is an estimate; the time is <c>00:00</c>.</summary>
    Approximate,
}
