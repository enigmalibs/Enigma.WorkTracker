using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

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
