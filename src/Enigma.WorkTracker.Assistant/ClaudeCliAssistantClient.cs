using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging;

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

/// <summary>
/// One headless Claude Code process per turn, signed in as Settings say: with the saved API key, or with
/// the Claude subscription Claude Code holds a login for.
/// </summary>
public sealed partial class ClaudeCliAssistantClient : IAssistantClient
{
    internal const string NotFoundMessage = "Claude Code was not found. Install it, or set its path in Settings > Assistant.";
    internal const string TimeoutMessage = "The assistant did not answer within 10 minutes.";
    internal const string RefusedApiKeyMessage = "Anthropic refused the API key. Check it in Settings > Assistant sign-in, or choose your Claude subscription there.";

    /// <summary>What Claude Code reports as its key source when it uses its own login.</summary>
    private const string NoApiKeySource = "none";

    /// <summary>The HTTP status of an API key Anthropic does not accept.</summary>
    private const int UnauthorizedStatus = 401;

    private const int MaxErrorLength = 2000;
    private static readonly TimeSpan DefaultTurnTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ExitGracePeriod = TimeSpan.FromSeconds(5);

    private readonly IClaudeCliLauncher _launcher;
    private readonly IAppPaths _paths;
    private readonly ILogger<ClaudeCliAssistantClient> _logger;
    private readonly TimeSpan _turnTimeout;

    public ClaudeCliAssistantClient(IClaudeCliLauncher launcher, IAppPaths paths, ILogger<ClaudeCliAssistantClient> logger)
        : this(launcher, paths, logger, DefaultTurnTimeout)
    {
    }

    internal ClaudeCliAssistantClient(IClaudeCliLauncher launcher, IAppPaths paths, ILogger<ClaudeCliAssistantClient> logger, TimeSpan turnTimeout)
    {
        _launcher = launcher;
        _paths = paths;
        _logger = logger;
        _turnTimeout = turnTimeout;
    }

    public async IAsyncEnumerable<AssistantEvent> RunTurnAsync(
        string prompt,
        ClaudeTurnOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(options);

        ClaudeCliTarget target = _launcher.Resolve();
        if (target.Executable is null)
        {
            yield return new TurnFailed(NotFoundMessage);
            yield break;
        }

        // Without this stop, a turn that should use an API key would start with none, and Claude Code
        // would fall back to its own login: the subscription the user did not choose.
        AssistantSignIn signIn = target.SignIn;
        if (signIn.Problem is { } problem)
        {
            yield return new TurnFailed(problem);
            yield break;
        }

        if (options.FileAccess != AssistantFileAccess.None)
        {
            Directory.CreateDirectory(_paths.FilesDirectory);
        }

        ClaudeTurnOptions turn = options with
        {
            SystemPrompt = AssistantSystemPrompt.WithFileAccess(options.SystemPrompt, options.FileAccess, _paths.RootDirectory, _paths.FilesDirectory),
            AppDirectory = _paths.RootDirectory,
        };
        LogTurnStarting(options.FileAccess, signIn.Authentication);

        using CancellationTokenSource timeout = new(_turnTimeout);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        long started = Stopwatch.GetTimestamp();
        IRunningProcess process = _launcher.Start(target, ClaudeCliArguments.Build(turn), prompt);
        try
        {
            ClaudeStreamParser parser = new();
            bool completed = false;
            bool timedOut = false;

            IAsyncEnumerator<string> lines = process.ReadLinesAsync(linked.Token).GetAsyncEnumerator(linked.Token);
            try
            {
                while (true)
                {
                    bool hasLine;
                    try
                    {
                        hasLine = await lines.MoveNextAsync().ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                    {
                        timedOut = true;
                        break;
                    }

                    if (!hasLine)
                    {
                        break;
                    }

                    int skipped = parser.SkippedLines;
                    IReadOnlyList<AssistantEvent> events = parser.Parse(lines.Current);
                    if (parser.SkippedLines > skipped)
                    {
                        LogLineSkipped(lines.Current.Length);
                    }

                    foreach (AssistantEvent assistantEvent in events)
                    {
                        if (assistantEvent is SessionInitialized { ApiKeySource: { } source } && UsesAKey(source) != (signIn.Authentication == AssistantAuthentication.ApiKey))
                        {
                            LogUnexpectedSignIn(signIn.Authentication, source);
                        }

                        completed |= assistantEvent is TurnCompleted;
                        if (assistantEvent is TurnCompleted { IsError: true, ApiErrorStatus: UnauthorizedStatus } refused && signIn.Authentication == AssistantAuthentication.ApiKey)
                        {
                            // Claude Code's own text ("Fix external API key") names nothing the user can open.
                            LogApiKeyRefused();
                            yield return refused with { ResultText = RefusedApiKeyMessage };
                            continue;
                        }

                        yield return assistantEvent;
                    }
                }
            }
            finally
            {
                await lines.DisposeAsync().ConfigureAwait(false);
            }

            if (timedOut)
            {
                process.Kill();
                LogTimedOut((long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                yield return new TurnFailed(TimeoutMessage);
                yield break;
            }

            // stdout is closed: give the CLI a moment to finish writing its session before anything kills it.
            int? exitCode = await WaitForExitAsync(process, cancellationToken).ConfigureAwait(false);
            if (!completed)
            {
                string error = (await process.ReadErrorAsync(cancellationToken).ConfigureAwait(false)).Trim();
                yield return new TurnFailed(error.Length > 0
                    ? error[..Math.Min(error.Length, MaxErrorLength)]
                    : $"Claude Code exited with code {exitCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"}.");
            }

            LogTurnFinished((long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, completed, parser.SkippedLines);
        }
        finally
        {
            process.Kill();
            await process.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async Task<int?> WaitForExitAsync(IRunningProcess process, CancellationToken cancellationToken)
    {
        using CancellationTokenSource grace = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        grace.CancelAfter(ExitGracePeriod);
        try
        {
            return await process.WaitForExitAsync(grace.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;   // Still running after the grace period: the caller kills it.
        }
    }

    private static bool UsesAKey(string apiKeySource) => !string.Equals(apiKeySource, NoApiKeySource, StringComparison.OrdinalIgnoreCase);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Claude Code did not sign in as chosen in the settings for this turn (chosen: {Authentication}, apiKeySource: {ApiKeySource}).")]
    private partial void LogUnexpectedSignIn(AssistantAuthentication authentication, string apiKeySource);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Anthropic refused the saved API key for this turn (HTTP 401).")]
    private partial void LogApiKeyRefused();

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant turn starting with file access {FileAccess}, signed in with {Authentication}.")]
    private partial void LogTurnStarting(AssistantFileAccess fileAccess, AssistantAuthentication authentication);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant turn finished in {ElapsedMs} ms (result received: {Completed}, unreadable lines: {SkippedLines}).")]
    private partial void LogTurnFinished(long elapsedMs, bool completed, int skippedLines);

    // Never the line itself: it may hold what the user or the assistant wrote.
    [LoggerMessage(Level = LogLevel.Debug, Message = "A line of Claude Code's output, {Length} characters long, could not be read and was skipped.")]
    private partial void LogLineSkipped(int length);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Assistant turn stopped after {ElapsedMs} ms: no answer within the time limit.")]
    private partial void LogTimedOut(long elapsedMs);
}
