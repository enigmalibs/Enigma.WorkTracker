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

public sealed class ProjectServiceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly DataWriteLock _writeLock = new();
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _service = new ProjectService(_store, _notifier, _time, _writeLock);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _writeLock.Dispose();

    [Fact]
    public async Task GetAll_OrdersBySortOrderThenName_AndHidesArchivedByDefault()
    {
        await _store.Projects.InsertAsync(Entities.Project("Zeta", sortOrder: 1), Ct);
        await _store.Projects.InsertAsync(Entities.Project("Beta", sortOrder: 1), Ct);
        await _store.Projects.InsertAsync(Entities.Project("Omega", sortOrder: 0), Ct);
        await _store.Projects.InsertAsync(Entities.Project("Archived", sortOrder: 2, isArchived: true), Ct);

        Assert.Equal(["Omega", "Beta", "Zeta"], (await _service.GetAllAsync(cancellationToken: Ct)).Select(p => p.Name));
        Assert.Equal(["Omega", "Beta", "Zeta", "Archived"], (await _service.GetAllAsync(includeArchived: true, Ct)).Select(p => p.Name));
    }

    [Fact]
    public async Task Create_TrimsTheName_PlacesItLast_StampsIt_AndRaisesCreated()
    {
        await _service.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);
        await _service.CreateAsync(new ProjectDraft { Name = "Operations" }, Ct);
        _notifier.Clear();

        Project project = await _service.CreateAsync(new ProjectDraft { Name = "  ERP rollout  ", Description = "  ## Goal" }, Ct);

        Assert.Equal("ERP rollout", project.Name);
        Assert.Equal("  ## Goal", project.Description);
        Assert.Equal(2, project.SortOrder);
        Assert.False(project.IsArchived);
        Assert.Equal(Start, project.CreatedAt);
        Assert.Equal(Start, project.UpdatedAt);
        Assert.Equal([(DataEntityKind.Project, DataChangeKind.Created, project.Id)], _notifier.Events);
        Assert.Equal(project, await _service.GetAsync(project.Id, Ct));
    }

    [Fact]
    public async Task Create_GivesATimeOrderedId()
    {
        Project project = await _service.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);

        Assert.Equal(7, project.Id.Version);
        Assert.Equal(Start.ToUnixTimeMilliseconds(), EntityIdTests.TimestampOf(project.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_RejectsAnEmptyName(string name)
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(new ProjectDraft { Name = name }, Ct));
    }

    [Fact]
    public async Task Create_EnforcesTheNameAndDescriptionLimits()
    {
        await _service.CreateAsync(new ProjectDraft { Name = new string('n', 100), Description = new string('d', 20_000) }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(new ProjectDraft { Name = new string('m', 101) }, Ct));
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(new ProjectDraft { Name = "Other", Description = new string('d', 20_001) }, Ct));
    }

    [Fact]
    public async Task Create_ABlankDescription_IsNull()
    {
        Project project = await _service.CreateAsync(new ProjectDraft { Name = "P", Description = "  \n " }, Ct);

        Assert.Null(project.Description);
    }

    [Fact]
    public async Task Create_RejectsADuplicateName_IgnoringCase_AndCountingArchivedProjects()
    {
        await _service.CreateAsync(new ProjectDraft { Name = "Website", IsArchived = true }, Ct);

        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new ProjectDraft { Name = "  WEBSITE " }, Ct));

        Assert.Contains("already exists", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Update_RenamesDescribesAndArchives_AndRaisesUpdated()
    {
        Project project = await _service.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);
        _time.Advance(TimeSpan.FromHours(1));
        _notifier.Clear();

        Project updated = await _service.UpdateAsync(project.Id, new ProjectDraft { Name = "WEBSITE", Description = "New", IsArchived = true }, Ct);

        Assert.Equal("WEBSITE", updated.Name);
        Assert.Equal("New", updated.Description);
        Assert.True(updated.IsArchived);
        Assert.Equal(Start, updated.CreatedAt);
        Assert.Equal(Start.AddHours(1), updated.UpdatedAt);
        Assert.Equal([(DataEntityKind.Project, DataChangeKind.Updated, project.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Update_RejectsTheNameOfAnotherProject()
    {
        await _service.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);
        Project other = await _service.CreateAsync(new ProjectDraft { Name = "Operations" }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.UpdateAsync(other.Id, new ProjectDraft { Name = "website" }, Ct));
    }

    [Fact]
    public async Task UnknownId_ThrowsKeyNotFound()
    {
        Guid unknown = Guid.NewGuid();

        Assert.Null(await _service.GetAsync(unknown, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateAsync(unknown, new ProjectDraft { Name = "X" }, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.MoveAsync(unknown, 1, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.DeleteAsync(unknown, Ct));
    }

    [Fact]
    public async Task Move_ClampsToTheEnds_AndRenumbersFromZero()
    {
        await _store.Projects.InsertAsync(Entities.Project("A", sortOrder: 5), Ct);
        await _store.Projects.InsertAsync(Entities.Project("B", sortOrder: 7), Ct);
        Project c = Entities.Project("C", sortOrder: 9);
        await _store.Projects.InsertAsync(c, Ct);

        Project moved = await _service.MoveAsync(c.Id, int.MinValue, Ct);

        Assert.Equal(0, moved.SortOrder);
        IReadOnlyList<Project> all = await _service.GetAllAsync(cancellationToken: Ct);
        Assert.Equal(["C", "A", "B"], all.Select(p => p.Name));
        Assert.Equal([0, 1, 2], all.Select(p => p.SortOrder));
        Assert.Equal([(DataEntityKind.Project, DataChangeKind.Updated, c.Id)], _notifier.Events);

        moved = await _service.MoveAsync(c.Id, int.MaxValue, Ct);
        Assert.Equal(2, moved.SortOrder);
        Assert.Equal(["A", "B", "C"], (await _service.GetAllAsync(cancellationToken: Ct)).Select(p => p.Name));
    }

    [Fact]
    public async Task Move_ToTheSamePlace_ChangesNothing()
    {
        Project a = await _service.CreateAsync(new ProjectDraft { Name = "A" }, Ct);
        await _service.CreateAsync(new ProjectDraft { Name = "B" }, Ct);
        _notifier.Clear();

        Project moved = await _service.MoveAsync(a.Id, -1, Ct);

        Assert.Equal(a, moved);
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task Delete_RemovesTopicsTasksAndFollowUps_LeavesOtherProjects_AndRaisesOneDeleted()
    {
        Project erp = Entities.Project("ERP");
        Project other = Entities.Project("Other");
        await _store.Projects.InsertAsync(erp, Ct);
        await _store.Projects.InsertAsync(other, Ct);
        Topic t1 = Entities.Topic(erp.Id, "T1");
        Topic t2 = Entities.Topic(erp.Id, "T2");
        Topic kept = Entities.Topic(other.Id, "Kept");
        foreach (Topic topic in new[] { t1, t2, kept })
        {
            await _store.Topics.InsertAsync(topic, Ct);
        }

        await _store.Tasks.InsertAsync(Entities.Task(t1.Id, "a"), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(t1.Id, "b"), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(t2.Id, "c"), Ct);
        TaskItem keptTask = Entities.Task(kept.Id, "kept");
        await _store.Tasks.InsertAsync(keptTask, Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(t2.Id, "f"), Ct);
        FollowUp keptFollowUp = Entities.FollowUp(kept.Id, "kept");
        await _store.FollowUps.InsertAsync(keptFollowUp, Ct);

        DeletionSummary summary = await _service.DeleteAsync(erp.Id, Ct);

        Assert.Equal(new DeletionSummary(2, 3, 1), summary);
        Assert.Equal([other], await _store.Projects.GetAllAsync(Ct));
        Assert.Equal([kept], await _store.Topics.GetAllAsync(Ct));
        Assert.Equal([keptTask], await _store.Tasks.GetAllAsync(Ct));
        Assert.Equal([keptFollowUp], await _store.FollowUps.GetAllAsync(Ct));
        Assert.Equal([(DataEntityKind.Project, DataChangeKind.Deleted, erp.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Delete_AnEmptyProject_ReturnsZeroCounts()
    {
        Project project = await _service.CreateAsync(new ProjectDraft { Name = "Empty" }, Ct);

        Assert.Equal(new DeletionSummary(0, 0, 0), await _service.DeleteAsync(project.Id, Ct));
    }
}
