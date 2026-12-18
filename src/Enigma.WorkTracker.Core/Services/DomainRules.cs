using System;
using System.Collections.Generic;
using System.Globalization;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Field limits and normalization shared by the services.</summary>
internal static class DomainRules
{
    public const int NameMaxLength = 100;
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 20_000;
    public const int RequesterMaxLength = 200;
    public const int FollowUpDescriptionMaxLength = 500_000;
    public const int TagMaxLength = 40;
    public const int MaxTagsPerTask = 20;

    /// <summary>The earliest year a follow-up's date may have.</summary>
    public const int MinFollowUpYear = 1900;

    /// <summary>The latest year a follow-up's date may have.</summary>
    public const int MaxFollowUpYear = 2200;

    /// <summary>Trims the value; an empty result becomes <see langword="null"/>.</summary>
    public static string? TrimToNull(string? value)
    {
        string? trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Keeps the value as written; a blank one becomes <see langword="null"/>.</summary>
    public static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public static void RequireLength(List<string> errors, string label, string? value, int max, bool required)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (required)
            {
                errors.Add($"{label} is required.");
            }

            return;
        }

        if (value.Length > max)
        {
            errors.Add(string.Create(CultureInfo.InvariantCulture, $"{label} must be at most {max} characters."));
        }
    }

    /// <summary>
    /// Trims and lower-cases each tag, drops empty entries and duplicates (the first one stays) and keeps
    /// the order given. A tag with a comma or longer than <see cref="TagMaxLength"/>, and more than
    /// <see cref="MaxTagsPerTask"/> tags, are reported in <paramref name="errors"/>; nothing is thrown.
    /// </summary>
    public static IReadOnlyList<string> NormalizeTags(IEnumerable<string>? tags, List<string> errors)
    {
        List<string> normalized = [];
        if (tags is null)
        {
            return normalized;
        }

        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string? tag in tags)
        {
            string value = (tag ?? string.Empty).Trim().ToLowerInvariant();
            if (value.Length == 0 || !seen.Add(value))
            {
                continue;
            }

            if (value.Contains(',', StringComparison.Ordinal))
            {
                errors.Add($"The tag \"{value}\" must not contain a comma.");
                continue;
            }

            if (value.Length > TagMaxLength)
            {
                errors.Add(string.Create(CultureInfo.InvariantCulture, $"The tag \"{value}\" must be at most {TagMaxLength} characters."));
                continue;
            }

            normalized.Add(value);
        }

        if (normalized.Count > MaxTagsPerTask)
        {
            errors.Add(string.Create(CultureInfo.InvariantCulture, $"A task has at most {MaxTagsPerTask} tags."));
        }

        return normalized;
    }

    /// <summary>
    /// Returns <paramref name="value"/> as local wall-clock time (<see cref="DateTimeKind.Unspecified"/>),
    /// truncated to the minute for <see cref="FollowUpDatePrecision.Exact"/> and to the date otherwise.
    /// </summary>
    public static DateTime NormalizeOccurredAt(DateTime value, FollowUpDatePrecision precision)
        => precision == FollowUpDatePrecision.Exact
            ? new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified)
            : new DateTime(value.Year, value.Month, value.Day, 0, 0, 0, DateTimeKind.Unspecified);
}
