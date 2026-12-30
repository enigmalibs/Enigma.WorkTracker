namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>What Claude Code reported about the last turn; nothing before the first one.</summary>
/// <param name="UsedApiKey">Whether the turn was billed to the API key rather than to the subscription.</param>
/// <param name="FiveHourUtilization">How much of the subscription's 5-hour window is used, from 0 to 1.</param>
public sealed record AssistantUsage(string? Model = null, bool? UsedApiKey = null, double? FiveHourUtilization = null);
