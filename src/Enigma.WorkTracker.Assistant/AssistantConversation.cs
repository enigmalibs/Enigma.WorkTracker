using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Threading;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant;

/// <summary>The one chat of the application run: a Claude Code session continued turn after turn.</summary>
public interface IAssistantConversation
{
    Guid SessionId { get; }

    /// <summary>Whether a turn of <see cref="SessionId"/> completed, so the next one resumes it.</summary>
    bool HasStarted { get; }

    /// <summary>Starts a new session at the next message.</summary>
    void Reset();

    /// <summary>
    /// Sends one user message, with the current date and time and, when given, <paramref name="appContext"/>
    /// (what the app shows, such as the open topic), and streams the turn.
    /// </summary>
    IAsyncEnumerable<AssistantEvent> SendAsync(string userText, string? appContext = null, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IAssistantConversation"/>
public sealed class AssistantConversation : IAssistantConversation
{
    internal const string ResumeFailedMessage = "The previous conversation could not be resumed. A new one was started; please send your message again.";

    private readonly IAssistantClient _client;
    private readonly IAssistantEndpoint _endpoint;
    private readonly IAppSettingsStore _settings;
    private readonly TimeProvider _time;

    public AssistantConversation(IAssistantClient client, IAssistantEndpoint endpoint, IAppSettingsStore settings, TimeProvider time)
    {
        _client = client;
        _endpoint = endpoint;
        _settings = settings;
        _time = time;
    }

    public Guid SessionId { get; private set; } = Guid.NewGuid();

    public bool HasStarted { get; private set; }

    public void Reset()
    {
        SessionId = Guid.NewGuid();
        HasStarted = false;
    }

    public async IAsyncEnumerable<AssistantEvent> SendAsync(string userText, string? appContext = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userText);

        AssistantSettings settings = _settings.Current.Assistant;
        ClaudeTurnOptions options = new(AssistantSystemPrompt.Text, settings.Model, SessionId, HasStarted, _endpoint.McpConfigPath, settings.FileAccess);
        bool firstTurn = !HasStarted;
        bool succeeded = false;
        try
        {
            await foreach (AssistantEvent assistantEvent in _client.RunTurnAsync(BuildPrompt(userText, appContext), options, cancellationToken).ConfigureAwait(false))
            {
                if (assistantEvent is TurnFailed failed && failed.Message.Contains("No conversation found", StringComparison.OrdinalIgnoreCase))
                {
                    // The CLI lost the session (deleted, or another machine): start over rather than fail every turn.
                    Reset();
                    yield return new TurnFailed(ResumeFailedMessage);
                    continue;
                }

                if (assistantEvent is TurnCompleted { IsError: false })
                {
                    HasStarted = true;
                    succeeded = true;
                }

                yield return assistantEvent;
            }
        }
        finally
        {
            // A first turn that failed, errored or was stopped may have left no usable session behind.
            if (firstTurn && !succeeded)
            {
                Reset();
            }
        }
    }

    private string BuildPrompt(string userText, string? appContext)
    {
        DateTimeOffset now = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), _time.LocalTimeZone);
        TimeSpan offset = now.Offset;
        string utcOffset = (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        string appLine = string.IsNullOrWhiteSpace(appContext) ? string.Empty : appContext.Trim() + "\n";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"<context>\nToday is {now:yyyy-MM-dd} ({now.DayOfWeek}), local time {now:HH:mm} (UTC{utcOffset}).\n{appLine}</context>\n\n{userText}");
    }
}
