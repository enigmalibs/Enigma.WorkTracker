using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Domain;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class TopicServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly DataWriteLock _writeLock = new();
    private readonly TopicService _service;

    public TopicServiceTests()
    {
        _service = new TopicService(_store, _notifier, _time, _writeLock);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _writeLock.Dispose();

    [Fact]
    public async Task Create_PlacesTheTopicLastInItsProject_AndRaisesCreated()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Web");
        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Data migration" }, Ct);
        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);
        _notifier.Clear();

        Topic third = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "  Go-live  " }, Ct);
        Topic first = await _service.CreateAsync(new TopicDraft { ProjectId = web.Id, Name = "Design" }, Ct);

        Assert.Equal("Go-live", third.Name);
        Assert.Equal(2, third.SortOrder);
        Assert.Equal(0, first.SortOrder);
        Assert.Equal(Start, third.CreatedAt);
        Assert.Equal(
            [(DataEntityKind.Topic, DataChangeKind.Created, third.Id), (DataEntityKind.Topic, DataChangeKind.Created, first.Id)],
            _notifier.Events);
    }

    [Fact]
    public async Task Create_GivesATimeOrderedId()
    {
        Project erp = await AddProjectAsync("ERP");

        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);

        Assert.Equal(7, topic.Id.Version);
        Assert.Equal(Start.ToUnixTimeMilliseconds(), EntityIdTests.TimestampOf(topic.Id));
    }

    [Fact]
    public async Task Create_InAnUnknownProject_IsRefused()
    {
        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new TopicDraft { ProjectId = Guid.NewGuid(), Name = "Orphan" }, Ct));

        Assert.Contains("The project does not exist.", error.Errors);
    }

    [Fact]
    public async Task Create_InAnArchivedProject_IsAccepted()
    {
        Project archived = await AddProjectAsync("Old", isArchived: true);

        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = archived.Id, Name = "Late note" }, Ct);

        Assert.Equal(archived.Id, topic.ProjectId);
    }

    [Fact]
    public async Task Create_RejectsADuplicateNameInTheSameProject_IgnoringCase_AndCountingArchivedTopics()
    {
        Project erp = await AddProjectAsync("ERP");
        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training", IsArchived = true }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "TRAINING" }, Ct));
    }

    [Fact]
    public async Task Create_AllowsTheSameNameInTwoProjects()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Web");
        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);

        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = web.Id, Name = "Training" }, Ct);

        Assert.Equal("Training", topic.Name);
    }

    [Fact]
    public async Task Create_EnforcesTheNameLimit()
    {
        Project erp = await AddProjectAsync("ERP");

        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = new string('n', 100) }, Ct);
        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = new string('m', 101) }, Ct));
    }

    [Fact]
    public async Task Update_WithAnotherProject_MovesTheTopic_PlacedLast()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Web");
        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);
        await _service.CreateAsync(new TopicDraft { ProjectId = web.Id, Name = "Design" }, Ct);
        await _service.CreateAsync(new TopicDraft { ProjectId = web.Id, Name = "Build" }, Ct);
        _time.Advance(TimeSpan.FromMinutes(5));
        _notifier.Clear();

        Topic moved = await _service.UpdateAsync(topic.Id, new TopicDraft { ProjectId = web.Id, Name = "Training", Description = "Moved" }, Ct);

        Assert.Equal(web.Id, moved.ProjectId);
        Assert.Equal(2, moved.SortOrder);
        Assert.Equal("Moved", moved.Description);
        Assert.Equal(Start.AddMinutes(5), moved.UpdatedAt);
        Assert.Empty(await _service.GetByProjectAsync(erp.Id, cancellationToken: Ct));
        Assert.Equal(["Design", "Build", "Training"], (await _service.GetByProjectAsync(web.Id, cancellationToken: Ct)).Select(t => t.Name));
        Assert.Equal([(DataEntityKind.Topic, DataChangeKind.Updated, topic.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Update_MovingToAProjectWithTheSameTopicName_IsRefused()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Web");
        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);
        await _service.CreateAsync(new TopicDraft { ProjectId = web.Id, Name = "training" }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.UpdateAsync(topic.Id, new TopicDraft { ProjectId = web.Id, Name = "Training" }, Ct));
    }

    [Fact]
    public async Task Update_ToAnUnknownProject_IsRefused()
    {
        Project erp = await AddProjectAsync("ERP");
        Topic topic = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Training" }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.UpdateAsync(topic.Id, new TopicDraft { ProjectId = Guid.NewGuid(), Name = "Training" }, Ct));
    }

    [Fact]
    public async Task Update_ArchivesTheTopic_AndKeepsItsPlace()
    {
        Project erp = await AddProjectAsync("ERP");
        await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "A" }, Ct);
        Topic b = await _service.CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "B" }, Ct);

        Topic updated = await _service.UpdateAsync(b.Id, new TopicDraft { ProjectId = erp.Id, Name = "B", IsArchived = true }, Ct);

        Assert.True(updated.IsArchived);
        Assert.Equal(1, updated.SortOrder);
    }

    [Fact]
    public async Task UnknownId_ThrowsKeyNotFound()
    {
        Project erp = await AddProjectAsync("ERP");
        Guid unknown = Guid.NewGuid();

        Assert.Null(await _service.GetAsync(unknown, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateAsync(unknown, new TopicDraft { ProjectId = erp.Id, Name = "X" }, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.MoveAsync(unknown, 1, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.DeleteAsync(unknown, Ct));
    }

    [Fact]
    public async Task Move_StaysWithinTheProject_ClampsAndRenumbers()
    {
        Project erp = await AddProjectAsync("ERP");
        Project web = await AddProjectAsync("Web");
        await _store.Topics.InsertAsync(Entities.Topic(erp.Id, "A", sortOrder: 3), Ct);
        Topic b = Entities.Topic(erp.Id, "B", sortOrder: 4);
        await _store.Topics.InsertAsync(b, Ct);
        await _store.Topics.InsertAsync(Entities.Topic(erp.Id, "C", sortOrder: 8), Ct);
        Topic other = Entities.Topic(web.Id, "Other", sortOrder: 0);
        await _store.Topics.InsertAsync(other, Ct);

        Topic moved = await _service.MoveAsync(b.Id, 10, Ct);

        Assert.Equal(2, moved.SortOrder);
        IReadOnlyList<Topic> topics = await _service.GetByProjectAsync(erp.Id, cancellationToken: Ct);
        Assert.Equal(["A", "C", "B"], topics.Select(t => t.Name));
        Assert.Equal([0, 1, 2], topics.Select(t => t.SortOrder));
        Assert.Equal(other, await _service.GetAsync(other.Id, Ct));
        Assert.Equal([(DataEntityKind.Topic, DataChangeKind.Updated, b.Id)], _notifier.Events);
    }

    [Fact]
    public async Task GetAll_FollowsTheProjectOrder_AndHidesArchivedTopicsAndTopicsOfArchivedProjects()
    {
        Project second = Entities.Project("Second", sortOrder: 1);
        Project first = Entities.Project("First", sortOrder: 0);
        Project archived = Entities.Project("Archived", sortOrder: 2, isArchived: true);
        foreach (Project project in new[] { second, first, archived })
        {
            await _store.Projects.InsertAsync(project, Ct);
        }

        await _store.Topics.InsertAsync(Entities.Topic(second.Id, "S2", sortOrder: 1), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(second.Id, "S1", sortOrder: 0), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(first.Id, "F1"), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(first.Id, "F-archived", sortOrder: 1, isArchived: true), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(archived.Id, "A1"), Ct);

        Assert.Equal(["F1", "S1", "S2"], (await _service.GetAllAsync(cancellationToken: Ct)).Select(t => t.Name));
        Assert.Equal(["F1", "F-archived", "S1", "S2", "A1"], (await _service.GetAllAsync(includeArchived: true, Ct)).Select(t => t.Name));
    }

    [Fact]
    public async Task GetByProject_HidesArchivedTopicsUnlessAsked()
    {
        Project erp = await AddProjectAsync("ERP");
        await _store.Topics.InsertAsync(Entities.Topic(erp.Id, "Open"), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(erp.Id, "Closed", sortOrder: 1, isArchived: true), Ct);

        Assert.Equal(["Open"], (await _service.GetByProjectAsync(erp.Id, cancellationToken: Ct)).Select(t => t.Name));
        Assert.Equal(["Open", "Closed"], (await _service.GetByProjectAsync(erp.Id, includeArchived: true, Ct)).Select(t => t.Name));
        Assert.Empty(await _service.GetByProjectAsync(Guid.NewGuid(), cancellationToken: Ct));
    }

    [Fact]
    public async Task Delete_RemovesItsTasksAndFollowUpsOnly_ReturnsTheCounts_AndRaisesOneDeleted()
    {
        Project erp = await AddProjectAsync("ERP");
        Topic doomed = Entities.Topic(erp.Id, "Doomed");
        Topic kept = Entities.Topic(erp.Id, "Kept", sortOrder: 1);
        await _store.Topics.InsertAsync(doomed, Ct);
        await _store.Topics.InsertAsync(kept, Ct);
        await _store.Tasks.InsertAsync(Entities.Task(doomed.Id, "a"), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(doomed.Id, "b", TaskItemStatus.Done), Ct);
        TaskItem keptTask = Entities.Task(kept.Id, "kept");
        await _store.Tasks.InsertAsync(keptTask, Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(doomed.Id, "f1"), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(doomed.Id, "f2"), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(doomed.Id, "f3"), Ct);

        DeletionSummary summary = await _service.DeleteAsync(doomed.Id, Ct);

        Assert.Equal(new DeletionSummary(1, 2, 3), summary);
        Assert.Equal([kept], await _store.Topics.GetAllAsync(Ct));
        Assert.Equal([keptTask], await _store.Tasks.GetAllAsync(Ct));
        Assert.Empty(await _store.FollowUps.GetAllAsync(Ct));
        Assert.Equal([(DataEntityKind.Topic, DataChangeKind.Deleted, doomed.Id)], _notifier.Events);
    }

    private async Task<Project> AddProjectAsync(string name, bool isArchived = false)
    {
        IReadOnlyList<Project> existing = await _store.Projects.GetAllAsync(Ct);
        Project project = Entities.Project(name, sortOrder: existing.Count, isArchived: isArchived);
        await _store.Projects.InsertAsync(project, Ct);
        return project;
    }
}
