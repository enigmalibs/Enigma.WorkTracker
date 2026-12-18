using System.Globalization;
using System.Linq;
using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>Words for the counts of an export or an import.</summary>
public static class ExchangeText
{
    /// <summary>
    /// "1 project, 2 topics, 9 tasks and 1 follow-up": the zero counts left out, "and" before the last,
    /// "nothing" when every count is zero.
    /// </summary>
    public static string Describe(ExchangeCounts counts)
    {
        string[] parts =
        [
            .. new[] { (counts.Projects, "project"), (counts.Topics, "topic"), (counts.Tasks, "task"), (counts.FollowUps, "follow-up") }
                .Where(c => c.Item1 > 0)
                .Select(c => Count(c.Item1, c.Item2)),
        ];
        return parts.Length switch
        {
            0 => "nothing",
            1 => parts[0],
            _ => $"{string.Join(", ", parts[..^1])} and {parts[^1]}",
        };
    }

    /// <summary>"1 topic", "3 topics".</summary>
    public static string Count(int count, string noun)
        => string.Create(CultureInfo.CurrentCulture, $"{count} {noun}{(count == 1 ? string.Empty : "s")}");
}
