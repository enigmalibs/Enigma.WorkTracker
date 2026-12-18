using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

public sealed class ExchangeValidatorTests
{
    [Fact]
    public void TheSample_HasNoError()
    {
        Assert.Empty(ExchangeValidator.Validate(SampleWorkspace.Create()));
    }

    [Fact]
    public void EmptyData_HasNoError()
    {
        Assert.Empty(ExchangeValidator.Validate(WorkspaceData.Empty));
    }

    [Fact]
    public void NullLists_ReadAsEmpty()
    {
        Assert.Empty(ExchangeValidator.Validate(new WorkspaceData(null!, null!, null!, null!)));
    }

    [Fact]
    public void TheSameTopicName_InTwoProjects_IsValid()
    {
        WorkspaceData data = SampleWorkspace.Create();

        Assert.Empty(ExchangeValidator.Validate(data with { Topics = Replace(data.Topics, 2, data.Topics[2] with { Name = "Migration" }) }));
    }

    // {label} stands for the changed item's id (blank name or title) or its name (too long to write here).
    [Theory]
    [InlineData("null project", "The data holds an empty item.")]
    [InlineData("null topic", "The data holds an empty item.")]
    [InlineData("null task", "The data holds an empty item.")]
    [InlineData("null follow-up", "The data holds an empty item.")]
    [InlineData("empty id", "Task \"Write the report\": the id is missing.")]
    [InlineData("id twice", "Follow-up \"Call\": its id is used twice.")]
    [InlineData("project without name", "Project \"{label}\": the name is required.")]
    [InlineData("project with null name", "Project \"{label}\": the name is required.")]
    [InlineData("project name too long", "Project \"{label}\": the name must be at most 100 characters.")]
    [InlineData("project description too long", "Project \"ERP\": the description must be at most 20000 characters.")]
    [InlineData("project name twice", "Project \"erp\": another project has this name.")]
    [InlineData("topic with blank name", "Topic \"{label}\": the name is required.")]
    [InlineData("topic name too long", "Topic \"{label}\": the name must be at most 100 characters.")]
    [InlineData("topic description too long", "Topic \"Migration\": the description must be at most 20000 characters.")]
    [InlineData("topic without project", "Topic \"Archive\": its project is missing.")]
    [InlineData("topic name twice", "Topic \"MIGRATION\": another topic of its project has this name.")]
    [InlineData("task without title", "Task \"{label}\": the title is required.")]
    [InlineData("task title too long", "Task \"{label}\": the title must be at most 200 characters.")]
    [InlineData("task description too long", "Task \"Write the report\": the description must be at most 20000 characters.")]
    [InlineData("task requester too long", "Task \"Write the report\": the requester must be at most 200 characters.")]
    [InlineData("task status", "Task \"Write the report\": the status is not valid.")]
    [InlineData("task priority", "Task \"Write the report\": the priority is not valid.")]
    [InlineData("task kind", "Task \"Write the report\": the kind is not valid.")]
    [InlineData("task null tags", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task null tag", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task upper-case tag", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task tag with comma", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task tag twice", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task too many tags", "Task \"Write the report\": its tags are not valid.")]
    [InlineData("task without topic", "Task \"Write the report\": its topic is missing.")]
    [InlineData("follow-up without title", "Follow-up \"{label}\": the title is required.")]
    [InlineData("follow-up title too long", "Follow-up \"{label}\": the title must be at most 200 characters.")]
    [InlineData("follow-up description too long", "Follow-up \"Call\": the description must be at most 500000 characters.")]
    [InlineData("follow-up precision", "Follow-up \"Call\": the precision is not valid.")]
    [InlineData("follow-up kind", "Follow-up \"Call\": the kind is not valid.")]
    [InlineData("follow-up too early", "Follow-up \"Call\": the date is out of range.")]
    [InlineData("follow-up too late", "Follow-up \"Call\": the date is out of range.")]
    [InlineData("follow-up without topic", "Follow-up \"Call\": its topic is missing.")]
    public void Validate_ReportsTheBrokenRule(string change, string expected)
    {
        (WorkspaceData data, string label) = Change(SampleWorkspace.Create(), change);

        Assert.Equal([expected.Replace("{label}", label, StringComparison.Ordinal)], ExchangeValidator.Validate(data));
    }

    [Fact]
    public void Validate_ListsEveryError()
    {
        WorkspaceData data = SampleWorkspace.Create();
        data = data with { Tasks = [.. data.Tasks.Select(t => t with { Title = string.Empty, Status = (TaskItemStatus)99 })] };

        Assert.Equal(6, ExchangeValidator.Validate(data).Count);
    }

    private static (WorkspaceData Data, string Label) Change(WorkspaceData data, string change)
    {
        Project erp = data.Projects[0];
        Project legacy = data.Projects[1];
        Topic migration = data.Topics[0];
        Topic archive = data.Topics[2];
        TaskItem report = data.Tasks[0];
        FollowUp call = data.FollowUps[0];
        string longName = new('n', 101);
        string longTitle = new('t', 201);

        return change switch
        {
            "null project" => (data with { Projects = [.. data.Projects, null!] }, string.Empty),
            "null topic" => (data with { Topics = [.. data.Topics, null!] }, string.Empty),
            "null task" => (data with { Tasks = [.. data.Tasks, null!] }, string.Empty),
            "null follow-up" => (data with { FollowUps = [.. data.FollowUps, null!] }, string.Empty),
            "empty id" => (WithTask(data, report with { Id = Guid.Empty }), string.Empty),
            "id twice" => (WithFollowUp(data, call with { Id = report.Id }), string.Empty),
            "project without name" => (WithProject(data, 1, legacy with { Name = string.Empty }), legacy.Id.ToString("D")),
            "project with null name" => (WithProject(data, 1, legacy with { Name = null! }), legacy.Id.ToString("D")),
            "project name too long" => (WithProject(data, 1, legacy with { Name = longName }), longName),
            "project description too long" => (WithProject(data, 0, erp with { Description = new string('d', 20_001) }), string.Empty),
            "project name twice" => (WithProject(data, 1, legacy with { Name = "erp" }), string.Empty),
            "topic with blank name" => (WithTopic(data, 2, archive with { Name = "   " }), archive.Id.ToString("D")),
            "topic name too long" => (WithTopic(data, 2, archive with { Name = longName }), longName),
            "topic description too long" => (WithTopic(data, 0, migration with { Description = new string('d', 20_001) }), string.Empty),
            "topic without project" => (WithTopic(data, 2, archive with { ProjectId = Guid.NewGuid() }), string.Empty),
            "topic name twice" => (WithTopic(data, 1, data.Topics[1] with { Name = "MIGRATION" }), string.Empty),
            "task without title" => (WithTask(data, report with { Title = null! }), report.Id.ToString("D")),
            "task title too long" => (WithTask(data, report with { Title = longTitle }), longTitle),
            "task description too long" => (WithTask(data, report with { Description = new string('d', 20_001) }), string.Empty),
            "task requester too long" => (WithTask(data, report with { Requester = new string('r', 201) }), string.Empty),
            "task status" => (WithTask(data, report with { Status = (TaskItemStatus)99 }), string.Empty),
            "task priority" => (WithTask(data, report with { Priority = (TaskPriority)99 }), string.Empty),
            "task kind" => (WithTask(data, report with { Kind = (ActivityKind)99 }), string.Empty),
            "task null tags" => (WithTask(data, report with { Tags = null! }), string.Empty),
            "task null tag" => (WithTask(data, report with { Tags = ["erp", null!] }), string.Empty),
            "task upper-case tag" => (WithTask(data, report with { Tags = ["ERP"] }), string.Empty),
            "task tag with comma" => (WithTask(data, report with { Tags = ["erp,client"] }), string.Empty),
            "task tag twice" => (WithTask(data, report with { Tags = ["erp", "erp"] }), string.Empty),
            "task too many tags" => (WithTask(data, report with { Tags = [.. Enumerable.Range(0, 21).Select(i => "tag" + i)] }), string.Empty),
            "task without topic" => (WithTask(data, report with { TopicId = Guid.NewGuid() }), string.Empty),
            "follow-up without title" => (WithFollowUp(data, call with { Title = " " }), call.Id.ToString("D")),
            "follow-up title too long" => (WithFollowUp(data, call with { Title = longTitle }), longTitle),
            "follow-up description too long" => (WithFollowUp(data, call with { Description = new string('d', 500_001) }), string.Empty),
            "follow-up precision" => (WithFollowUp(data, call with { Precision = (FollowUpDatePrecision)99 }), string.Empty),
            "follow-up kind" => (WithFollowUp(data, call with { Kind = (ActivityKind)99 }), string.Empty),
            "follow-up too early" => (WithFollowUp(data, call with { OccurredAt = new DateTime(1899, 12, 31) }), string.Empty),
            "follow-up too late" => (WithFollowUp(data, call with { OccurredAt = new DateTime(2201, 1, 1) }), string.Empty),
            "follow-up without topic" => (WithFollowUp(data, call with { TopicId = Guid.NewGuid() }), string.Empty),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Unknown change."),
        };
    }

    private static WorkspaceData WithProject(WorkspaceData data, int index, Project project) => data with { Projects = Replace(data.Projects, index, project) };

    private static WorkspaceData WithTopic(WorkspaceData data, int index, Topic topic) => data with { Topics = Replace(data.Topics, index, topic) };

    private static WorkspaceData WithTask(WorkspaceData data, TaskItem task) => data with { Tasks = Replace(data.Tasks, 0, task) };

    private static WorkspaceData WithFollowUp(WorkspaceData data, FollowUp followUp) => data with { FollowUps = Replace(data.FollowUps, 0, followUp) };

    private static List<T> Replace<T>(IReadOnlyList<T> list, int index, T item)
    {
        List<T> copy = [.. list];
        copy[index] = item;
        return copy;
    }
}
