using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Domain;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class AssistantWorkspaceToolServiceTests : IAsyncLifetime
{
    private WorkTrackerServices _services = null!;   // Set in InitializeAsync, before any test runs.

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AssistantWorkspaceToolService Tools => _services.WorkspaceTools;

    public async ValueTask InitializeAsync() => _services = await WorkTrackerServices.CreateAsync();

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private Task<Project> AddProjectAsync(string name, bool archived = false, string? description = null)
        => _services.Projects.CreateAsync(new ProjectDraft { Name = name, IsArchived = archived, Description = description }, Ct);

    private Task<Topic> AddTopicAsync(Guid projectId, string name, bool archived = false)
        => _services.Topics.CreateAsync(new TopicDraft { ProjectId = projectId, Name = name, IsArchived = archived }, Ct);

    private Task<TaskItem> AddTaskAsync(Guid topicId, string title, TaskItemStatus status = TaskItemStatus.Todo)
        => _services.Tasks.CreateAsync(new TaskDraft { TopicId = topicId, Title = title, Status = status }, Ct);

    private Task<FollowUp> AddFollowUpAsync(Guid topicId, string title)
        => _services.FollowUps.CreateAsync(new FollowUpDraft { TopicId = topicId, Title = title, OccurredAt = new DateTime(2026, 12, 1, 10, 0, 0), Precision = FollowUpDatePrecision.Exact }, Ct);

    [Fact]
    public async Task ListProjects_GivesProjectsInOrder_WithTheirTopicsAndCounts()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Website");
        Topic migration = await AddTopicAsync(erp.Id, "Migration");
        await AddTopicAsync(erp.Id, "Training");
        await AddTaskAsync(migration.Id, "Open");
        await AddTaskAsync(migration.Id, "Closed", TaskItemStatus.Done);
        await AddFollowUpAsync(migration.Id, "Kick-off");

        ListResult<ProjectDto> result = await Tools.ListProjectsAsync(includeArchived: false, Ct);

        Assert.Equal(["ERP", "Website"], result.Items.Select(project => project.Name));
        Assert.Equal(2, result.Total);
        Assert.False(result.Truncated);
        ProjectDto first = result.Items[0];
        Assert.Equal(erp.Id.ToString("D"), first.Id);
        Assert.Equal(["Migration", "Training"], first.Topics.Select(topic => topic.Name));
        TopicSummaryDto counted = first.Topics[0];
        Assert.Equal((1, 1, 1), (counted.OpenTasks, counted.ClosedTasks, counted.FollowUps));
        Assert.Empty(result.Items[1].Topics);
        Assert.Equal(web.Id.ToString("D"), result.Items[1].Id);
    }

    [Fact]
    public async Task ListProjects_LeavesArchivedItemsOut_UnlessAsked()
    {
        Project active = await AddProjectAsync("Active");
        await AddProjectAsync("Old", archived: true);
        await AddTopicAsync(active.Id, "Current");
        await AddTopicAsync(active.Id, "Done", archived: true);

        ListResult<ProjectDto> without = await Tools.ListProjectsAsync(includeArchived: false, Ct);
        ListResult<ProjectDto> with = await Tools.ListProjectsAsync(includeArchived: true, Ct);

        ProjectDto only = Assert.Single(without.Items);
        Assert.Equal(["Current"], only.Topics.Select(topic => topic.Name));
        Assert.Equal(["Active", "Old"], with.Items.Select(project => project.Name));
        Assert.Equal([false, true], with.Items[0].Topics.Select(topic => topic.IsArchived));
        Assert.True(with.Items[1].IsArchived);
    }

    [Fact]
    public async Task ListProjects_CutsLongDescriptions_AndFlagsThem()
    {
        string longText = new('x', 400);
        Project project = await AddProjectAsync("Long", description: longText);

        ProjectDto listed = Assert.Single((await Tools.ListProjectsAsync(includeArchived: false, Ct)).Items);
        ProjectDto whole = await Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = project.Id.ToString(), Archived = false }, Ct);

        Assert.True(listed.DescriptionTruncated);
        Assert.Equal(ToolParsing.ListDescriptionLength, listed.Description!.Length);
        Assert.EndsWith("…", listed.Description, StringComparison.Ordinal);
        Assert.False(whole.DescriptionTruncated);
        Assert.Equal(longText, whole.Description);
    }

    [Fact]
    public async Task CreateProject_AddsItLast_WithItsDescription()
    {
        await AddProjectAsync("First");

        ProjectDto created = await Tools.CreateProjectAsync("Second", "About **it**", Ct);

        Assert.Equal("Second", created.Name);
        Assert.Equal("About **it**", created.Description);
        Assert.Empty(created.Topics);
        Assert.Equal(["First", "Second"], (await _services.Projects.GetAllAsync(cancellationToken: Ct)).Select(project => project.Name));
    }

    [Fact]
    public async Task UpdateProject_Renames_AndKeepsWhatIsNotGiven()
    {
        Project project = await AddProjectAsync("Old name", description: "Kept");

        ProjectDto updated = await Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = project.Id.ToString(), Name = "New name" }, Ct);

        Assert.Equal("New name", updated.Name);
        Assert.Equal("Kept", updated.Description);
        Assert.False(updated.IsArchived);
    }

    [Fact]
    public async Task UpdateProject_ClearsTheDescription_WithAnEmptyString()
    {
        Project project = await AddProjectAsync("Project", description: "To clear");

        ProjectDto updated = await Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = project.Id.ToString(), Description = string.Empty }, Ct);

        Assert.Null(updated.Description);
        Assert.Null((await _services.Projects.GetAsync(project.Id, Ct))!.Description);
    }

    [Fact]
    public async Task UpdateProject_ArchivesAndUnarchives()
    {
        Project project = await AddProjectAsync("Project");
        UpdateProjectArgs archive = new() { ProjectId = project.Id.ToString(), Archived = true };

        ProjectDto archived = await Tools.UpdateProjectAsync(archive, Ct);
        ProjectDto restored = await Tools.UpdateProjectAsync(archive with { Archived = false }, Ct);

        Assert.True(archived.IsArchived);
        Assert.False(restored.IsArchived);
    }

    [Fact]
    public async Task UpdateProject_Position_MovesFirstAndLast_PastTheEndMeaningLast()
    {
        Project a = await AddProjectAsync("A");
        await AddProjectAsync("B");
        Project c = await AddProjectAsync("C");

        await Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = c.Id.ToString(), Position = 1 }, Ct);
        Assert.Equal(["C", "A", "B"], await ProjectNamesAsync());

        await Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = a.Id.ToString(), Position = 99 }, Ct);
        Assert.Equal(["C", "B", "A"], await ProjectNamesAsync());
    }

    [Fact]
    public async Task UpdateProject_PositionBelowOne_IsAToolError_AndChangesNothing()
    {
        Project project = await AddProjectAsync("Project");

        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(
            () => Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = project.Id.ToString(), Name = "Renamed", Position = 0 }, Ct));

        Assert.Equal("The position starts at 1.", error.Message);
        Assert.Equal("Project", (await _services.Projects.GetAsync(project.Id, Ct))!.Name);
    }

    [Fact]
    public async Task UpdateProject_WithNothingToChange_IsAToolError()
    {
        Project project = await AddProjectAsync("Project");

        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(
            () => Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = project.Id.ToString() }, Ct));

        Assert.StartsWith("Nothing to change", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DuplicateProjectName_IsAToolError_WithTheServiceMessage()
    {
        await AddProjectAsync("ERP");

        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(() => Tools.CreateProjectAsync("erp", null, Ct));

        Assert.IsType<DomainValidationException>(error.InnerException);
        Assert.Contains("already exists", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateTopic_AddsItToTheProject_WithItsCounts()
    {
        Project project = await AddProjectAsync("ERP");

        TopicDto topic = await Tools.CreateTopicAsync(project.Id.ToString(), "Migration", "Move the data", Ct);

        Assert.Equal("Migration", topic.Name);
        Assert.Equal("Move the data", topic.Description);
        Assert.Equal(project.Id.ToString("D"), topic.ProjectId);
        Assert.Equal("ERP", topic.Project);
        Assert.Equal((0, 0, 0), (topic.OpenTasks, topic.ClosedTasks, topic.FollowUps));
    }

    [Fact]
    public async Task DuplicateTopicName_InTheSameProject_IsAToolError()
    {
        Project project = await AddProjectAsync("ERP");
        await AddTopicAsync(project.Id, "Migration");

        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(() => Tools.CreateTopicAsync(project.Id.ToString(), "Migration", null, Ct));

        Assert.Contains("already exists in this project", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetTopic_GivesTheWholeDescription_TheProjectAndTheCounts()
    {
        Project project = await AddProjectAsync("ERP");
        string longText = new('y', 1_000);
        Topic topic = await _services.Topics.CreateAsync(new TopicDraft { ProjectId = project.Id, Name = "Migration", Description = longText }, Ct);
        await AddTaskAsync(topic.Id, "Open");
        await AddFollowUpAsync(topic.Id, "Call");

        TopicDto got = await Tools.GetTopicAsync(topic.Id.ToString(), Ct);

        Assert.Equal(longText, got.Description);
        Assert.Equal("ERP", got.Project);
        Assert.Equal((1, 0, 1), (got.OpenTasks, got.ClosedTasks, got.FollowUps));
    }

    [Fact]
    public async Task UpdateTopic_MovesItToAnotherProject_PlacedLast()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Website");
        Topic topic = await AddTopicAsync(erp.Id, "Shared");
        await AddTopicAsync(web.Id, "Design");
        await AddTaskAsync(topic.Id, "Goes along");

        TopicDto moved = await Tools.UpdateTopicAsync(new UpdateTopicArgs { TopicId = topic.Id.ToString(), ProjectId = web.Id.ToString() }, Ct);

        Assert.Equal(web.Id.ToString("D"), moved.ProjectId);
        Assert.Equal("Website", moved.Project);
        Assert.Equal(1, moved.OpenTasks);
        Assert.Equal(["Design", "Shared"], (await _services.Topics.GetByProjectAsync(web.Id, cancellationToken: Ct)).Select(t => t.Name));
        Assert.Empty(await _services.Topics.GetByProjectAsync(erp.Id, cancellationToken: Ct));
    }

    [Fact]
    public async Task UpdateTopic_RenamesClearsArchivesAndPlaces()
    {
        Project project = await AddProjectAsync("ERP");
        await AddTopicAsync(project.Id, "First");
        Topic topic = await _services.Topics.CreateAsync(new TopicDraft { ProjectId = project.Id, Name = "Second", Description = "Old" }, Ct);

        TopicDto updated = await Tools.UpdateTopicAsync(
            new UpdateTopicArgs { TopicId = topic.Id.ToString(), Name = "Renamed", Description = string.Empty, Archived = true, Position = 1 },
            Ct);

        Assert.Equal("Renamed", updated.Name);
        Assert.Null(updated.Description);
        Assert.True(updated.IsArchived);
        Assert.Equal(["Renamed", "First"], (await _services.Topics.GetByProjectAsync(project.Id, includeArchived: true, Ct)).Select(t => t.Name));
    }

    [Fact]
    public async Task UpdateTopic_WithAMalformedProjectId_ChangesNothing()
    {
        Project project = await AddProjectAsync("ERP");
        Topic topic = await AddTopicAsync(project.Id, "Migration");

        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(
            () => Tools.UpdateTopicAsync(new UpdateTopicArgs { TopicId = topic.Id.ToString(), Name = "Renamed", ProjectId = "nope" }, Ct));

        Assert.Equal("'nope' is not a valid project id.", error.Message);
        Assert.Equal("Migration", (await _services.Topics.GetAsync(topic.Id, Ct))!.Name);
    }

    [Fact]
    public async Task DeleteProject_RemovesEverythingBelow_AndReturnsTheCounts()
    {
        Project project = await AddProjectAsync("ERP");
        Topic first = await AddTopicAsync(project.Id, "Migration");
        Topic second = await AddTopicAsync(project.Id, "Training");
        await AddTaskAsync(first.Id, "One");
        await AddTaskAsync(second.Id, "Two");
        await AddTaskAsync(second.Id, "Three", TaskItemStatus.Done);
        await AddFollowUpAsync(first.Id, "Call");

        CascadeDeleteResult result = await Tools.DeleteProjectAsync(project.Id.ToString(), Ct);

        Assert.Equal(new CascadeDeleteResult(project.Id.ToString("D"), "ERP", 2, 3, 1), result);
        Assert.Null(await _services.Projects.GetAsync(project.Id, Ct));
        Assert.Empty(await _services.Tasks.GetAllAsync(cancellationToken: Ct));
    }

    [Fact]
    public async Task DeleteTopic_RemovesItsTasksAndFollowUps_AndReturnsTheCounts()
    {
        Project project = await AddProjectAsync("ERP");
        Topic topic = await AddTopicAsync(project.Id, "Migration");
        Topic kept = await AddTopicAsync(project.Id, "Kept");
        await AddTaskAsync(topic.Id, "One");
        await AddFollowUpAsync(topic.Id, "Call");
        await AddFollowUpAsync(topic.Id, "Meeting");
        await AddTaskAsync(kept.Id, "Stays");

        CascadeDeleteResult result = await Tools.DeleteTopicAsync(topic.Id.ToString(), Ct);

        Assert.Equal(new CascadeDeleteResult(topic.Id.ToString("D"), "Migration", 1, 1, 2), result);
        Assert.Equal(["Stays"], (await _services.Tasks.GetAllAsync(cancellationToken: Ct)).Select(task => task.Title));
    }

    [Fact]
    public async Task UnknownIds_AreToolErrors()
    {
        string unknown = Guid.NewGuid().ToString();

        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.GetTopicAsync(unknown, Ct));
        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.DeleteProjectAsync(unknown, Ct));
        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.DeleteTopicAsync(unknown, Ct));
        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.UpdateProjectAsync(new UpdateProjectArgs { ProjectId = unknown, Name = "X" }, Ct));
        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.UpdateTopicAsync(new UpdateTopicArgs { TopicId = unknown, Name = "X" }, Ct));
        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(() => Tools.CreateTopicAsync(unknown, "Orphan", null, Ct));
        Assert.Equal("The project does not exist.", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-id")]
    [InlineData("12345")]
    public async Task MalformedIds_AreToolErrors(string id)
    {
        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(() => Tools.GetTopicAsync(id, Ct));

        Assert.Equal($"'{id}' is not a valid topic id.", error.Message);
        await Assert.ThrowsAsync<AssistantToolException>(() => Tools.DeleteProjectAsync(id, Ct));
    }

    private async Task<string[]> ProjectNamesAsync()
        => [.. (await _services.Projects.GetAllAsync(includeArchived: true, Ct)).Select(project => project.Name)];
}
