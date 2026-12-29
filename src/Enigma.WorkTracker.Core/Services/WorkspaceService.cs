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

/// <summary>A topic with its counts, and the project it is in.</summary>
public sealed record TopicInProject(Project Project, TopicOverview Topic);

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

    /// <summary>One topic, archived or not; <see langword="null"/> when it or its project does not exist.</summary>
    Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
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
        Dictionary<Guid, TopicCounts> counts = await CountAsync(cancellationToken).ConfigureAwait(false);

        ILookup<Guid, Topic> topicsByProject = topics
            .Where(t => includeArchived || !t.IsArchived)
            .ToLookup(t => t.ProjectId);

        List<ProjectOverview> overview = [];
        foreach (Project project in ProjectService.Ordered(projects).Where(p => includeArchived || !p.IsArchived))
        {
            List<TopicOverview> projectTopics = [];
            foreach (Topic topic in TopicService.Ordered(topicsByProject[project.Id]))
            {
                projectTopics.Add(counts.GetValueOrDefault(topic.Id).Of(topic));
            }

            overview.Add(new ProjectOverview(project, projectTopics));
        }

        return new WorkspaceOverview(overview);
    }

    public async Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        if (await _store.Topics.GetAsync(topicId, cancellationToken).ConfigureAwait(false) is not { } topic
            || await _store.Projects.GetAsync(topic.ProjectId, cancellationToken).ConfigureAwait(false) is not { } project)
        {
            return null;
        }

        Dictionary<Guid, TopicCounts> counts = await CountAsync(cancellationToken).ConfigureAwait(false);
        return new TopicInProject(project, counts.GetValueOrDefault(topicId).Of(topic));
    }

    private async Task<Dictionary<Guid, TopicCounts>> CountAsync(CancellationToken cancellationToken)
    {
        Dictionary<Guid, TopicCounts> counts = [];
        foreach (TaskCount tasks in await _store.Tasks.CountByTopicAsync(cancellationToken).ConfigureAwait(false))
        {
            TopicCounts soFar = counts.GetValueOrDefault(tasks.TopicId);
            counts[tasks.TopicId] = tasks.Status.IsClosed()
                ? soFar with { Closed = soFar.Closed + tasks.Count }
                : soFar with { Open = soFar.Open + tasks.Count };
        }

        foreach ((Guid topicId, int followUps) in await _store.FollowUps.CountByTopicAsync(cancellationToken).ConfigureAwait(false))
        {
            counts[topicId] = counts.GetValueOrDefault(topicId) with { FollowUps = followUps };
        }

        return counts;
    }

    /// <summary>The counts of one topic; the default value is a topic without any item.</summary>
    private readonly record struct TopicCounts(int Open, int Closed, int FollowUps)
    {
        public TopicOverview Of(Topic topic) => new(topic, Open, Closed, FollowUps);
    }
}
