using System.Collections.Generic;
using System.Collections.ObjectModel;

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
