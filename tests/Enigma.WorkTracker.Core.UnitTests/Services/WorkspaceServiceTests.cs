using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class WorkspaceServiceTests
{
    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly WorkspaceService _service;

    public WorkspaceServiceTests()
    {
        _service = new WorkspaceService(_store);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_CountsOpenAndClosedTasksAndFollowUps_PerTopic()
    {
        Project erp = Entities.Project("ERP");
        await _store.Projects.InsertAsync(erp, Ct);
        Topic migration = Entities.Topic(erp.Id, "Migration");
        Topic training = Entities.Topic(erp.Id, "Training", sortOrder: 1);
        await _store.Topics.InsertAsync(migration, Ct);
        await _store.Topics.InsertAsync(training, Ct);
        await _store.Tasks.InsertAsync(Entities.Task(migration.Id, "a"), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(migration.Id, "b", TaskItemStatus.Blocked), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(migration.Id, "c", TaskItemStatus.Done), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(migration.Id, "d", TaskItemStatus.Cancelled), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(training.Id, "e", TaskItemStatus.Idea), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(migration.Id, "f"), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(training.Id, "g"), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(training.Id, "h"), Ct);

        WorkspaceOverview overview = await _service.GetOverviewAsync(cancellationToken: Ct);

        ProjectOverview project = Assert.Single(overview.Projects);
        Assert.Equal(erp, project.Project);
        Assert.Equal(
            [new TopicOverview(migration, 2, 2, 1), new TopicOverview(training, 1, 0, 2)],
            project.Topics);
    }

    [Fact]
    public async Task Overview_OrdersProjectsAndTopics()
    {
        Project second = Entities.Project("Second", sortOrder: 1);
        Project first = Entities.Project("First", sortOrder: 0);
        await _store.Projects.InsertAsync(second, Ct);
        await _store.Projects.InsertAsync(first, Ct);
        await _store.Topics.InsertAsync(Entities.Topic(first.Id, "Zulu", sortOrder: 0), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(first.Id, "Bravo", sortOrder: 1), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(first.Id, "Alpha", sortOrder: 1), Ct);

        WorkspaceOverview overview = await _service.GetOverviewAsync(cancellationToken: Ct);

        Assert.Equal(["First", "Second"], overview.Projects.Select(p => p.Project.Name));
        Assert.Equal(["Zulu", "Alpha", "Bravo"], overview.Projects[0].Topics.Select(t => t.Topic.Name));
        Assert.Empty(overview.Projects[1].Topics);
    }

    [Fact]
    public async Task Overview_HidesArchivedProjectsAndTopics_UnlessAsked()
    {
        Project active = Entities.Project("Active");
        Project archived = Entities.Project("Archived", sortOrder: 1, isArchived: true);
        await _store.Projects.InsertAsync(active, Ct);
        await _store.Projects.InsertAsync(archived, Ct);
        await _store.Topics.InsertAsync(Entities.Topic(active.Id, "Open"), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(active.Id, "Hidden", sortOrder: 1, isArchived: true), Ct);
        await _store.Topics.InsertAsync(Entities.Topic(archived.Id, "Inside"), Ct);

        WorkspaceOverview hidden = await _service.GetOverviewAsync(cancellationToken: Ct);
        WorkspaceOverview all = await _service.GetOverviewAsync(includeArchived: true, Ct);

        ProjectOverview only = Assert.Single(hidden.Projects);
        Assert.Equal(["Open"], only.Topics.Select(t => t.Topic.Name));
        Assert.Equal(["Active", "Archived"], all.Projects.Select(p => p.Project.Name));
        Assert.Equal(["Open", "Hidden"], all.Projects[0].Topics.Select(t => t.Topic.Name));
        Assert.Equal(["Inside"], all.Projects[1].Topics.Select(t => t.Topic.Name));
    }

    [Fact]
    public async Task Overview_OfAnEmptyStore_IsEmpty()
    {
        Assert.Empty((await _service.GetOverviewAsync(cancellationToken: Ct)).Projects);
    }
}
