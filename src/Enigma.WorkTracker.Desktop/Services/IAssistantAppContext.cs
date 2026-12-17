namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>What the app shows, told to the assistant with each message so that "here" and "this topic" mean something.</summary>
public interface IAssistantAppContext
{
    /// <summary>
    /// One line naming the project, and the topic, open in the app; <see langword="null"/> when none is.
    /// Called on the UI thread.
    /// </summary>
    string? Describe();
}
