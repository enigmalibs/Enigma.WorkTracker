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

/// <summary>One headless Claude Code process per turn, signed in with the user's Claude subscription.</summary>
public sealed partial class ClaudeCliAssistantClient : IAssistantClient
{
    /// <summary>Variables that would bill an API key or another provider instead of the subscription.</summary>
    public static readonly IReadOnlyList<string> RemovedEnvironmentVariables =
    [
        "ANTHROPIC_API_KEY",
        "ANTHROPIC_AUTH_TOKEN",
        "ANTHROPIC_BASE_URL",
        "CLAUDE_CODE_USE_BEDROCK",
        "CLAUDE_CODE_USE_VERTEX",
        "CLAUDE_CODE_USE_FOUNDRY",
    ];

    internal const string NotFoundMessage = "Claude Code was not found. Install it, or set its path in Settings > Assistant.";
    internal const string TimeoutMessage = "The assistant did not answer within 10 minutes.";

    private const int MaxErrorLength = 2000;
    private static readonly TimeSpan DefaultTurnTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ExitGracePeriod = TimeSpan.FromSeconds(5);

    private readonly IClaudeCliLocator _locator;
    private readonly IProcessRunner _runner;
    private readonly IAppPaths _paths;
    private readonly ILogger<ClaudeCliAssistantClient> _logger;
    private readonly TimeSpan _turnTimeout;

    public ClaudeCliAssistantClient(IClaudeCliLocator locator, IProcessRunner runner, IAppPaths paths, ILogger<ClaudeCliAssistantClient> logger)
        : this(locator, runner, paths, logger, DefaultTurnTimeout)
    {
    }

    internal ClaudeCliAssistantClient(IClaudeCliLocator locator, IProcessRunner runner, IAppPaths paths, ILogger<ClaudeCliAssistantClient> logger, TimeSpan turnTimeout)
    {
        _locator = locator;
        _runner = runner;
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

        string? executable = _locator.Locate();
        if (executable is null)
        {
            yield return new TurnFailed(NotFoundMessage);
            yield break;
        }

        Directory.CreateDirectory(_paths.AssistantDirectory);
        if (options.FileAccess != AssistantFileAccess.None)
        {
            Directory.CreateDirectory(_paths.FilesDirectory);
        }

        // The working directory never changes with the access level: the CLI keeps its sessions per directory.
        ClaudeTurnOptions turn = options with
        {
            SystemPrompt = AssistantSystemPrompt.WithFileAccess(options.SystemPrompt, options.FileAccess, _paths.RootDirectory, _paths.FilesDirectory),
            AppDirectory = _paths.RootDirectory,
        };
        LogTurnStarting(options.FileAccess);
        ProcessSpec spec = new(executable, ClaudeCliArguments.Build(turn), _paths.AssistantDirectory, RemovedEnvironmentVariables, prompt);

        using CancellationTokenSource timeout = new(_turnTimeout);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        long started = Stopwatch.GetTimestamp();
        IRunningProcess process = _runner.Start(spec);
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

                    foreach (AssistantEvent assistantEvent in parser.Parse(lines.Current))
                    {
                        if (assistantEvent is SessionInitialized { ApiKeySource: { } source } && source != "none")
                        {
                            LogNotSubscription(source);
                        }

                        completed |= assistantEvent is TurnCompleted;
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
                string error = (await process.ReadErrorAsync().ConfigureAwait(false)).Trim();
                yield return new TurnFailed(error.Length > 0
                    ? error[..Math.Min(error.Length, MaxErrorLength)]
                    : $"Claude Code exited with code {exitCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"}.");
            }

            LogTurnFinished((long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, completed);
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Claude Code is not using the Claude subscription login for this turn (apiKeySource: {ApiKeySource}).")]
    private partial void LogNotSubscription(string apiKeySource);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant turn starting with file access {FileAccess}.")]
    private partial void LogTurnStarting(AssistantFileAccess fileAccess);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant turn finished in {ElapsedMs} ms (result received: {Completed}).")]
    private partial void LogTurnFinished(long elapsedMs, bool completed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Assistant turn stopped after {ElapsedMs} ms: no answer within the time limit.")]
    private partial void LogTimedOut(long elapsedMs);
}
