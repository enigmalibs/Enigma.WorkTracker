using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Reads, validates and changes topics.</summary>
public interface ITopicService
{
    /// <summary>
    /// Every topic, in the order of its project, then by <see cref="Topic.SortOrder"/> and name. Without
    /// <paramref name="includeArchived"/>, archived topics and the topics of archived projects are left out.
    /// </summary>
    Task<IReadOnlyList<Topic>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default);

    /// <summary>The topics of one project, in order; archived ones only on request.</summary>
    Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, bool includeArchived = false, CancellationToken cancellationToken = default);

    Task<Topic?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Creates a topic, placed last in its project.</summary>
    Task<Topic> CreateAsync(TopicDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames, describes, archives or unarchives a topic. Another <see cref="TopicDraft.ProjectId"/> moves the
    /// topic to that project, placed last.
    /// </summary>
    Task<Topic> UpdateAsync(Guid id, TopicDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the topic <paramref name="offset"/> places among the topics of its project (negative = up), clamped
    /// to the ends, then renumbers <see cref="Topic.SortOrder"/> from 0.
    /// </summary>
    Task<Topic> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default);

    /// <summary>Deletes the topic with its tasks and follow-ups, children first, and raises one notification.</summary>
    Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="ITopicService"/>.</summary>
public sealed class TopicService : ITopicService
{
    private readonly IWorkTrackerStore _store;
    private readonly IDataChangeNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly DataWriteLock _writeLock;

    public TopicService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)
    {
        _store = store;
        _notifier = notifier;
        _time = time;
        _writeLock = writeLock;
    }

    public async Task<IReadOnlyList<Topic>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Project> projects = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);

        List<Project> orderedProjects = ProjectService.Ordered(projects);
        Dictionary<Guid, int> projectIndex = orderedProjects.Select((p, i) => (p.Id, i)).ToDictionary(x => x.Id, x => x.i);
        HashSet<Guid> archivedProjects = [.. projects.Where(p => p.IsArchived).Select(p => p.Id)];

        return
        [
            .. Ordered(topics.Where(t => includeArchived || (!t.IsArchived && !archivedProjects.Contains(t.ProjectId))))
                .OrderBy(t => projectIndex.GetValueOrDefault(t.ProjectId, int.MaxValue)),
        ];
    }

    public async Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return Ordered(topics.Where(t => t.ProjectId == projectId && (includeArchived || !t.IsArchived)));
    }

    public Task<Topic?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _store.Topics.GetAsync(id, cancellationToken);

    public async Task<Topic> CreateAsync(TopicDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        Topic topic;
        try
        {
            IReadOnlyList<Topic> all = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
            TopicDraft clean = await ValidateAsync(draft, all, exceptId: null, cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _time.GetUtcNow();
            topic = new Topic
            {
                Id = EntityId.New(now),
                ProjectId = clean.ProjectId,
                Name = clean.Name,
                Description = clean.Description,
                IsArchived = clean.IsArchived,
                SortOrder = NextSortOrder(all, clean.ProjectId),
                CreatedAt = now,
                UpdatedAt = now,
            };
            await _store.Topics.InsertAsync(topic, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Topic, DataChangeKind.Created, topic.Id);
        return topic;
    }

    public async Task<Topic> UpdateAsync(Guid id, TopicDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        Topic updated;
        try
        {
            IReadOnlyList<Topic> all = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
            Topic existing = all.FirstOrDefault(t => t.Id == id) ?? throw UnknownTopic(id);
            TopicDraft clean = await ValidateAsync(draft, all, exceptId: id, cancellationToken).ConfigureAwait(false);
            bool moved = clean.ProjectId != existing.ProjectId;
            updated = existing with
            {
                ProjectId = clean.ProjectId,
                Name = clean.Name,
                Description = clean.Description,
                IsArchived = clean.IsArchived,
                SortOrder = moved ? NextSortOrder(all, clean.ProjectId) : existing.SortOrder,
                UpdatedAt = _time.GetUtcNow(),
            };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Topic, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task<Topic> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default)
    {
        Topic moved;
        bool changed;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Topic> all = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
            Topic topic = all.FirstOrDefault(t => t.Id == id) ?? throw UnknownTopic(id);
            List<Topic> siblings = Ordered(all.Where(t => t.ProjectId == topic.ProjectId));
            (moved, changed) = await SortOrdering.MoveAsync(
                siblings,
                siblings.FindIndex(t => t.Id == id),
                offset,
                (sibling, index) => sibling.SortOrder == index ? null : sibling with { SortOrder = index },
                SaveAsync,
                cancellationToken).ConfigureAwait(false) ?? throw UnknownTopic(id);
        }
        finally
        {
            _writeLock.Release();
        }

        if (changed)
        {
            _notifier.Notify(DataEntityKind.Topic, DataChangeKind.Updated, id);
        }

        return moved;
    }

    public async Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        DeletionSummary summary;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _ = await _store.Topics.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownTopic(id);

            // Children first, the topic last: a failure half-way leaves a valid tree and a retry finishes the job.
            int tasks = await _store.Tasks.DeleteByTopicAsync(id, cancellationToken).ConfigureAwait(false);
            int followUps = await _store.FollowUps.DeleteByTopicAsync(id, cancellationToken).ConfigureAwait(false);
            if (!await _store.Topics.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
            {
                throw UnknownTopic(id);
            }

            summary = new DeletionSummary(1, tasks, followUps);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Topic, DataChangeKind.Deleted, id);
        return summary;
    }

    internal static KeyNotFoundException UnknownTopic(Guid id) => new($"No topic has the id {id:D}.");

    internal static List<Topic> Ordered(IEnumerable<Topic> topics)
        => [.. topics.OrderBy(t => t.SortOrder).ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)];

    private static int NextSortOrder(IReadOnlyList<Topic> all, Guid projectId)
    {
        List<Topic> siblings = [.. all.Where(t => t.ProjectId == projectId)];
        return siblings.Count == 0 ? 0 : siblings.Max(t => t.SortOrder) + 1;
    }

    private async Task<TopicDraft> ValidateAsync(TopicDraft draft, IReadOnlyList<Topic> all, Guid? exceptId, CancellationToken cancellationToken)
    {
        string name = draft.Name?.Trim() ?? string.Empty;
        string? description = DomainRules.BlankToNull(draft.Description);
        List<string> errors = [];
        DomainRules.RequireLength(errors, "The topic name", name, DomainLimits.NameMaxLength, required: true);
        DomainRules.RequireLength(errors, "The description", description, DomainLimits.DescriptionMaxLength, required: false);
        if (await _store.Projects.GetAsync(draft.ProjectId, cancellationToken).ConfigureAwait(false) is null)
        {
            errors.Add("The project does not exist.");
        }
        else if (name.Length > 0
            && all.Any(t => t.Id != exceptId
                && t.ProjectId == draft.ProjectId
                && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add($"A topic named \"{name}\" already exists in this project.");
        }

        return errors.Count > 0
            ? throw new DomainValidationException(errors)
            : draft with { Name = name, Description = description };
    }

    private async Task SaveAsync(Topic topic, CancellationToken cancellationToken)
    {
        if (!await _store.Topics.UpdateAsync(topic, cancellationToken).ConfigureAwait(false))
        {
            throw UnknownTopic(topic.Id);
        }
    }
}
