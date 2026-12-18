using System;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

/// <summary>
/// A workspace that uses every field: two projects (one archived, one described), three topics, tasks with tags
/// (one accented), a due date, a done task, and follow-ups of the three precisions. Its lists are in the order an
/// export writes them.
/// </summary>
internal static class SampleWorkspace
{
    public static readonly DateTimeOffset Created = new(2026, 12, 13, 8, 0, 0, 250, TimeSpan.Zero);

    public static WorkspaceData Create()
    {
        Project erp = new() { Id = EntityId.New(Created), Name = "ERP", Description = "# Goals", SortOrder = 0, CreatedAt = Created, UpdatedAt = Created.AddHours(1) };
        Project legacy = new() { Id = EntityId.New(Created), Name = "Legacy", SortOrder = 1, IsArchived = true, CreatedAt = Created.AddSeconds(1), UpdatedAt = Created.AddSeconds(1) };

        Topic migration = new() { Id = EntityId.New(Created), ProjectId = erp.Id, Name = "Migration", Description = "Move the data", SortOrder = 0, CreatedAt = Created, UpdatedAt = Created };
        Topic training = new() { Id = EntityId.New(Created), ProjectId = erp.Id, Name = "Training", SortOrder = 1, IsArchived = true, CreatedAt = Created.AddSeconds(1), UpdatedAt = Created.AddSeconds(2) };
        Topic archive = new() { Id = EntityId.New(Created), ProjectId = legacy.Id, Name = "Archive", SortOrder = 0, CreatedAt = Created.AddSeconds(2), UpdatedAt = Created.AddSeconds(2) };

        TaskItem report = new()
        {
            Id = EntityId.New(Created),
            TopicId = migration.Id,
            Title = "Write the report",
            Description = "## Outline",
            Status = TaskItemStatus.Done,
            Priority = TaskPriority.High,
            Kind = ActivityKind.Documentation,
            Requester = "Alice",
            DueDate = new DateOnly(2026, 12, 31),
            Tags = ["erp", "été"],
            CreatedAt = Created,
            UpdatedAt = Created.AddDays(1),
            CompletedAt = Created.AddDays(1),
        };
        TaskItem plan = new() { Id = EntityId.New(Created), TopicId = training.Id, Title = "Plan the sessions", CreatedAt = Created.AddSeconds(1), UpdatedAt = Created.AddSeconds(1) };
        TaskItem cleanUp = new()
        {
            Id = EntityId.New(Created),
            TopicId = archive.Id,
            Title = "Clean up",
            Status = TaskItemStatus.Blocked,
            Priority = TaskPriority.Low,
            Kind = ActivityKind.Repair,
            Tags = ["old"],
            CreatedAt = Created.AddSeconds(2),
            UpdatedAt = Created.AddSeconds(2),
        };

        FollowUp call = new()
        {
            Id = EntityId.New(Created),
            TopicId = migration.Id,
            OccurredAt = new DateTime(2026, 12, 12, 14, 37, 0),
            Precision = FollowUpDatePrecision.Exact,
            Kind = ActivityKind.PhoneCall,
            Title = "Call",
            Description = "# Notes",
            CreatedAt = Created,
            UpdatedAt = Created,
        };
        FollowUp mail = new() { Id = EntityId.New(Created), TopicId = migration.Id, OccurredAt = new DateTime(2026, 12, 10), Precision = FollowUpDatePrecision.Day, Kind = ActivityKind.Email, Title = "Mail", CreatedAt = Created.AddSeconds(1), UpdatedAt = Created.AddSeconds(1) };
        FollowUp talk = new() { Id = EntityId.New(Created), TopicId = training.Id, OccurredAt = new DateTime(2026, 11, 1), Precision = FollowUpDatePrecision.Approximate, Title = "Talk", CreatedAt = Created.AddSeconds(2), UpdatedAt = Created.AddSeconds(2) };

        return new WorkspaceData([erp, legacy], [migration, training, archive], [report, plan, cleanUp], [call, mail, talk]);
    }

    /// <summary>Asserts the two hold equal records in the same order; tags are compared by content.</summary>
    public static void AssertEqual(WorkspaceData expected, WorkspaceData actual)
    {
        Assert.Equal(expected.Projects, actual.Projects);
        Assert.Equal(expected.Topics, actual.Topics);
        Assert.Equal(expected.FollowUps, actual.FollowUps);
        Assert.Equal(expected.Tasks.Select(t => t.Id), actual.Tasks.Select(t => t.Id));
        for (int i = 0; i < expected.Tasks.Count; i++)
        {
            Assert.Equal(expected.Tasks[i].Tags, actual.Tasks[i].Tags);
            Assert.Equal(expected.Tasks[i], actual.Tasks[i] with { Tags = expected.Tasks[i].Tags });
        }
    }
}
