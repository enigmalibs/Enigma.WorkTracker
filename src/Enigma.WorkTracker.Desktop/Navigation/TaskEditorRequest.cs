using System;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Opens the task editor: a new task in <paramref name="TopicId"/>, or the task <paramref name="TaskId"/>.</summary>
/// <param name="TopicId">The topic of a new task, and the topic page to return to.</param>
/// <param name="TaskId">The task to edit; <see langword="null"/> creates one.</param>
/// <param name="Origin">Where the editor returns.</param>
public sealed record TaskEditorRequest(Guid TopicId, Guid? TaskId, EditorOrigin Origin);
