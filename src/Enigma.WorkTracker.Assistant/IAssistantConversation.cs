using System;
using System.Collections.Generic;
using System.Threading;

namespace Enigma.WorkTracker.Assistant;

/// <summary>The one chat of the application run: a Claude Code session continued turn after turn.</summary>
public interface IAssistantConversation
{
    Guid SessionId { get; }

    /// <summary>Whether a turn of <see cref="SessionId"/> completed, so the next one resumes it.</summary>
    bool HasStarted { get; }

    /// <summary>Starts a new session at the next message.</summary>
    void Reset();

    /// <summary>
    /// Sends one user message, with the current date and time and, when given, <paramref name="appContext"/>
    /// (what the app shows, such as the open topic), and streams the turn.
    /// </summary>
    IAsyncEnumerable<AssistantEvent> SendAsync(string userText, string? appContext = null, CancellationToken cancellationToken = default);
}
