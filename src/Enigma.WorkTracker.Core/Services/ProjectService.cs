using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Reads, validates and changes projects.</summary>
public interface IProjectService
{
    /// <summary>The projects ordered by <see cref="Project.SortOrder"/>, then name; archived ones only on request.</summary>
    Task<IReadOnlyList<Project>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default);

    Task<Project?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Creates a project, placed last.</summary>
    Task<Project> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Renames, describes, archives or unarchives a project.</summary>
    Task<Project> UpdateAsync(Guid id, ProjectDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the project <paramref name="offset"/> places among all projects (negative = up), clamped to the
    /// ends, then renumbers <see cref="Project.SortOrder"/> from 0.
    /// </summary>
    Task<Project> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the project with its topics, their tasks and their follow-ups, children first, and raises one
    /// notification for the project.
    /// </summary>
    Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="IProjectService"/>.</summary>
public sealed class ProjectService : IProjectService
{
    private readonly IWorkTrackerStore _store;
    private readonly IDataChangeNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly DataWriteLock _writeLock;

    public ProjectService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)
    {
        _store = store;
        _notifier = notifier;
        _time = time;
        _writeLock = writeLock;
    }

    public async Task<IReadOnlyList<Project>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Project> all = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return [.. Ordered(all).Where(p => includeArchived || !p.IsArchived)];
    }

    public Task<Project?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _store.Projects.GetAsync(id, cancellationToken);

    public async Task<Project> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        Project project;
        try
        {
            IReadOnlyList<Project> all = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
            ProjectDraft clean = Validate(draft, all, exceptId: null);
            DateTimeOffset now = _time.GetUtcNow();
            project = new Project
            {
                Id = EntityId.New(now),
                Name = clean.Name,
                Description = clean.Description,
                IsArchived = clean.IsArchived,
                SortOrder = all.Count == 0 ? 0 : all.Max(p => p.SortOrder) + 1,
                CreatedAt = now,
                UpdatedAt = now,
            };
            await _store.Projects.InsertAsync(project, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Project, DataChangeKind.Created, project.Id);
        return project;
    }

    public async Task<Project> UpdateAsync(Guid id, ProjectDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        Project updated;
        try
        {
            IReadOnlyList<Project> all = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
            Project existing = all.FirstOrDefault(p => p.Id == id) ?? throw UnknownProject(id);
            ProjectDraft clean = Validate(draft, all, exceptId: id);
            updated = existing with
            {
                Name = clean.Name,
                Description = clean.Description,
                IsArchived = clean.IsArchived,
                UpdatedAt = _time.GetUtcNow(),
            };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Project, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task<Project> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default)
    {
        Project moved;
        bool changed;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            List<Project> ordered = Ordered(await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false));
            (moved, changed) = await SortOrdering.MoveAsync(
                ordered,
                ordered.FindIndex(p => p.Id == id),
                offset,
                (project, index) => project.SortOrder == index ? null : project with { SortOrder = index },
                SaveAsync,
                cancellationToken).ConfigureAwait(false) ?? throw UnknownProject(id);
        }
        finally
        {
            _writeLock.Release();
        }

        if (changed)
        {
            _notifier.Notify(DataEntityKind.Project, DataChangeKind.Updated, id);
        }

        return moved;
    }

    public async Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        DeletionSummary summary;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _ = await _store.Projects.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownProject(id);

            // Children first, the project last: a failure half-way leaves a valid tree and a retry finishes the job.
            IReadOnlyList<Topic> allTopics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
            int tasks = 0;
            int followUps = 0;
            foreach (Topic topic in allTopics.Where(t => t.ProjectId == id))
            {
                tasks += await _store.Tasks.DeleteByTopicAsync(topic.Id, cancellationToken).ConfigureAwait(false);
                followUps += await _store.FollowUps.DeleteByTopicAsync(topic.Id, cancellationToken).ConfigureAwait(false);
            }

            int topics = await _store.Topics.DeleteByProjectAsync(id, cancellationToken).ConfigureAwait(false);
            if (!await _store.Projects.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
            {
                throw UnknownProject(id);
            }

            summary = new DeletionSummary(topics, tasks, followUps);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Project, DataChangeKind.Deleted, id);
        return summary;
    }

    internal static KeyNotFoundException UnknownProject(Guid id) => new($"No project has the id {id:D}.");

    internal static List<Project> Ordered(IEnumerable<Project> projects)
        => [.. projects.OrderBy(p => p.SortOrder).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)];

    private static ProjectDraft Validate(ProjectDraft draft, IReadOnlyList<Project> all, Guid? exceptId)
    {
        string name = draft.Name?.Trim() ?? string.Empty;
        string? description = DomainRules.BlankToNull(draft.Description);
        List<string> errors = [];
        DomainRules.RequireLength(errors, "The project name", name, DomainLimits.NameMaxLength, required: true);
        DomainRules.RequireLength(errors, "The description", description, DomainLimits.DescriptionMaxLength, required: false);
        if (name.Length > 0
            && all.Any(p => p.Id != exceptId && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add($"A project named \"{name}\" already exists.");
        }

        return errors.Count > 0
            ? throw new DomainValidationException(errors)
            : draft with { Name = name, Description = description };
    }

    private async Task SaveAsync(Project project, CancellationToken cancellationToken)
    {
        if (!await _store.Projects.UpdateAsync(project, cancellationToken).ConfigureAwait(false))
        {
            throw UnknownProject(project.Id);
        }
    }
}
