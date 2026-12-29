using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>A thread-safe, dictionary-backed <see cref="IWorkTrackerStore"/> for service tests.</summary>
public sealed class InMemoryWorkTrackerStore : IWorkTrackerStore
{
    public IProjectRepository Projects { get; } = new ProjectRepository();

    public ITopicRepository Topics { get; } = new TopicRepository();

    public ITaskRepository Tasks { get; } = new TaskRepository();

    public IFollowUpRepository FollowUps { get; } = new FollowUpRepository();

    public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public async Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default)
    {
        await Projects.InsertManyAsync(data.Projects, cancellationToken);
        await Topics.InsertManyAsync(data.Topics, cancellationToken);
        await Tasks.InsertManyAsync(data.Tasks, cancellationToken);
        await FollowUps.InsertManyAsync(data.FollowUps, cancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private abstract class Repository<T> : IRepository<T>
        where T : class
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<Guid, T> _items = [];
        private readonly List<Guid> _order = [];

        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult<IReadOnlyList<T>>([.. _order.Select(id => _items[id])]);
            }
        }

        protected IReadOnlyList<T> Where(Func<T, bool> predicate)
        {
            lock (_lock)
            {
                return [.. _order.Select(id => _items[id]).Where(predicate)];
            }
        }

        public Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(_items.GetValueOrDefault(id));
            }
        }

        public Task InsertAsync(T item, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                Guid id = IdOf(item);
                if (!_items.TryAdd(id, item))
                {
                    throw new StorageException($"Duplicate id {id}.");
                }

                _order.Add(id);
            }

            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                Guid id = IdOf(item);
                if (!_items.ContainsKey(id))
                {
                    return Task.FromResult(false);
                }

                _items[id] = item;
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                bool removed = _items.Remove(id);
                if (removed)
                {
                    _order.Remove(id);
                }

                return Task.FromResult(removed);
            }
        }

        public Task InsertManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                if (items.Any(item => _items.ContainsKey(IdOf(item))))
                {
                    throw new StorageException("Duplicate id.");
                }

                foreach (T item in items)
                {
                    _items.Add(IdOf(item), item);
                    _order.Add(IdOf(item));
                }
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                HashSet<Guid> inserted = [];
                foreach (T item in items)
                {
                    Guid id = IdOf(item);
                    if (_items.TryAdd(id, item))
                    {
                        _order.Add(id);
                        inserted.Add(id);
                    }
                    else
                    {
                        _items[id] = item;
                    }
                }

                return Task.FromResult<IReadOnlySet<Guid>>(inserted);
            }
        }

        public Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                HashSet<Guid> deleted = [.. ids.Where(_items.Remove)];
                _order.RemoveAll(deleted.Contains);
                return Task.FromResult<IReadOnlySet<Guid>>(deleted);
            }
        }

        protected Task<int> DeleteWhereAsync(Func<T, bool> predicate)
        {
            lock (_lock)
            {
                List<Guid> ids = [.. _order.Where(id => predicate(_items[id]))];
                foreach (Guid id in ids)
                {
                    _items.Remove(id);
                    _order.Remove(id);
                }

                return Task.FromResult(ids.Count);
            }
        }

        protected abstract Guid IdOf(T item);
    }

    private sealed class ProjectRepository : Repository<Project>, IProjectRepository
    {
        protected override Guid IdOf(Project item) => item.Id;
    }

    private sealed class TopicRepository : Repository<Topic>, ITopicRepository
    {
        public Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => Task.FromResult(Where(topic => topic.ProjectId == projectId));

        public Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(topic => topic.ProjectId == projectId);

        protected override Guid IdOf(Topic item) => item.Id;
    }

    private sealed class TaskRepository : Repository<TaskItem>, ITaskRepository
    {
        public Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => Task.FromResult(Where(task => task.TopicId == topicId));

        public Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<TaskItem>>([.. Where(task => includeClosed || !task.Status.IsClosed()).Select(task => task with { Description = null })]);

        public Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<TaskCount>>(
                [.. Where(_ => true).CountBy(task => (task.TopicId, task.Status)).Select(count => new TaskCount(count.Key.TopicId, count.Key.Status, count.Value))]);

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(task => task.TopicId == topicId);

        protected override Guid IdOf(TaskItem item) => item.Id;
    }

    private sealed class FollowUpRepository : Repository<FollowUp>, IFollowUpRepository
    {
        public Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => Task.FromResult(Where(followUp => followUp.TopicId == topicId));

        public Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, int>>(Where(_ => true).CountBy(followUp => followUp.TopicId).ToDictionary());

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
            => DeleteWhereAsync(followUp => followUp.TopicId == topicId);

        protected override Guid IdOf(FollowUp item) => item.Id;
    }
}
