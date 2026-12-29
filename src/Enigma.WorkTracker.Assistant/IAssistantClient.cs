using System;
using System.Collections.Generic;
using System.Threading;
using Enigma.WorkTracker.Assistant.Cli;

namespace Enigma.WorkTracker.Assistant;

/// <summary>Runs one assistant turn and streams what happens.</summary>
public interface IAssistantClient
{
    /// <summary>
    /// Runs one turn. Problems the user can act on end the stream with a <see cref="TurnFailed"/>;
    /// cancellation stops the turn and throws <see cref="OperationCanceledException"/>.
    /// </summary>
    IAsyncEnumerable<AssistantEvent> RunTurnAsync(string prompt, ClaudeTurnOptions options, CancellationToken cancellationToken = default);
}
