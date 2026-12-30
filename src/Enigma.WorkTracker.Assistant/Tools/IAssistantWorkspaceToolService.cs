using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// What the assistant can do with projects and topics, independent of the transport that exposes it. Every
/// problem the model can correct is an <see cref="AssistantToolException"/>.
/// </summary>
public interface IAssistantWorkspaceToolService
{
    /// <summary>Projects in their order, each with its topics in their order and their counts; archived ones only on request.</summary>
    Task<ListResult<ProjectDto>> ListProjectsAsync(bool includeArchived, CancellationToken cancellationToken = default);

    /// <summary>Adds a project at the end of the order.</summary>
    Task<ProjectDto> CreateProjectAsync(string? name, string? description, CancellationToken cancellationToken = default);

    /// <summary>Renames, describes, archives or unarchives, then moves the project; position is checked before the first change.</summary>
    Task<ProjectDto> UpdateProjectAsync(UpdateProjectArgs args, CancellationToken cancellationToken = default);

    /// <summary>Deletes the project with its topics, tasks and follow-ups.</summary>
    Task<CascadeDeleteResult> DeleteProjectAsync(string projectId, CancellationToken cancellationToken = default);

    /// <summary>Adds a topic at the end of its project.</summary>
    Task<TopicDto> CreateTopicAsync(string projectId, string? name, string? description, CancellationToken cancellationToken = default);

    /// <summary>The topic with its whole description, its project and its counts.</summary>
    Task<TopicDto> GetTopicAsync(string topicId, CancellationToken cancellationToken = default);

    /// <summary>Renames, describes, archives, unarchives or moves the topic to another project, then places it; position is checked before the first change.</summary>
    Task<TopicDto> UpdateTopicAsync(UpdateTopicArgs args, CancellationToken cancellationToken = default);

    /// <summary>Deletes the topic with its tasks and follow-ups.</summary>
    Task<CascadeDeleteResult> DeleteTopicAsync(string topicId, CancellationToken cancellationToken = default);
}
