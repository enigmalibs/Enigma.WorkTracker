using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>
/// Whether Claude Code is installed and can sign in the way Settings ask for. Never carries the account's
/// e-mail or organization, nor an API key.
/// </summary>
/// <param name="Authentication">The sign-in the check was made for.</param>
/// <param name="IsLoggedIn">
/// For the subscription, what Claude Code says of its own login; for an API key, whether a readable key is
/// saved (Claude Code cannot tell whether Anthropic accepts it before a message is sent).
/// </param>
/// <param name="AuthMethod"><c>claude.ai</c> for the subscription login, <c>api_key</c> for a saved key.</param>
/// <param name="SignInProblem">Why the chosen sign-in cannot be used, for the user; <see langword="null"/> when it can.</param>
/// <param name="Problem">What could not be checked, for the user; <see langword="null"/> when everything was read.</param>
public sealed record ClaudeCliStatus(
    bool IsInstalled,
    string? ExecutablePath,
    string? Version,
    AssistantAuthentication Authentication,
    bool IsLoggedIn,
    string? AuthMethod,
    string? SubscriptionType,
    string? SignInProblem,
    string? Problem)
{
    /// <summary>What Claude Code calls the login of a Claude subscription.</summary>
    public const string SubscriptionAuthMethod = "claude.ai";

    /// <summary>What Claude Code calls a sign-in with an API key.</summary>
    public const string ApiKeyAuthMethod = "api_key";

    /// <summary>Installed, and signed in with the account chosen in Settings: the assistant can answer.</summary>
    public bool IsReady
        => IsInstalled
           && IsLoggedIn
           && AuthMethod == (Authentication == AssistantAuthentication.Subscription ? SubscriptionAuthMethod : ApiKeyAuthMethod);
}

/// <summary>Asks the installed Claude Code for its version and, for the subscription, its sign-in state.</summary>
public interface IClaudeCliStatusService
{
    Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IClaudeCliStatusService"/>
public sealed class ClaudeCliStatusService : IClaudeCliStatusService
{
    private static readonly TimeSpan DefaultCommandTimeout = TimeSpan.FromSeconds(15);

    private readonly IClaudeCliLauncher _launcher;
    private readonly TimeSpan _commandTimeout;

    public ClaudeCliStatusService(IClaudeCliLauncher launcher)
        : this(launcher, DefaultCommandTimeout)
    {
    }

    internal ClaudeCliStatusService(IClaudeCliLauncher launcher, TimeSpan commandTimeout)
    {
        _launcher = launcher;
        _commandTimeout = commandTimeout;
    }

    public async Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        ClaudeCliTarget target = _launcher.Resolve();
        AssistantSignIn signIn = target.SignIn;
        if (target.Executable is not { } executable)
        {
            return new ClaudeCliStatus(false, null, null, signIn.Authentication, false, null, null, signIn.Problem, null);
        }

        // Neither command below needs the key, so it stays out of their environment.
        ClaudeCliTarget probe = target with { SignIn = signIn with { ApiKey = null } };
        List<string> problems = [];

        string? version = null;
        CommandResult versionResult = await RunAsync(probe, ["--version"], cancellationToken).ConfigureAwait(false);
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

        if (signIn.Authentication == AssistantAuthentication.ApiKey)
        {
            // "auth status" answers "api_key" for any value of the variable, a refused key included: it
            // would add nothing to knowing that a readable key is saved.
            bool hasKey = signIn.Problem is null;
            return new ClaudeCliStatus(true, executable, version, signIn.Authentication, hasKey, hasKey ? ClaudeCliStatus.ApiKeyAuthMethod : null, null, signIn.Problem, Join(problems));
        }

        bool loggedIn = false;
        string? authMethod = null;
        string? subscriptionType = null;
        CommandResult authResult = await RunAsync(probe, ["auth", "status"], cancellationToken).ConfigureAwait(false);
        if (authResult.Problem is { } authProblem)
        {
            problems.Add(authProblem);
        }
        else if (!TryReadAuthStatus(authResult.Output, out loggedIn, out authMethod, out subscriptionType))
        {
            problems.Add("The sign-in status of Claude Code could not be read.");
        }

        return new ClaudeCliStatus(true, executable, version, signIn.Authentication, loggedIn, authMethod, subscriptionType, signIn.Problem, Join(problems));
    }

    private static string? Join(List<string> problems) => problems.Count == 0 ? null : string.Join(" ", problems);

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

    private async Task<CommandResult> RunAsync(ClaudeCliTarget target, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        string command = string.Join(' ', arguments);
        IRunningProcess process;
        try
        {
            process = _launcher.Start(target, arguments, standardInput: null);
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
