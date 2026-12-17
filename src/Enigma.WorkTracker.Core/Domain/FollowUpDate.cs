using System;

namespace Enigma.WorkTracker.Core.Domain;

/// <summary>
/// How a follow-up's date is entered and shown, in one place: the editor, the timeline and the assistant
/// must agree on it.
/// </summary>
public static class FollowUpDate
{
    /// <summary>
    /// The stored date and precision for what the user entered: an approximate date is
    /// <see cref="FollowUpDatePrecision.Approximate"/> at <c>00:00</c> whatever the time; otherwise a time
    /// gives <see cref="FollowUpDatePrecision.Exact"/> at that time, and no time
    /// <see cref="FollowUpDatePrecision.Day"/> at <c>00:00</c>.
    /// </summary>
    public static (DateTime OccurredAt, FollowUpDatePrecision Precision) Compose(DateOnly date, TimeOnly? time, bool approximate)
    {
        if (approximate)
        {
            return (date.ToDateTime(TimeOnly.MinValue), FollowUpDatePrecision.Approximate);
        }

        return time is { } known
            ? (date.ToDateTime(known), FollowUpDatePrecision.Exact)
            : (date.ToDateTime(TimeOnly.MinValue), FollowUpDatePrecision.Day);
    }

    /// <summary>
    /// <see cref="FollowUpDatePrecision.Exact"/>: the short date and short time (<c>"g"</c>);
    /// <see cref="FollowUpDatePrecision.Day"/>: the short date (<c>"d"</c>);
    /// <see cref="FollowUpDatePrecision.Approximate"/>: <c>"≈ "</c> and the short date.
    /// </summary>
    public static string Format(DateTime occurredAt, FollowUpDatePrecision precision, IFormatProvider culture) => precision switch
    {
        FollowUpDatePrecision.Exact => occurredAt.ToString("g", culture),
        FollowUpDatePrecision.Day => occurredAt.ToString("d", culture),
        FollowUpDatePrecision.Approximate => "≈ " + occurredAt.ToString("d", culture),
        _ => throw new ArgumentOutOfRangeException(nameof(precision), precision, "Unknown follow-up date precision."),
    };
}
