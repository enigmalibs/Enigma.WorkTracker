using System;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>A topic and its project, by id and name.</summary>
public sealed record TopicLocation(Guid ProjectId, string ProjectName, Guid TopicId, string TopicName);
