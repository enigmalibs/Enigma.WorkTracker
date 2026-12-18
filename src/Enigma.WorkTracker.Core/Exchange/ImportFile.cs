using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>An import file's content, and the ids of its items that the store already holds.</summary>
/// <param name="Data">The file's projects, topics, tasks and follow-ups, validated.</param>
/// <param name="ExistingIds">
/// The ids of the items of <paramref name="Data"/> found in the store among the items of the same kind: an import
/// replaces those items.
/// </param>
public sealed record ImportFile(WorkspaceData Data, IReadOnlySet<Guid> ExistingIds);
