using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Every project with its topics, in order.</summary>
public sealed record WorkspaceOverview(IReadOnlyList<ProjectOverview> Projects);
