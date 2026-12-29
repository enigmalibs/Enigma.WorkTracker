using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>A topic with its counts, and the project it is in.</summary>
public sealed record TopicInProject(Project Project, TopicOverview Topic);
