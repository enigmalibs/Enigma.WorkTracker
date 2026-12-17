using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>The "Project › Topic" list of the task and follow-up editors.</summary>
public static class TopicOptions
{
    /// <summary>
    /// Every active topic of an active project, in order. An archived topic, or a topic of an archived
    /// project, is offered only when it is <paramref name="currentTopicId"/>, suffixed "(archived)".
    /// </summary>
    public static IReadOnlyList<EditorOption<Guid>> Build(WorkspaceOverview overview, Guid currentTopicId)
    {
        ArgumentNullException.ThrowIfNull(overview);
        return
        [
            .. overview.Projects.SelectMany(project => project.Topics
                .Where(topic => (!project.Project.IsArchived && !topic.Topic.IsArchived) || topic.Topic.Id == currentTopicId)
                .Select(topic => new EditorOption<Guid>(
                    topic.Topic.Id,
                    project.Project.IsArchived || topic.Topic.IsArchived
                        ? $"{project.Project.Name} › {topic.Topic.Name} (archived)"
                        : $"{project.Project.Name} › {topic.Topic.Name}"))),
        ];
    }
}
