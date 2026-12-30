using System;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Opens the follow-up editor: a new follow-up in <paramref name="TopicId"/>, or the follow-up <paramref name="FollowUpId"/>.</summary>
/// <param name="TopicId">The topic of a new follow-up, and the topic page to return to.</param>
/// <param name="FollowUpId">The follow-up to edit; <see langword="null"/> creates one.</param>
public sealed record FollowUpEditorRequest(Guid TopicId, Guid? FollowUpId);
