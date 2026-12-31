using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage.Sql;

/// <summary>
/// Converts domain records to rows of simple types and back: GUIDs as <c>D</c> strings, enums by name,
/// timestamps as UTC ISO-8601 strings with milliseconds, dates as <c>yyyy-MM-dd</c>, local date-times as
/// <c>yyyy-MM-dd'T'HH:mm</c>, booleans as 0/1, tags as a JSON array, a missing kind as General.
/// </summary>
internal static class RowMapper
{
    public const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    public const string DateFormat = "yyyy-MM-dd";
    public const string LocalDateTimeFormat = "yyyy-MM-dd'T'HH:mm";

    // Accented letters stay readable in the column; the default encoder would write \u00E9.
    private static readonly JsonSerializerOptions TagOptions = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public static ProjectRow ToRow(Project project) => new()
    {
        Id = FromGuid(project.Id),
        Name = project.Name,
        Description = project.Description,
        SortOrder = project.SortOrder,
        IsArchived = FromBool(project.IsArchived),
        CreatedAt = FromTimestamp(project.CreatedAt),
        UpdatedAt = FromTimestamp(project.UpdatedAt),
    };

    public static Project ToDomain(ProjectRow row) => new()
    {
        Id = ToGuid(row.Id),
        Name = row.Name,
        Description = row.Description,
        SortOrder = row.SortOrder,
        IsArchived = ToBool(row.IsArchived),
        CreatedAt = ToTimestamp(row.CreatedAt),
        UpdatedAt = ToTimestamp(row.UpdatedAt),
    };

    public static TopicRow ToRow(Topic topic) => new()
    {
        Id = FromGuid(topic.Id),
        ProjectId = FromGuid(topic.ProjectId),
        Name = topic.Name,
        Description = topic.Description,
        SortOrder = topic.SortOrder,
        IsArchived = FromBool(topic.IsArchived),
        CreatedAt = FromTimestamp(topic.CreatedAt),
        UpdatedAt = FromTimestamp(topic.UpdatedAt),
    };

    public static Topic ToDomain(TopicRow row) => new()
    {
        Id = ToGuid(row.Id),
        ProjectId = ToGuid(row.ProjectId),
        Name = row.Name,
        Description = row.Description,
        SortOrder = row.SortOrder,
        IsArchived = ToBool(row.IsArchived),
        CreatedAt = ToTimestamp(row.CreatedAt),
        UpdatedAt = ToTimestamp(row.UpdatedAt),
    };

    public static TaskItemRow ToRow(TaskItem task) => new()
    {
        Id = FromGuid(task.Id),
        TopicId = FromGuid(task.TopicId),
        Title = task.Title,
        Description = task.Description,
        Status = FromEnum(task.Status),
        Priority = FromEnum(task.Priority),
        Requester = task.Requester,
        DueDate = FromDate(task.DueDate),
        Tags = FromTags(task.Tags),
        CreatedAt = FromTimestamp(task.CreatedAt),
        UpdatedAt = FromTimestamp(task.UpdatedAt),
        CompletedAt = FromTimestamp(task.CompletedAt),
        Kind = FromEnum(task.Kind),
    };

    public static TaskItem ToDomain(TaskItemRow row) => new()
    {
        Id = ToGuid(row.Id),
        TopicId = ToGuid(row.TopicId),
        Title = row.Title,
        Description = row.Description,
        Status = ToEnum<TaskItemStatus>(row.Status),
        Priority = ToEnum<TaskPriority>(row.Priority),
        Requester = row.Requester,
        DueDate = ToNullableDate(row.DueDate),
        Tags = ToTags(row.Tags),
        CreatedAt = ToTimestamp(row.CreatedAt),
        UpdatedAt = ToTimestamp(row.UpdatedAt),
        CompletedAt = ToNullableTimestamp(row.CompletedAt),
        Kind = ToKind(row.Kind),
    };

    public static FollowUpRow ToRow(FollowUp followUp) => new()
    {
        Id = FromGuid(followUp.Id),
        TopicId = FromGuid(followUp.TopicId),
        OccurredAt = FromLocalDateTime(followUp.OccurredAt),
        DatePrecision = FromEnum(followUp.Precision),
        Title = followUp.Title,
        Description = followUp.Description,
        CreatedAt = FromTimestamp(followUp.CreatedAt),
        UpdatedAt = FromTimestamp(followUp.UpdatedAt),
        Kind = FromEnum(followUp.Kind),
    };

    public static FollowUp ToDomain(FollowUpRow row) => new()
    {
        Id = ToGuid(row.Id),
        TopicId = ToGuid(row.TopicId),
        OccurredAt = ToLocalDateTime(row.OccurredAt),
        Precision = ToEnum<FollowUpDatePrecision>(row.DatePrecision),
        Title = row.Title,
        Description = row.Description,
        CreatedAt = ToTimestamp(row.CreatedAt),
        UpdatedAt = ToTimestamp(row.UpdatedAt),
        Kind = ToKind(row.Kind),
    };

    public static string FromGuid(Guid value) => value.ToString("D", CultureInfo.InvariantCulture);

    public static string? FromGuid(Guid? value) => value is { } guid ? FromGuid(guid) : null;

    public static Guid ToGuid(string value)
        => Guid.TryParseExact(value, "D", out Guid guid) ? guid : throw Invalid("id", value);

    public static Guid? ToNullableGuid(string? value) => value is null ? null : ToGuid(value);

    public static string FromEnum<TEnum>(TEnum value)
        where TEnum : struct, Enum
        => Enum.IsDefined(value) ? value.ToString() : throw new StorageException($"The value {value} is not a valid {typeof(TEnum).Name}.");

    public static TEnum ToEnum<TEnum>(string value)
        where TEnum : struct, Enum
    {
        // Names only: a numeric string would parse to an undefined member.
        if (Enum.TryParse(value, ignoreCase: false, out TEnum result) && Enum.IsDefined(result) && !char.IsAsciiDigit(value[0]))
        {
            return result;
        }

        throw new StorageException($"The stored value \"{value}\" is not a known {typeof(TEnum).Name}.");
    }

    /// <summary>A null column reads as <see cref="ActivityKind.General"/>: the row predates the kind.</summary>
    public static ActivityKind ToKind(string? value) => value is null ? ActivityKind.General : ToEnum<ActivityKind>(value);

    public static string FromTimestamp(DateTimeOffset value)
        => value.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);

    public static string? FromTimestamp(DateTimeOffset? value) => value is { } timestamp ? FromTimestamp(timestamp) : null;

    public static DateTimeOffset ToTimestamp(string value)
        => DateTimeOffset.TryParseExact(value, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset timestamp)
            ? timestamp
            : throw Invalid("timestamp", value);

    public static DateTimeOffset? ToNullableTimestamp(string? value) => value is null ? null : ToTimestamp(value);

    public static string FromDate(DateOnly value) => value.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static string? FromDate(DateOnly? value) => value is { } date ? FromDate(date) : null;

    public static DateOnly ToDate(string value)
        => DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : throw Invalid("date", value);

    public static DateOnly? ToNullableDate(string? value) => value is null ? null : ToDate(value);

    /// <summary>A wall-clock time without zone, to the minute.</summary>
    public static string FromLocalDateTime(DateTime value) => value.ToString(LocalDateTimeFormat, CultureInfo.InvariantCulture);

    /// <summary>The wall-clock time, of kind <see cref="DateTimeKind.Unspecified"/>.</summary>
    public static DateTime ToLocalDateTime(string value)
        => DateTime.TryParseExact(value, LocalDateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime)
            ? DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified)
            : throw Invalid("date and time", value);

    public static string FromTags(IReadOnlyList<string> tags) => JsonSerializer.Serialize(tags, TagOptions);

    /// <summary>A null or blank column reads as no tag.</summary>
    public static IReadOnlyList<string> ToTags(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        string[]? tags;
        try
        {
            tags = JsonSerializer.Deserialize<string[]>(value, TagOptions);
        }
        catch (JsonException)
        {
            throw Invalid("tags", value);
        }

        return tags is null || tags.Any(tag => tag is null) ? throw Invalid("tags", value) : tags;
    }

    public static int FromBool(bool value) => value ? 1 : 0;

    public static bool ToBool(int value) => value switch
    {
        0 => false,
        1 => true,
        _ => throw Invalid("boolean", value.ToString(CultureInfo.InvariantCulture)),
    };

    private static StorageException Invalid(string kind, string value) => new($"The stored {kind} \"{value}\" is not valid.");
}
