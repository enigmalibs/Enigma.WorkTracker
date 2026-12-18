using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>
/// The checkbox tree of an export or an import: project → topic → a <c>Tasks</c> and a <c>Timeline</c> group →
/// the tasks and follow-ups. Everything is selected at first. Unchecking a node unchecks everything under it;
/// checking a node checks everything under it and every node above it, so <see cref="Selected"/> is always closed.
/// </summary>
public sealed class ExchangeTree
{
    private ExchangeTree(IReadOnlyList<ExchangeNode> roots)
    {
        Roots = roots;
    }

    /// <summary>Gets the project nodes, in display order.</summary>
    public IReadOnlyList<ExchangeNode> Roots { get; }

    /// <summary>
    /// Builds the tree of <paramref name="data"/>: projects and topics in display order; under a topic, a task group
    /// when it has tasks (open ones first, then by title) and a follow-up group when it has follow-ups (newest
    /// first). An item whose parent is not in <paramref name="data"/> is left out.
    /// </summary>
    /// <param name="data">The items to list.</param>
    /// <param name="existingIds">The ids the store already holds, which mark their nodes as <see cref="ExchangeNode.Exists"/>.</param>
    public static ExchangeTree Build(WorkspaceData data, IReadOnlySet<Guid>? existingIds = null)
    {
        ArgumentNullException.ThrowIfNull(data);

        bool Exists(Guid id) => existingIds?.Contains(id) == true;

        ILookup<Guid, Topic> topicsByProject = data.Topics.ToLookup(t => t.ProjectId);
        ILookup<Guid, TaskItem> tasksByTopic = data.Tasks.ToLookup(t => t.TopicId);
        ILookup<Guid, FollowUp> followUpsByTopic = data.FollowUps.ToLookup(f => f.TopicId);
        List<ExchangeNode> roots = [];
        foreach (Project project in ProjectService.Ordered(data.Projects))
        {
            ExchangeNode projectNode = new(ExchangeNodeKind.Project, null, Exists(project.Id)) { Project = project };
            roots.Add(projectNode);
            foreach (Topic topic in TopicService.Ordered(topicsByProject[project.Id]))
            {
                ExchangeNode topicNode = new(ExchangeNodeKind.Topic, projectNode, Exists(topic.Id)) { Topic = topic };
                List<TaskItem> tasks =
                [
                    .. tasksByTopic[topic.Id]
                        .OrderBy(t => t.Status.IsClosed())
                        .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase),
                ];
                if (tasks.Count > 0)
                {
                    ExchangeNode group = new(ExchangeNodeKind.TaskGroup, topicNode, exists: false);
                    foreach (TaskItem task in tasks)
                    {
                        _ = new ExchangeNode(ExchangeNodeKind.Task, group, Exists(task.Id)) { TaskItem = task };
                    }
                }

                List<FollowUp> followUps =
                [
                    .. followUpsByTopic[topic.Id]
                        .OrderByDescending(f => f.OccurredAt)
                        .ThenByDescending(f => f.CreatedAt),
                ];
                if (followUps.Count > 0)
                {
                    ExchangeNode group = new(ExchangeNodeKind.FollowUpGroup, topicNode, exists: false);
                    foreach (FollowUp followUp in followUps)
                    {
                        _ = new ExchangeNode(ExchangeNodeKind.FollowUp, group, Exists(followUp.Id)) { FollowUp = followUp };
                    }
                }
            }
        }

        return new ExchangeTree(roots);
    }

    /// <summary>Checks or unchecks every node.</summary>
    public void SetAll(bool isChecked)
    {
        foreach (ExchangeNode root in Roots)
        {
            root.SetChecked(isChecked);
        }
    }

    /// <summary>Gets the items of the selected nodes, in tree order: always a closed selection.</summary>
    public WorkspaceData Selected()
    {
        List<Project> projects = [];
        List<Topic> topics = [];
        List<TaskItem> tasks = [];
        List<FollowUp> followUps = [];
        foreach (ExchangeNode node in Included())
        {
            switch (node.Kind)
            {
                case ExchangeNodeKind.Project:
                    projects.Add(node.Project!);
                    break;
                case ExchangeNodeKind.Topic:
                    topics.Add(node.Topic!);
                    break;
                case ExchangeNodeKind.Task:
                    tasks.Add(node.TaskItem!);
                    break;
                case ExchangeNodeKind.FollowUp:
                    followUps.Add(node.FollowUp!);
                    break;
            }
        }

        return new WorkspaceData(projects, topics, tasks, followUps);
    }

    /// <summary>Counts the selected items by kind.</summary>
    public ExchangeCounts CountSelected() => Count(Included());

    /// <summary>Counts the selected items the store already holds, by kind: what an import would replace.</summary>
    public ExchangeCounts CountSelectedExisting() => Count(Included().Where(n => n.Exists));

    private static ExchangeCounts Count(IEnumerable<ExchangeNode> nodes)
    {
        int projects = 0;
        int topics = 0;
        int tasks = 0;
        int followUps = 0;
        foreach (ExchangeNode node in nodes)
        {
            switch (node.Kind)
            {
                case ExchangeNodeKind.Project:
                    projects++;
                    break;
                case ExchangeNodeKind.Topic:
                    topics++;
                    break;
                case ExchangeNodeKind.Task:
                    tasks++;
                    break;
                case ExchangeNodeKind.FollowUp:
                    followUps++;
                    break;
            }
        }

        return new ExchangeCounts(projects, topics, tasks, followUps);
    }

    // The selected nodes, depth first. An unselected node has nothing selected under it (rule 1 and rule 2).
    private IEnumerable<ExchangeNode> Included()
    {
        Stack<ExchangeNode> pending = new(Roots.Reverse());
        while (pending.Count > 0)
        {
            ExchangeNode node = pending.Pop();
            if (!node.IsIncluded)
            {
                continue;
            }

            yield return node;
            for (int i = node.Children.Count - 1; i >= 0; i--)
            {
                pending.Push(node.Children[i]);
            }
        }
    }
}
