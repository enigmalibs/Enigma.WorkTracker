using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>A topic with the number of its open tasks, closed tasks and follow-ups.</summary>
public sealed record TopicOverview(Topic Topic, int OpenTasks, int ClosedTasks, int FollowUps);
