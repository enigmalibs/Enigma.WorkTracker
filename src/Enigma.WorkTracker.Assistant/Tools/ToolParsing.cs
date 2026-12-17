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

    /// <summary>At most <see cref="MaxListItems"/> items of <paramref name="source"/>, with how many matched.</summary>
    public static ListResult<TDto> ToList<TSource, TDto>(IEnumerable<TSource> source, Func<TSource, TDto> map)
    {
        List<TSource> all = [.. source];
        return new ListResult<TDto>([.. all.Take(MaxListItems).Select(map)], all.Count, all.Count > MaxListItems);
    }

    /// <summary>The text cut to <see cref="ListDescriptionLength"/> characters, the last one an ellipsis.</summary>
    public static string? Cut(string? text)
        => IsCut(text) ? string.Concat(text.AsSpan(0, ListDescriptionLength - 1), "…") : text;

    public static bool IsCut(string? text) => text is { Length: > ListDescriptionLength };

    public static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    public static string Id(Guid id) => id.ToString("D");

    public static string? Date(DateOnly? date) => date?.ToString(DateFormat, CultureInfo.InvariantCulture);
}
