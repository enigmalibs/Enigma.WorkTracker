using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage;

public sealed class UnavailableWorkTrackerStoreTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EveryCall_ReportsTheOriginalError()
    {
        StorageException original = new("No connection string is configured for PostgreSQL.");
        await using UnavailableWorkTrackerStore store = new(original);

        StorageException initialize = await Assert.ThrowsAsync<StorageException>(() => store.InitializeAsync(Ct));
        Assert.Equal(original.Message, initialize.Message);
        Assert.Same(original, initialize.InnerException);
        await Assert.ThrowsAsync<StorageException>(() => store.InsertAllAsync(WorkspaceData.Empty, Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.GetAllAsync(Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.InsertAsync(Entities.Project("P"), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Topics.UpdateAsync(Entities.Topic(Guid.NewGuid(), "T"), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.GetAllAsync(Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.FollowUps.GetAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.FollowUps.DeleteAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.InsertManyAsync([Entities.Project("P")], Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.SaveManyAsync([Entities.Project("P")], Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.DeleteManyAsync([Guid.NewGuid()], Ct));
    }

    [Fact]
    public async Task TheMembersOfOneRepository_FailLikeTheOthers()
    {
        StorageException original = new("unreachable");
        await using UnavailableWorkTrackerStore store = new(original);

        StorageException topics = await Assert.ThrowsAsync<StorageException>(() => store.Topics.DeleteByProjectAsync(Guid.NewGuid(), Ct));
        StorageException tasks = await Assert.ThrowsAsync<StorageException>(() => store.Tasks.DeleteByTopicAsync(Guid.NewGuid(), Ct));
        StorageException followUps = await Assert.ThrowsAsync<StorageException>(() => store.FollowUps.DeleteByTopicAsync(Guid.NewGuid(), Ct));

        await Assert.ThrowsAsync<StorageException>(() => store.Topics.GetByProjectAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.GetByTopicAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.GetWithoutDescriptionAsync(includeClosed: true, Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.CountByTopicAsync(Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.FollowUps.GetByTopicAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.FollowUps.CountByTopicAsync(Ct));

        Assert.All([topics, tasks, followUps], error => Assert.Same(original, error.InnerException));
    }
}
