using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IAssistantConversation"/> that answers every message with <see cref="Events"/>.</summary>
public sealed class ScriptedConversation : IAssistantConversation
{
    /// <summary>What a turn reports, in order.</summary>
    public List<AssistantEvent> Events { get; } = [];

    /// <summary>Thrown after the events.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Whether a turn, after its events, goes on until it is cancelled.</summary>
    public bool NeverEnds { get; set; }

    /// <summary>The messages sent, with what the app showed.</summary>
    public List<(string Text, string? Context)> Sent { get; } = [];

    public int Resets { get; private set; }

    public Guid SessionId { get; } = Guid.NewGuid();

    public bool HasStarted => Sent.Count > 0;

    public void Reset() => Resets++;

    public async IAsyncEnumerable<AssistantEvent> SendAsync(string userText, string? appContext = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Sent.Add((userText, appContext));
        foreach (AssistantEvent assistantEvent in Events)
        {
            yield return assistantEvent;
        }

        if (NeverEnds)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        if (Failure is { } failure)
        {
            throw failure;
        }
    }
}
