using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>What to start: the executable, its arguments, its working directory, and its input.</summary>
/// <param name="RemovedEnvironmentVariables">Variables taken out of the inherited environment.</param>
/// <param name="StandardInput">Written to stdin, which is then closed; <see langword="null"/> closes it at once.</param>
public sealed record ProcessSpec(
    string FileName,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    IReadOnlyList<string> RemovedEnvironmentVariables,
    string? StandardInput)
{
    /// <summary>
    /// Variables set in the child's environment, after the removals. A value may be a secret (an API key):
    /// it goes to the child only, never to a log.
    /// </summary>
    public IReadOnlyDictionary<string, string> EnvironmentVariables { get; init; } = ReadOnlyDictionary<string, string>.Empty;
}

/// <summary>Starts child processes.</summary>
public interface IProcessRunner
{
    IRunningProcess Start(ProcessSpec spec);
}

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

/// <summary>Runs real processes through <see cref="Process"/>.</summary>
public sealed class SystemProcessRunner : IProcessRunner
{
    public IRunningProcess Start(ProcessSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);

        ProcessStartInfo startInfo = new()
        {
            FileName = spec.FileName,
            WorkingDirectory = spec.WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        // ArgumentList quotes each item, and keeps an empty string as an argument of its own.
        foreach (string argument in spec.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (string variable in spec.RemovedEnvironmentVariables)
        {
            startInfo.Environment.Remove(variable);
        }

        foreach ((string variable, string value) in spec.EnvironmentVariables)
        {
            startInfo.Environment[variable] = value;
        }

        Process process = new() { StartInfo = startInfo };
        process.Start();
        return new SystemRunningProcess(process, spec.StandardInput);
    }

    private sealed class SystemRunningProcess : IRunningProcess
    {
        private readonly Process _process;
        private readonly Task<string> _error;
        private readonly Task _input;

        public SystemRunningProcess(Process process, string? standardInput)
        {
            _process = process;
            _error = process.StandardError.ReadToEndAsync();
            _input = WriteInputAsync(process.StandardInput, standardInput);
        }

        public async IAsyncEnumerable<string> ReadLinesAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            while (await _process.StandardOutput.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                yield return line;
            }
        }

        public Task<string> ReadErrorAsync(CancellationToken cancellationToken = default) => _error.WaitAsync(cancellationToken);

        public async Task<int> WaitForExitAsync(CancellationToken cancellationToken = default)
        {
            await _process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return _process.ExitCode;
        }

        public void Kill()
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
                // Exited between the check and the kill.
            }
            catch (Win32Exception)
            {
                // Already exiting; nothing left to stop.
            }
        }

        public async ValueTask DisposeAsync()
        {
            Kill();
            try
            {
                await _input.ConfigureAwait(false);
            }
            catch (IOException)
            {
                // The process closed stdin before reading it all; its exit says why.
            }

            _process.Dispose();
        }

        private static async Task WriteInputAsync(StreamWriter stdin, string? text)
        {
            try
            {
                if (!string.IsNullOrEmpty(text))
                {
                    await stdin.WriteAsync(text).ConfigureAwait(false);
                    await stdin.FlushAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                stdin.Close();
            }
        }
    }
}
