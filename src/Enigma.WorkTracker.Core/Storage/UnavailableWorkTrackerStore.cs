using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>
/// Stands in for a store that could not even be created from the settings (a missing or unreadable
/// connection string), so resolving the store never fails: every call reports the original error.
/// </summary>
internal sealed class UnavailableWorkTrackerStore : IWorkTrackerStore
{
    private readonly StorageException _error;

    public UnavailableWorkTrackerStore(StorageException error)
    {
        _error = error;
        Projects = new ProjectRepository(this);
        Topics = new TopicRepository(this);
        Tasks = new TaskRepository(this);
        FollowUps = new FollowUpRepository(this);
    }

    public IProjectRepository Projects { get; }

    public ITopicRepository Topics { get; }

    public ITaskRepository Tasks { get; }

    public IFollowUpRepository FollowUps { get; }

    public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.FromException(Fail());

    public Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default) => Task.FromException(Fail());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private StorageException Fail() => new(_error.Message, _error);

    private abstract class Repository<T>(UnavailableWorkTrackerStore owner) : IRepository<T>
        where T : class
    {
        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromException<IReadOnlyList<T>>(owner.Fail());

        public Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromException<T?>(owner.Fail());

        public Task InsertAsync(T item, CancellationToken cancellationToken = default) => Task.FromException(owner.Fail());

        public Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default) => Task.FromException<bool>(owner.Fail());

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromException<bool>(owner.Fail());

        public Task InsertManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default) => Task.FromException(owner.Fail());

        public Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default) => Task.FromException<IReadOnlySet<Guid>>(owner.Fail());

        public Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => Task.FromException<IReadOnlySet<Guid>>(owner.Fail());

        protected Task<TResult> FailAsync<TResult>() => Task.FromException<TResult>(owner.Fail());
    }

    private sealed class ProjectRepository(UnavailableWorkTrackerStore owner) : Repository<Project>(owner), IProjectRepository;

    private sealed class TopicRepository(UnavailableWorkTrackerStore owner) : Repository<Topic>(owner), ITopicRepository
    {
        public Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => FailAsync<IReadOnlyList<Topic>>();

        public Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => FailAsync<int>();
    }

    private sealed class TaskRepository(UnavailableWorkTrackerStore owner) : Repository<TaskItem>(owner), ITaskRepository
    {
        public Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => FailAsync<IReadOnlyList<TaskItem>>();

        public Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default) => FailAsync<IReadOnlyList<TaskItem>>();

        public Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default) => FailAsync<IReadOnlyList<TaskCount>>();

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => FailAsync<int>();
    }

    private sealed class FollowUpRepository(UnavailableWorkTrackerStore owner) : Repository<FollowUp>(owner), IFollowUpRepository
    {
        public Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => FailAsync<IReadOnlyList<FollowUp>>();

        public Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default) => FailAsync<IReadOnlyDictionary<Guid, int>>();

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => FailAsync<int>();
    }
}
