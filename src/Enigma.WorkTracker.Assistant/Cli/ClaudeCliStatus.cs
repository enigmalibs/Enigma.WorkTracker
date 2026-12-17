using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>Whether Claude Code is installed and signed in. Never carries the account's e-mail or organization.</summary>
/// <param name="AuthMethod"><c>claude.ai</c> for the subscription login.</param>
/// <param name="Problem">What could not be checked, for the user; <see langword="null"/> when everything was read.</param>
public sealed record ClaudeCliStatus(
    bool IsInstalled,
    string? ExecutablePath,
    string? Version,
    bool IsLoggedIn,
    string? AuthMethod,
    string? SubscriptionType,
    string? Problem);

/// <summary>Asks the installed Claude Code for its version and sign-in state.</summary>
public interface IClaudeCliStatusService
{
    Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IClaudeCliStatusService"/>
public sealed class ClaudeCliStatusService : IClaudeCliStatusService
{
    private static readonly TimeSpan DefaultCommandTimeout = TimeSpan.FromSeconds(15);

    private readonly IClaudeCliLocator _locator;
    private readonly IProcessRunner _runner;
    private readonly IAppPaths _paths;
    private readonly TimeSpan _commandTimeout;

    public ClaudeCliStatusService(IClaudeCliLocator locator, IProcessRunner runner, IAppPaths paths)
        : this(locator, runner, paths, DefaultCommandTimeout)
    {
    }

    internal ClaudeCliStatusService(IClaudeCliLocator locator, IProcessRunner runner, IAppPaths paths, TimeSpan commandTimeout)
    {
        _locator = locator;
        _runner = runner;
        _paths = paths;
        _commandTimeout = commandTimeout;
    }

    public async Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        string? executable = _locator.Locate();
        if (executable is null)
        {
            return new ClaudeCliStatus(false, null, null, false, null, null, null);
        }

        Directory.CreateDirectory(_paths.AssistantDirectory);
        List<string> problems = [];

        string? version = null;
        CommandResult versionResult = await RunAsync(executable, ["--version"], cancellationToken).ConfigureAwait(false);
        if (versionResult.Problem is { } versionProblem)
        {
            problems.Add(versionProblem);
        }
        else if (FirstLine(versionResult.Output) is { } line)
        {
            int space = line.IndexOf(' ', StringComparison.Ordinal);
            version = space < 0 ? line : line[..space];
        }
        else
        {
            problems.Add("Claude Code did not report its version.");
        }

        bool loggedIn = false;
        string? authMethod = null;
        string? subscriptionType = null;
        CommandResult authResult = await RunAsync(executable, ["auth", "status"], cancellationToken).ConfigureAwait(false);
        if (authResult.Problem is { } authProblem)
        {
            problems.Add(authProblem);
        }
        else if (!TryReadAuthStatus(authResult.Output, out loggedIn, out authMethod, out subscriptionType))
        {
            problems.Add("The sign-in status of Claude Code could not be read.");
        }

        return new ClaudeCliStatus(true, executable, version, loggedIn, authMethod, subscriptionType, problems.Count == 0 ? null : string.Join(" ", problems));
    }

    // Only these three properties are read: the output also holds the e-mail address and organization,
    // which are neither kept nor logged.
    private static bool TryReadAuthStatus(string output, out bool loggedIn, out string? authMethod, out string? subscriptionType)
    {
        loggedIn = false;
        authMethod = null;
        subscriptionType = null;
        int start = output.IndexOf('{', StringComparison.Ordinal);
        if (start < 0)
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(output.AsMemory(start));
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("loggedIn", out JsonElement loggedInValue)
                || loggedInValue.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                return false;
            }

            loggedIn = loggedInValue.GetBoolean();
            authMethod = root.TryGetProperty("authMethod", out JsonElement method) && method.ValueKind == JsonValueKind.String ? method.GetString() : null;
            subscriptionType = root.TryGetProperty("subscriptionType", out JsonElement type) && type.ValueKind == JsonValueKind.String ? type.GetString() : null;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? FirstLine(string output)
    {
        foreach (string line in output.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                return trimmed;
            }
        }

        return null;
    }

    private async Task<CommandResult> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        string command = string.Join(' ', arguments);
        IRunningProcess process;
        try
        {
            process = _runner.Start(new ProcessSpec(executable, arguments, _paths.AssistantDirectory, ClaudeCliAssistantClient.RemovedEnvironmentVariables, StandardInput: null));
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return new CommandResult(string.Empty, $"Claude Code could not be started: {exception.Message}");
        }

        await using (process.ConfigureAwait(false))
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_commandTimeout);
            try
            {
                List<string> lines = [];
                await foreach (string line in process.ReadLinesAsync(timeout.Token).ConfigureAwait(false))
                {
                    lines.Add(line);
                }

                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                return new CommandResult(string.Join('\n', lines), Problem: null);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                process.Kill();
                return new CommandResult(string.Empty, $"Claude Code did not answer \"{command}\" within {_commandTimeout.TotalSeconds:0} seconds.");
            }
        }
    }

    private sealed record CommandResult(string Output, string? Problem);
}
