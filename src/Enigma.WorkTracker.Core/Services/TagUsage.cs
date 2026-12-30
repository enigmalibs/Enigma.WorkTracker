namespace Enigma.WorkTracker.Core.Services;

/// <summary>A tag and the number of tasks that carry it.</summary>
public sealed record TagUsage(string Tag, int Count);
