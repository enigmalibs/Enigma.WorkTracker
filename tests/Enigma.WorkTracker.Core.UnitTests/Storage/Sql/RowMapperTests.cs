using System;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Sql;

public sealed class RowMapperTests
{
    [Fact]
    public void Guid_UsesTheDFormat()
    {
        Guid id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        Assert.Equal("0f8fad5b-d9cb-469f-a165-70867728950e", RowMapper.FromGuid(id));
        Assert.Equal(id, RowMapper.ToGuid("0f8fad5b-d9cb-469f-a165-70867728950e"));
        Assert.Null(RowMapper.FromGuid((Guid?)null));
        Assert.Null(RowMapper.ToNullableGuid(null));
        Assert.Throws<StorageException>(() => RowMapper.ToGuid("{0f8fad5b-d9cb-469f-a165-70867728950e}"));
    }

    [Fact]
    public void Enum_UsesTheMemberName()
    {
        Assert.Equal("ToTest", RowMapper.FromEnum(TaskItemStatus.ToTest));
        Assert.Equal(TaskItemStatus.ToTest, RowMapper.ToEnum<TaskItemStatus>("ToTest"));
        Assert.Equal(FollowUpDatePrecision.Approximate, RowMapper.ToEnum<FollowUpDatePrecision>("Approximate"));
        Assert.Equal(TaskPriority.Urgent, RowMapper.ToEnum<TaskPriority>(RowMapper.FromEnum(TaskPriority.Urgent)));
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("totest")]
    [InlineData("5")]
    [InlineData("")]
    public void Enum_UnknownName_ThrowsStorageException(string value)
    {
        Assert.Throws<StorageException>(() => RowMapper.ToEnum<TaskItemStatus>(value));
    }

    [Fact]
    public void Timestamp_IsUtc_WithMilliseconds()
    {
        DateTimeOffset local = new(2026, 12, 13, 10, 5, 7, 123, TimeSpan.FromHours(1));

        Assert.Equal("2026-12-13T09:05:07.123Z", RowMapper.FromTimestamp(local));
        DateTimeOffset parsed = RowMapper.ToTimestamp("2026-12-13T09:05:07.123Z");
        Assert.Equal(local, parsed);
        Assert.Equal(TimeSpan.Zero, parsed.Offset);
        Assert.Null(RowMapper.FromTimestamp((DateTimeOffset?)null));
        Assert.Null(RowMapper.ToNullableTimestamp(null));
        Assert.Throws<StorageException>(() => RowMapper.ToTimestamp("2026-12-13 09:05:07"));
    }

    [Fact]
    public void Date_UsesIsoFormat()
    {
        Assert.Equal("2026-12-13", RowMapper.FromDate(new DateOnly(2026, 12, 13)));
        Assert.Equal(new DateOnly(2026, 12, 13), RowMapper.ToDate("2026-12-13"));
        Assert.Equal("0001-01-01", RowMapper.FromDate(DateOnly.MinValue));
        Assert.Null(RowMapper.ToNullableDate(null));
        Assert.Throws<StorageException>(() => RowMapper.ToDate("13.12.2026"));
    }

    [Fact]
    public void LocalDateTime_IsWallClockToTheMinute_WithoutZone()
    {
        DateTime value = new(2026, 12, 12, 14, 37, 0, DateTimeKind.Unspecified);

        Assert.Equal("2026-12-12T14:37", RowMapper.FromLocalDateTime(value));
        DateTime parsed = RowMapper.ToLocalDateTime("2026-12-12T14:37");
        Assert.Equal(value, parsed);
        Assert.Equal(DateTimeKind.Unspecified, parsed.Kind);
        Assert.Equal("2026-12-12T00:00", RowMapper.FromLocalDateTime(new DateTime(2026, 12, 12)));
    }

    [Theory]
    [InlineData("2026-12-12 14:37")]
    [InlineData("2026-12-12T14:37:00")]
    [InlineData("2026-12-12T14:37Z")]
    [InlineData("12.12.2026 14:37")]
    public void LocalDateTime_OtherFormats_ThrowStorageException(string value)
    {
        Assert.Throws<StorageException>(() => RowMapper.ToLocalDateTime(value));
    }

    [Fact]
    public void Tags_AreAJsonArray()
    {
        Assert.Equal("[]", RowMapper.FromTags([]));
        Assert.Equal("""["erp","été","a\u0022b"]""", RowMapper.FromTags(["erp", "été", "a\"b"]));
        Assert.Equal(["erp", "été", "a\"b"], RowMapper.ToTags(RowMapper.FromTags(["erp", "été", "a\"b"])));
        Assert.Equal(["x", "🚀"], RowMapper.ToTags(RowMapper.FromTags(["x", "🚀"])));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[]")]
    public void Tags_NullBlankOrEmpty_AreNoTag(string? value)
    {
        Assert.Empty(RowMapper.ToTags(value));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"tag":"x"}""")]
    [InlineData("[1,2]")]
    [InlineData("[null]")]
    [InlineData("null")]
    public void Tags_InvalidJson_ThrowsStorageException(string value)
    {
        StorageException error = Assert.Throws<StorageException>(() => RowMapper.ToTags(value));

        Assert.Equal($"The stored tags \"{value}\" is not valid.", error.Message);
    }

    [Fact]
    public void Bool_IsZeroOrOne()
    {
        Assert.Equal(1, RowMapper.FromBool(true));
        Assert.Equal(0, RowMapper.FromBool(false));
        Assert.True(RowMapper.ToBool(1));
        Assert.False(RowMapper.ToBool(0));
        Assert.Throws<StorageException>(() => RowMapper.ToBool(2));
    }

    [Fact]
    public void Project_RoundTrips_ThroughItsRow()
    {
        Project project = new()
        {
            Id = Guid.NewGuid(),
            Name = "Customer support",
            Description = "D",
            SortOrder = 42,
            IsArchived = true,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero),
        };

        ProjectRow row = RowMapper.ToRow(project);

        Assert.Equal("Customer support", row.Name);
        Assert.Equal(42, row.SortOrder);
        Assert.Equal(1, row.IsArchived);
        Assert.Equal(project, RowMapper.ToDomain(row));
    }

    [Fact]
    public void Topic_RoundTrips_ThroughItsRow()
    {
        Topic topic = new()
        {
            Id = Guid.NewGuid(),
            ProjectId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"),
            Name = "Migration",
            SortOrder = 3,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        };

        TopicRow row = RowMapper.ToRow(topic);

        Assert.Equal("0f8fad5b-d9cb-469f-a165-70867728950e", row.ProjectId);
        Assert.Equal(0, row.IsArchived);
        Assert.Null(row.Description);
        Assert.Equal(topic, RowMapper.ToDomain(row));
    }

    [Fact]
    public void Task_RoundTrips_ThroughItsRow()
    {
        TaskItem task = new()
        {
            Id = Guid.NewGuid(),
            TopicId = Guid.NewGuid(),
            Title = "T",
            Description = "D",
            Status = TaskItemStatus.Waiting,
            Priority = TaskPriority.High,
            Requester = "R",
            DueDate = new DateOnly(2026, 12, 24),
            Tags = ["erp", "client"],
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, 1, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 2, 8, 0, 0, 2, TimeSpan.Zero),
            CompletedAt = null,
        };

        TaskItemRow row = RowMapper.ToRow(task);

        Assert.Equal("Waiting", row.Status);
        Assert.Equal("High", row.Priority);
        Assert.Equal("2026-12-24", row.DueDate);
        Assert.Equal("""["erp","client"]""", row.Tags);
        Assert.Equal("2026-12-01T08:00:00.001Z", row.CreatedAt);
        Assert.Null(row.CompletedAt);
        TaskItem back = RowMapper.ToDomain(row);
        Assert.Equal(task.Tags, back.Tags);
        Assert.Equal(task, back with { Tags = task.Tags });
    }

    [Fact]
    public void FollowUp_RoundTrips_ThroughItsRow()
    {
        FollowUp followUp = new()
        {
            Id = Guid.NewGuid(),
            TopicId = Guid.NewGuid(),
            OccurredAt = new DateTime(2026, 11, 30, 9, 15, 0),
            Precision = FollowUpDatePrecision.Exact,
            Title = "Team",
            Description = "body",
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        };

        FollowUpRow row = RowMapper.ToRow(followUp);

        Assert.Equal("2026-11-30T09:15", row.OccurredAt);
        Assert.Equal("Exact", row.DatePrecision);
        Assert.Equal(followUp, RowMapper.ToDomain(row));
    }

    [Fact]
    public void TaskKind_IsStoredByName()
    {
        TaskItem task = new()
        {
            Id = Guid.NewGuid(),
            TopicId = Guid.NewGuid(),
            Title = "Call",
            Kind = ActivityKind.PhoneCall,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        };

        TaskItemRow row = RowMapper.ToRow(task);

        Assert.Equal("PhoneCall", row.Kind);
        Assert.Equal(ActivityKind.PhoneCall, RowMapper.ToDomain(row).Kind);
    }

    [Fact]
    public void FollowUpKind_IsStoredByName()
    {
        FollowUp followUp = new()
        {
            Id = Guid.NewGuid(),
            TopicId = Guid.NewGuid(),
            OccurredAt = new DateTime(2026, 11, 30, 9, 15, 0),
            Title = "Call",
            Kind = ActivityKind.PhoneCall,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        };

        FollowUpRow row = RowMapper.ToRow(followUp);

        Assert.Equal("PhoneCall", row.Kind);
        Assert.Equal(ActivityKind.PhoneCall, RowMapper.ToDomain(row).Kind);
    }

    [Fact]
    public void Kind_NullColumn_IsGeneral()
    {
        Assert.Equal(ActivityKind.General, RowMapper.ToKind(null));

        TaskItemRow taskRow = RowMapper.ToRow(Task());
        taskRow.Kind = null;
        FollowUpRow followUpRow = RowMapper.ToRow(FollowUp());
        followUpRow.Kind = null;

        Assert.Equal(ActivityKind.General, RowMapper.ToDomain(taskRow).Kind);
        Assert.Equal(ActivityKind.General, RowMapper.ToDomain(followUpRow).Kind);
    }

    [Fact]
    public void Kind_UnknownName_ThrowsStorageException()
    {
        TaskItemRow taskRow = RowMapper.ToRow(Task());
        taskRow.Kind = "Nope";
        FollowUpRow followUpRow = RowMapper.ToRow(FollowUp());
        followUpRow.Kind = "Nope";

        Assert.Throws<StorageException>(() => RowMapper.ToDomain(taskRow));
        Assert.Throws<StorageException>(() => RowMapper.ToDomain(followUpRow));
    }

    private static TaskItem Task() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        Title = "T",
        CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
    };

    private static FollowUp FollowUp() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        OccurredAt = new DateTime(2026, 11, 30, 9, 15, 0),
        Title = "F",
        CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
        UpdatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
    };
}
