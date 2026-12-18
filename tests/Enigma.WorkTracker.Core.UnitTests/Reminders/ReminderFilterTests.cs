using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Reminders;

public sealed class ReminderFilterTests
{
    private static readonly Guid ErpId = Guid.NewGuid();
    private static readonly Guid WebId = Guid.NewGuid();
    private static readonly Guid MigrationId = Guid.NewGuid();
    private static readonly Guid TrainingId = Guid.NewGuid();
    private static readonly Guid DesignId = Guid.NewGuid();

    private static readonly IReadOnlyList<Reminder> All =
    [
        New("a", ErpId, MigrationId, ["client", "erp"]),
        New("b", ErpId, TrainingId, ["erp"]),
        New("c", WebId, DesignId, ["client"]),
        New("d", WebId, DesignId, []),
    ];

    [Fact]
    public void AnEmptyFilter_KeepsEverything()
    {
        Assert.Equal(["a", "b", "c", "d"], Titles(new ReminderFilter()));
        Assert.Equal(["a", "b", "c", "d"], Titles(new ReminderFilter { Tag = "   " }));
    }

    [Fact]
    public void ByProject()
    {
        Assert.Equal(["a", "b"], Titles(new ReminderFilter { ProjectId = ErpId }));
    }

    [Fact]
    public void ByTopic()
    {
        Assert.Equal(["c", "d"], Titles(new ReminderFilter { TopicId = DesignId }));
    }

    [Fact]
    public void ByTag_AfterTrimAndLowerCase()
    {
        Assert.Equal(["a", "c"], Titles(new ReminderFilter { Tag = "  CLIENT " }));
        Assert.Empty(Titles(new ReminderFilter { Tag = "unknown" }));
    }

    [Fact]
    public void Combined_EveryMemberMustMatch()
    {
        Assert.Equal(["a"], Titles(new ReminderFilter { ProjectId = ErpId, Tag = "client" }));
        Assert.Equal(["b"], Titles(new ReminderFilter { ProjectId = ErpId, TopicId = TrainingId, Tag = "erp" }));
        Assert.Empty(Titles(new ReminderFilter { ProjectId = WebId, TopicId = MigrationId }));
    }

    [Fact]
    public void Matches_AgreesWithApply()
    {
        ReminderFilter filter = new() { TopicId = MigrationId };

        Assert.True(filter.Matches(All[0]));
        Assert.False(filter.Matches(All[1]));
    }

    private static IReadOnlyList<string> Titles(ReminderFilter filter) => [.. filter.Apply(All).Select(r => r.Title)];

    private static Reminder New(string title, Guid projectId, Guid topicId, IReadOnlyList<string> tags)
        => new(ReminderKind.TaskOverdue, ReminderSeverity.Critical, title, "Overdue by 1 day", null, Guid.NewGuid(), topicId, projectId, "P", "T", tags, ActivityKind.General);
}
