using System.Collections.Generic;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>Projects, topics, tasks and follow-ups taken together: what an export writes and an import reads.</summary>
/// <param name="Projects">The projects.</param>
/// <param name="Topics">The topics; each one's project is in <paramref name="Projects"/> once validated.</param>
/// <param name="Tasks">The tasks; each one's topic is in <paramref name="Topics"/> once validated.</param>
/// <param name="FollowUps">The follow-ups; each one's topic is in <paramref name="Topics"/> once validated.</param>
public sealed record WorkspaceData(
    IReadOnlyList<Project> Projects,
    IReadOnlyList<Topic> Topics,
    IReadOnlyList<TaskItem> Tasks,
    IReadOnlyList<FollowUp> FollowUps)
{
    /// <summary>Gets data without any item.</summary>
    public static WorkspaceData Empty { get; } = new([], [], [], []);

    /// <summary>Gets the number of items, the four lists added.</summary>
    public int Count => Projects.Count + Topics.Count + Tasks.Count + FollowUps.Count;
}
