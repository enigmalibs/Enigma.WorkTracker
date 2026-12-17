using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;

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

/// <inheritdoc cref="IAssistantWorkspaceToolService"/>
public sealed class AssistantWorkspaceToolService : IAssistantWorkspaceToolService
{
    private readonly IWorkspaceService _workspace;
    private readonly IProjectService _projects;
    private readonly ITopicService _topics;

    public AssistantWorkspaceToolService(IWorkspaceService workspace, IProjectService projects, ITopicService topics)
    {
        _workspace = workspace;
        _projects = projects;
        _topics = topics;
    }

    public Task<ListResult<ProjectDto>> ListProjectsAsync(bool includeArchived, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived, cancellationToken).ConfigureAwait(false);
            return ToolParsing.ToList(overview.Projects, project => ToDto(project, fullDescription: false));
        });

    public Task<ProjectDto> CreateProjectAsync(string? name, string? description, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Project created = await _projects.CreateAsync(new ProjectDraft { Name = name ?? string.Empty, Description = description }, cancellationToken).ConfigureAwait(false);
            return await LoadProjectAsync(created.Id, cancellationToken).ConfigureAwait(false);
        });

    public Task<ProjectDto> UpdateProjectAsync(UpdateProjectArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            Guid projectId = ToolParsing.ParseId(args.ProjectId, "project");
            bool changesValues = args.Name is not null || args.Description is not null || args.Archived is not null;
            CheckChange(changesValues, args.Position, "name, description, archived or position");

            Project existing = await _projects.GetAsync(projectId, cancellationToken).ConfigureAwait(false) ?? throw UnknownProject(projectId);
            if (changesValues)
            {
                ProjectDraft draft = new()
                {
                    Name = args.Name ?? existing.Name,
                    Description = args.Description is null ? existing.Description : ToolParsing.NullIfEmpty(args.Description),
                    IsArchived = args.Archived ?? existing.IsArchived,
                };
                await _projects.UpdateAsync(projectId, draft, cancellationToken).ConfigureAwait(false);
            }

            if (args.Position is { } position)
            {
                IReadOnlyList<Project> siblings = await _projects.GetAllAsync(includeArchived: true, cancellationToken).ConfigureAwait(false);
                int offset = Offset(siblings.Select(project => project.Id), projectId, position);
                if (offset != 0)
                {
                    await _projects.MoveAsync(projectId, offset, cancellationToken).ConfigureAwait(false);
                }
            }

            return await LoadProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<CascadeDeleteResult> DeleteProjectAsync(string projectId, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Guid id = ToolParsing.ParseId(projectId, "project");
            Project project = await _projects.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownProject(id);
            DeletionSummary summary = await _projects.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            return new CascadeDeleteResult(ToolParsing.Id(id), project.Name, summary.Topics, summary.Tasks, summary.FollowUps);
        });

    public Task<TopicDto> CreateTopicAsync(string projectId, string? name, string? description, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            TopicDraft draft = new()
            {
                ProjectId = ToolParsing.ParseId(projectId, "project"),
                Name = name ?? string.Empty,
                Description = description,
            };
            Topic created = await _topics.CreateAsync(draft, cancellationToken).ConfigureAwait(false);
            return await LoadTopicAsync(created.Id, cancellationToken).ConfigureAwait(false);
        });

    public Task<TopicDto> GetTopicAsync(string topicId, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(() => LoadTopicAsync(ToolParsing.ParseId(topicId, "topic"), cancellationToken));

    public Task<TopicDto> UpdateTopicAsync(UpdateTopicArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            Guid topicId = ToolParsing.ParseId(args.TopicId, "topic");
            Guid? targetProjectId = args.ProjectId is null ? null : ToolParsing.ParseId(args.ProjectId, "project");
            bool changesValues = args.Name is not null || args.Description is not null || args.Archived is not null || targetProjectId is not null;
            CheckChange(changesValues, args.Position, "name, description, archived, projectId or position");

            Topic topic = await _topics.GetAsync(topicId, cancellationToken).ConfigureAwait(false) ?? throw UnknownTopic(topicId);
            if (changesValues)
            {
                TopicDraft draft = new()
                {
                    ProjectId = targetProjectId ?? topic.ProjectId,
                    Name = args.Name ?? topic.Name,
                    Description = args.Description is null ? topic.Description : ToolParsing.NullIfEmpty(args.Description),
                    IsArchived = args.Archived ?? topic.IsArchived,
                };
                topic = await _topics.UpdateAsync(topicId, draft, cancellationToken).ConfigureAwait(false);
            }

            if (args.Position is { } position)
            {
                IReadOnlyList<Topic> siblings = await _topics.GetByProjectAsync(topic.ProjectId, includeArchived: true, cancellationToken).ConfigureAwait(false);
                int offset = Offset(siblings.Select(sibling => sibling.Id), topicId, position);
                if (offset != 0)
                {
                    await _topics.MoveAsync(topicId, offset, cancellationToken).ConfigureAwait(false);
                }
            }

            return await LoadTopicAsync(topicId, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<CascadeDeleteResult> DeleteTopicAsync(string topicId, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Guid id = ToolParsing.ParseId(topicId, "topic");
            Topic topic = await _topics.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownTopic(id);
            DeletionSummary summary = await _topics.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            return new CascadeDeleteResult(ToolParsing.Id(id), topic.Name, summary.Topics, summary.Tasks, summary.FollowUps);
        });

    /// <summary>Refuses a call that changes nothing, and a position below 1, before anything is written.</summary>
    private static void CheckChange(bool changesValues, int? position, string arguments)
    {
        if (!changesValues && position is null)
        {
            throw new AssistantToolException($"Nothing to change: give {arguments}.");
        }

        if (position < 1)
        {
            throw new AssistantToolException("The position starts at 1.");
        }
    }

    /// <summary>The move from the item's index among <paramref name="siblings"/> to <paramref name="position"/> (1-based, past the end = last).</summary>
    private static int Offset(IEnumerable<Guid> siblings, Guid id, int position)
    {
        List<Guid> ordered = [.. siblings];
        int from = ordered.IndexOf(id);
        int to = Math.Min(position, ordered.Count) - 1;

        // An item deleted meanwhile (from = -1) is reported by the service's move.
        return to - from;
    }

    private async Task<ProjectDto> LoadProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken).ConfigureAwait(false);
        ProjectOverview project = overview.Projects.FirstOrDefault(candidate => candidate.Project.Id == projectId) ?? throw UnknownProject(projectId);
        return ToDto(project, fullDescription: true);
    }

    private async Task<TopicDto> LoadTopicAsync(Guid topicId, CancellationToken cancellationToken)
    {
        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken).ConfigureAwait(false);
        foreach (ProjectOverview project in overview.Projects)
        {
            foreach (TopicOverview topic in project.Topics)
            {
                if (topic.Topic.Id == topicId)
                {
                    return new TopicDto(
                        ToolParsing.Id(topic.Topic.Id),
                        topic.Topic.Name,
                        topic.Topic.Description,
                        topic.Topic.IsArchived,
                        ToolParsing.Id(project.Project.Id),
                        project.Project.Name,
                        topic.OpenTasks,
                        topic.ClosedTasks,
                        topic.FollowUps);
                }
            }
        }

        throw UnknownTopic(topicId);
    }

    private static ProjectDto ToDto(ProjectOverview overview, bool fullDescription)
    {
        Project project = overview.Project;
        bool cut = !fullDescription && ToolParsing.IsCut(project.Description);
        return new ProjectDto(
            ToolParsing.Id(project.Id),
            project.Name,
            cut ? ToolParsing.Cut(project.Description) : project.Description,
            cut,
            project.IsArchived,
            [.. overview.Topics.Select(topic => new TopicSummaryDto(
                ToolParsing.Id(topic.Topic.Id),
                topic.Topic.Name,
                topic.Topic.IsArchived,
                topic.OpenTasks,
                topic.ClosedTasks,
                topic.FollowUps))]);
    }

    private static AssistantToolException UnknownProject(Guid id) => new($"No project has the id {id:D}.");

    private static AssistantToolException UnknownTopic(Guid id) => new($"No topic has the id {id:D}.");
}
