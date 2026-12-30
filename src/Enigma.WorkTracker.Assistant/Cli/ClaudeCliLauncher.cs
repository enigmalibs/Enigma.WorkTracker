using System;
using System.Collections.Generic;
using System.IO;
using Enigma.WorkTracker.Core;

namespace Enigma.WorkTracker.Assistant.Cli;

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
