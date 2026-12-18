using System;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>The page an editor returns to when it closes.</summary>
public enum EditorOrigin
{
    /// <summary>The topic page of the request's topic.</summary>
    Topic,

    /// <summary>The Dashboard.</summary>
    Dashboard,
}

/// <summary>Opens the task editor: a new task in <paramref name="TopicId"/>, or the task <paramref name="TaskId"/>.</summary>
/// <param name="TopicId">The topic of a new task, and the topic page to return to.</param>
/// <param name="TaskId">The task to edit; <see langword="null"/> creates one.</param>
/// <param name="Origin">Where the editor returns.</param>
public sealed record TaskEditorRequest(Guid TopicId, Guid? TaskId, EditorOrigin Origin);

/// <summary>Opens the follow-up editor: a new follow-up in <paramref name="TopicId"/>, or the follow-up <paramref name="FollowUpId"/>.</summary>
/// <param name="TopicId">The topic of a new follow-up, and the topic page to return to.</param>
/// <param name="FollowUpId">The follow-up to edit; <see langword="null"/> creates one.</param>
public sealed record FollowUpEditorRequest(Guid TopicId, Guid? FollowUpId);
