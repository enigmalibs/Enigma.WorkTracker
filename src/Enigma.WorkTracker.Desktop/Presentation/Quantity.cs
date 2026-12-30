using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>Counts in words. The nouns are regular: their plural is an "s".</summary>
public static class Quantity
{
    /// <summary>"1 topic", "3 topics".</summary>
    public static string Of(int count, string noun)
        => string.Create(CultureInfo.CurrentCulture, $"{count} {noun}{(count == 1 ? string.Empty : "s")}");

    /// <summary>"3 topics, 12 tasks and 1 follow-up": the zero counts left out, empty when every count is zero.</summary>
    public static string List(IEnumerable<(int Count, string Noun)> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        string[] parts = [.. counts.Where(item => item.Count > 0).Select(item => Of(item.Count, item.Noun))];
        return parts.Length < 2 ? string.Concat(parts) : $"{string.Join(", ", parts[..^1])} and {parts[^1]}";
    }
}
