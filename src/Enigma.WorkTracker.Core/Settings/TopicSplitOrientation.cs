namespace Enigma.WorkTracker.Core.Settings;

/// <summary>How a topic's page shares its room between the tasks and the timeline.</summary>
public enum TopicSplitOrientation
{
    /// <summary>The tasks on the left, the timeline on the right.</summary>
    SideBySide,

    /// <summary>The tasks above the timeline.</summary>
    Stacked,
}
