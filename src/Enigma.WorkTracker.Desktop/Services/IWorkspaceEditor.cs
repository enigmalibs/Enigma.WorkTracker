using System;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Creates, edits, archives, orders and deletes projects and topics, in the window's dialog. Every method
/// reports a refusal or a failure to the user and returns <see langword="false"/> or <see langword="null"/>.
/// </summary>
public interface IWorkspaceEditor
{
    /// <summary>The id of the new project; <see langword="null"/> when nothing was created.</summary>
    Task<Guid?> CreateProjectAsync(CancellationToken cancellationToken = default);

    /// <summary><see langword="true"/> when the project was saved.</summary>
    Task<bool> EditProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<bool> SetProjectArchivedAsync(Guid projectId, bool isArchived, CancellationToken cancellationToken = default);

    /// <summary>Moves the project by <paramref name="offset"/> places among all projects.</summary>
    Task<bool> MoveProjectAsync(Guid projectId, int offset, CancellationToken cancellationToken = default);

    /// <summary>Asks first, naming what goes with the project from the counts of <paramref name="project"/>.</summary>
    Task<bool> DeleteProjectAsync(ProjectOverview project, CancellationToken cancellationToken = default);

    /// <summary>The id of the new topic; <see langword="null"/> when nothing was created.</summary>
    Task<Guid?> CreateTopicAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary><see langword="true"/> when the topic was saved (another project moves it).</summary>
    Task<bool> EditTopicAsync(Guid topicId, CancellationToken cancellationToken = default);

    Task<bool> SetTopicArchivedAsync(Guid topicId, bool isArchived, CancellationToken cancellationToken = default);

    /// <summary>Moves the topic by <paramref name="offset"/> places among the topics of its project.</summary>
    Task<bool> MoveTopicAsync(Guid topicId, int offset, CancellationToken cancellationToken = default);

    /// <summary>Asks first, naming what goes with the topic from the counts of <paramref name="topic"/>.</summary>
    Task<bool> DeleteTopicAsync(TopicOverview topic, CancellationToken cancellationToken = default);
}
