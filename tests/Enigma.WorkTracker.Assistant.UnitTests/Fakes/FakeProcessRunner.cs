using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An <see cref="IProcessRunner"/> that starts nothing: each "process" replays scripted output.</summary>
public sealed class FakeProcessRunner : IProcessRunner
{
    private readonly Queue<FakeProcess> _scripts = new();

    public List<ProcessSpec> Started { get; } = [];

    public List<FakeProcess> Processes { get; } = [];

    /// <summary>Runs when a process starts, to play what the real program would do (write a file, …).</summary>
    public Action<ProcessSpec>? OnStart { get; set; }

    /// <summary>The next started process writes these stdout lines, this stderr, and exits with this code.</summary>
    public FakeProcess Enqueue(IEnumerable<string> lines, string error = "", int exitCode = 0, bool hangAfterLines = false)
    {
        FakeProcess process = new([.. lines], error, exitCode, hangAfterLines);
        _scripts.Enqueue(process);
        return process;
    }

    public IRunningProcess Start(ProcessSpec spec)
    {
        Started.Add(spec);
        OnStart?.Invoke(spec);
        FakeProcess process = _scripts.Count > 0 ? _scripts.Dequeue() : new FakeProcess([], string.Empty, 0, false);
        Processes.Add(process);
        return process;
    }

    public sealed class FakeProcess : IRunningProcess
    {
        private readonly IReadOnlyList<string> _lines;
        private readonly string _error;
        private readonly int _exitCode;
        private readonly bool _hangAfterLines;
        private readonly TaskCompletionSource _killed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public FakeProcess(IReadOnlyList<string> lines, string error, int exitCode, bool hangAfterLines)
        {
            _lines = lines;
            _error = error;
            _exitCode = exitCode;
            _hangAfterLines = hangAfterLines;
        }

        public int KillCount { get; private set; }

        public bool IsKilled => KillCount > 0;

        public bool IsDisposed { get; private set; }

        public async IAsyncEnumerable<string> ReadLinesAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (string line in _lines)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                yield return line;
            }

            if (_hangAfterLines)
            {
                // Like a CLI that never answers: only cancellation or a kill ends the wait.
                await Task.WhenAny(_killed.Task, Task.Delay(Timeout.Infinite, cancellationToken));
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        public Task<string> ReadErrorAsync(CancellationToken cancellationToken = default) => Task.FromResult(_error);

        public Task<int> WaitForExitAsync(CancellationToken cancellationToken = default) => Task.FromResult(_exitCode);

        public void Kill()
        {
            KillCount++;
            _killed.TrySetResult();
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }
}
