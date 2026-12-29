using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>A started child process.</summary>
public interface IRunningProcess : IAsyncDisposable
{
    /// <summary>The lines of stdout, until it closes.</summary>
    IAsyncEnumerable<string> ReadLinesAsync(CancellationToken cancellationToken = default);

    /// <summary>The whole of stderr, read concurrently from the start.</summary>
    Task<string> ReadErrorAsync(CancellationToken cancellationToken = default);

    Task<int> WaitForExitAsync(CancellationToken cancellationToken = default);

    /// <summary>Kills the entire process tree; does nothing once it has exited.</summary>
    void Kill();
}
