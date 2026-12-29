using System.Collections.Generic;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>A project with its topics, in order.</summary>
public sealed record ProjectOverview(Project Project, IReadOnlyList<TopicOverview> Topics);
