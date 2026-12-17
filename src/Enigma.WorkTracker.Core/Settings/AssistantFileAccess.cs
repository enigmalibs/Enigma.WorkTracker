namespace Enigma.WorkTracker.Core.Settings;

/// <summary>What the assistant may do with files, besides the WorkTracker data it reaches through its tools.</summary>
public enum AssistantFileAccess
{
    /// <summary>No file access at all: the assistant works on the WorkTracker data only.</summary>
    None,

    /// <summary>
    /// Read, create and edit files inside the application's home folder, except WorkTracker's own data,
    /// settings, logs and assistant files. No shell.
    /// </summary>
    AppDirectory,

    /// <summary>
    /// Every permission check bypassed: shell commands, and any file the user's account can reach.
    /// </summary>
    Unlimited,
}
