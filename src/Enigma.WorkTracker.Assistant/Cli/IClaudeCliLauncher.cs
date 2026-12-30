using System;
using System.Collections.Generic;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>
/// The one place that starts Claude Code: the located executable, in the assistant's folder, with the
/// environment of the sign-in chosen in Settings. A turn and the status check go through it, so they
/// cannot disagree on the account.
/// </summary>
public interface IClaudeCliLauncher
{
    /// <summary>Reads where Claude Code is and how it signs in, once, for the processes of one operation.</summary>
    ClaudeCliTarget Resolve();

    /// <summary>
    /// Starts <paramref name="target"/>. The caller checks <see cref="AssistantSignIn.Problem"/> first when
    /// the process must sign in: a target without a usable key starts with no key at all.
    /// </summary>
    /// <exception cref="InvalidOperationException">The target has no executable.</exception>
    IRunningProcess Start(ClaudeCliTarget target, IReadOnlyList<string> arguments, string? standardInput);
}
