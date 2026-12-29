using System;
using System.Collections.Generic;
using System.IO;
using Enigma.WorkTracker.Core;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>The Claude Code to start now, as the settings describe it.</summary>
/// <param name="Executable">The native executable, or <see langword="null"/> when Claude Code is not found.</param>
/// <param name="SignIn">The account its processes use.</param>
public sealed record ClaudeCliTarget(string? Executable, AssistantSignIn SignIn);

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

/// <inheritdoc cref="IClaudeCliLauncher"/>
public sealed class ClaudeCliLauncher : IClaudeCliLauncher
{
    private readonly IClaudeCliLocator _locator;
    private readonly IProcessRunner _runner;
    private readonly IAppPaths _paths;
    private readonly IAssistantSignInService _signIn;

    public ClaudeCliLauncher(IClaudeCliLocator locator, IProcessRunner runner, IAppPaths paths, IAssistantSignInService signIn)
    {
        _locator = locator;
        _runner = runner;
        _paths = paths;
        _signIn = signIn;
    }

    public ClaudeCliTarget Resolve() => new(_locator.Locate(), _signIn.GetCurrent());

    public IRunningProcess Start(ClaudeCliTarget target, IReadOnlyList<string> arguments, string? standardInput)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(arguments);
        if (target.Executable is not { } executable)
        {
            throw new InvalidOperationException("Claude Code was not found: there is nothing to start.");
        }

        // The working directory never changes: the CLI keeps its sessions per directory.
        Directory.CreateDirectory(_paths.AssistantDirectory);
        ProcessSpec spec = new(executable, arguments, _paths.AssistantDirectory, ClaudeCliEnvironment.RemovedVariables, standardInput)
        {
            EnvironmentVariables = ClaudeCliEnvironment.SetVariables(target.SignIn),
        };
        return _runner.Start(spec);
    }
}
