using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>A topic with the number of its open tasks, closed tasks and follow-ups.</summary>
public sealed record TopicOverview(Topic Topic, int OpenTasks, int ClosedTasks, int FollowUps);

/// <summary>A project with its topics, in order.</summary>
public sealed record ProjectOverview(Project Project, IReadOnlyList<TopicOverview> Topics);

/// <summary>Every project with its topics, in order.</summary>
public sealed record WorkspaceOverview(IReadOnlyList<ProjectOverview> Projects);

/// <summary>The tree of projects and topics, with counts, read in one pass over the store.</summary>
public interface IWorkspaceService
{
    /// <summary>
    /// Projects in their order, each with its topics in their order. Without <paramref name="includeArchived"/>,
    /// archived projects and archived topics are left out.
    /// </summary>
    Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="IWorkspaceService"/>.</summary>
public sealed class WorkspaceService : IWorkspaceService
{
    private readonly IWorkTrackerStore _store;

    public WorkspaceService(IWorkTrackerStore store)
    {
        _store = store;
    }

    public async Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Project> projects = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<TaskItem> tasks = await _store.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<FollowUp> followUps = await _store.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false);

        Dictionary<Guid, (int Open, int Closed)> taskCounts = [];
        foreach (TaskItem task in tasks)
        {
            (int open, int closed) = taskCounts.GetValueOrDefault(task.TopicId);
            taskCounts[task.TopicId] = task.Status.IsClosed() ? (open, closed + 1) : (open + 1, closed);
        }

        Dictionary<Guid, int> followUpCounts = followUps
            .GroupBy(f => f.TopicId)
            .ToDictionary(group => group.Key, group => group.Count());

        ILookup<Guid, Topic> topicsByProject = topics
            .Where(t => includeArchived || !t.IsArchived)
            .ToLookup(t => t.ProjectId);

        List<ProjectOverview> overview = [];
        foreach (Project project in ProjectService.Ordered(projects).Where(p => includeArchived || !p.IsArchived))
        {
            List<TopicOverview> projectTopics = [];
            foreach (Topic topic in TopicService.Ordered(topicsByProject[project.Id]))
            {
                (int open, int closed) = taskCounts.GetValueOrDefault(topic.Id);
                projectTopics.Add(new TopicOverview(topic, open, closed, followUpCounts.GetValueOrDefault(topic.Id)));
            }

            overview.Add(new ProjectOverview(project, projectTopics));
        }

        return new WorkspaceOverview(overview);
    }
}
