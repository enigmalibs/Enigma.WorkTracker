using System;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>How many tasks of a topic have a status.</summary>
public sealed record TaskCount(Guid TopicId, TaskItemStatus Status, int Count);
