using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// What the tool services share: parsing the model's text arguments, turning the services' errors into
/// <see cref="AssistantToolException"/>s, and shaping lists and values the same way in every result.
/// </summary>
internal static class ToolParsing
{
    /// <summary>The most items a list returns.</summary>
    public const int MaxListItems = 200;

    /// <summary>The most characters of a description in a list.</summary>
    public const int ListDescriptionLength = 300;

    public const string DateFormat = "yyyy-MM-dd";

    private const string DateTimeFormat = "yyyy-MM-dd'T'HH:mm";

    private static readonly string[] OccurredAtFormats = [DateTimeFormat, "yyyy-MM-dd HH:mm"];

    /// <summary>Matches an enum name case-insensitively, ignoring <c>_</c>, <c>-</c> and spaces (<c>to_test</c> → <c>ToTest</c>).</summary>
    public static TEnum ParseEnum<TEnum>(string value, string label)
        where TEnum : struct, Enum
    {
        string key = Normalize(value);
        foreach (TEnum candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(Normalize(candidate.ToString()), key, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        throw new AssistantToolException($"Unknown {label} '{value}'. Valid values: {string.Join(", ", Enum.GetNames<TEnum>())}.");

        static string Normalize(string text) => string.Concat(text.Where(c => c is not ('_' or '-') && !char.IsWhiteSpace(c)));
    }

    public static Guid ParseId(string? value, string label)
        => Guid.TryParse(value?.Trim(), out Guid id) ? id : throw new AssistantToolException($"'{value}' is not a valid {label} id.");

    public static DateOnly ParseDate(string value, string label)
        => DateOnly.TryParseExact(value.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : throw new AssistantToolException($"'{value}' is not a valid {label}: use the format yyyy-MM-dd.");

    /// <summary>
    /// A follow-up's local date, with its time when given: <c>yyyy-MM-dd</c>, <c>yyyy-MM-ddTHH:mm</c> or
    /// <c>yyyy-MM-dd HH:mm</c>.
    /// </summary>
    public static (DateOnly Date, TimeOnly? Time) ParseOccurredAt(string value, string label)
    {
        string text = value.Trim();
        if (DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return (date, null);
        }

        if (DateTime.TryParseExact(text, OccurredAtFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime))
        {
            return (DateOnly.FromDateTime(dateTime), TimeOnly.FromDateTime(dateTime));
        }

        throw new AssistantToolException($"'{value}' is not a valid {label}: use yyyy-MM-dd for a day, or yyyy-MM-ddTHH:mm for a local date and time.");
    }

    /// <summary><c>yyyy-MM-ddTHH:mm</c> when the time is known (<see cref="FollowUpDatePrecision.Exact"/>), <c>yyyy-MM-dd</c> otherwise.</summary>
    public static string FormatOccurredAt(DateTime occurredAt, FollowUpDatePrecision precision)
        => occurredAt.ToString(precision == FollowUpDatePrecision.Exact ? DateTimeFormat : DateFormat, CultureInfo.InvariantCulture);

    /// <summary>Turns the services' validation and not-found errors into <see cref="AssistantToolException"/>s.</summary>
    public static async Task<T> GuardAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (DomainValidationException error)
        {
            throw new AssistantToolException(error.Message, error);
        }
        catch (KeyNotFoundException error)
        {
            throw new AssistantToolException(error.Message, error);
        }
    }

    /// <summary>At most <paramref name="max"/> items of <paramref name="source"/>, with how many matched.</summary>
    public static ListResult<TDto> ToList<TSource, TDto>(IEnumerable<TSource> source, Func<TSource, TDto> map, int max = MaxListItems)
    {
        List<TSource> all = [.. source];
        return new ListResult<TDto>([.. all.Take(max).Select(map)], all.Count, all.Count > max);
    }

    /// <summary>The text cut to <see cref="ListDescriptionLength"/> characters, the last one an ellipsis.</summary>
    public static string? Cut(string? text)
        => IsCut(text) ? string.Concat(text.AsSpan(0, ListDescriptionLength - 1), "…") : text;

    public static bool IsCut(string? text) => text is { Length: > ListDescriptionLength };

    public static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    public static string Id(Guid id) => id.ToString("D");

    public static string? Date(DateOnly? date) => date?.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static string Timestamp(DateTimeOffset value) => value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
