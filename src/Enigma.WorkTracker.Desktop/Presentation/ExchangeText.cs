using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>Words for the counts of an export or an import.</summary>
public static class ExchangeText
{
    /// <summary>"1 project, 2 topics, 9 tasks and 1 follow-up", or "nothing" when every count is zero.</summary>
    public static string Describe(ExchangeCounts counts)
        => counts.Total == 0
            ? "nothing"
            : Quantity.List([(counts.Projects, "project"), (counts.Topics, "topic"), (counts.Tasks, "task"), (counts.FollowUps, "follow-up")]);
}
