using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Looks up the topic and project of a task or follow-up, for filtering by parent.</summary>
internal sealed class TopicIndex
{
    private readonly Dictionary<Guid, Topic> _topics;
    private readonly Dictionary<Guid, Project> _projects;

    public TopicIndex(IEnumerable<Topic> topics, IEnumerable<Project> projects)
    {
        _topics = topics.ToDictionary(t => t.Id);
        _projects = projects.ToDictionary(p => p.Id);
    }

    public Topic? Topic(Guid topicId) => _topics.GetValueOrDefault(topicId);

    public Project? ProjectOf(Guid topicId)
        => _topics.TryGetValue(topicId, out Topic? topic) ? _projects.GetValueOrDefault(topic.ProjectId) : null;

    /// <summary>The project of the topic, or <see langword="null"/> when the topic is unknown.</summary>
    public Guid? ProjectIdOf(Guid topicId) => _topics.TryGetValue(topicId, out Topic? topic) ? topic.ProjectId : null;

    /// <summary><see langword="true"/> when the topic or its project is archived.</summary>
    public bool IsUnderArchived(Guid topicId)
        => _topics.TryGetValue(topicId, out Topic? topic)
            && (topic.IsArchived || (_projects.TryGetValue(topic.ProjectId, out Project? project) && project.IsArchived));
}
