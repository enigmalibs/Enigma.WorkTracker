namespace Enigma.WorkTracker.Core.Settings;

/// <summary>The user settings persisted in <c>settings.json</c>.</summary>
public sealed record AppSettings
{
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>The layout of a topic's page; a file written before it existed reads as side by side.</summary>
    public TopicSplitOrientation TopicSplit { get; init; } = TopicSplitOrientation.SideBySide;

    public ShellSettings Shell { get; init; } = new();

    public StorageSettings Storage { get; init; } = new();

    public ReminderSettings Reminders { get; init; } = new();

    public AssistantSettings Assistant { get; init; } = new();
}
