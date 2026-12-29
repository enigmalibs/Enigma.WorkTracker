using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Assistant;

/// <summary>
/// Runs a turn: sends a message to Claude Code and writes what comes back into the chat, up to a stop or a failure.
/// It keeps nothing from one turn to the next. UI thread only.
/// </summary>
public sealed class AssistantTurnRunner
{
    private const string Failed = "The assistant failed";

    private readonly IAssistantConversation _conversation;
    private readonly IAssistantAppContext _appContext;
    private readonly UiSettings _settings;
    private readonly IUserFeedback _feedback;

    public AssistantTurnRunner(IAssistantConversation conversation, IAssistantAppContext appContext, UiSettings settings, IUserFeedback feedback)
    {
        _conversation = conversation;
        _appContext = appContext;
        _settings = settings;
        _feedback = feedback;
    }

    /// <summary>
    /// Adds the user's message and the answer to <paramref name="chat"/>. Never throws: a stop, through
    /// <paramref name="cancellationToken"/>, and a failure are part of the chat.
    /// </summary>
    public async Task RunAsync(string text, ChatTranscript chat, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chat);
        chat.Messages.Add(new ChatMessageViewModel(ChatRole.User, text));
        ChatMessageViewModel reply = new(ChatRole.Assistant) { IsStreaming = true };
        Turn turn = new(chat, reply, chat.Write(reply));
        try
        {
            await foreach (AssistantEvent assistantEvent in _conversation.SendAsync(text, _appContext.Describe(), cancellationToken))
            {
                Show(assistantEvent, turn);
            }
        }
        catch (OperationCanceledException)
        {
            chat.Messages.Add(new ChatMessageViewModel(ChatRole.Notice, AssistantText.StoppedNotice));
        }
        catch (Exception exception)
        {
            turn.Fail(FailureText.Describe(Failed, exception));
            _feedback.Error(Failed, exception);
        }
        finally
        {
            turn.Finish();
        }
    }

    private void Show(AssistantEvent assistantEvent, Turn turn)
    {
        switch (assistantEvent)
        {
            case SessionInitialized started:
                OnStarted(started, turn);
                break;
            case TextDelta delta:
                turn.Text.Append(delta.Text);
                break;
            case ToolCallStarted tool:
                turn.Reply.Activities.Add(new ToolActivityViewModel(tool.ToolUseId, tool.ToolName));
                break;
            case ToolCallCompleted tool:
                turn.Reply.Activities.FirstOrDefault(activity => activity.ToolUseId == tool.ToolUseId)?.Complete(tool.IsError);
                break;
            case QuestionAsked question:
                turn.Chat.Ask(turn.Reply, question);
                break;
            case RateLimitUpdated limit:
                OnLimit(limit, turn);
                break;
            case TurnCompleted completed:
                OnCompleted(completed, turn);
                break;
            case TurnFailed failed:
                turn.Fail(failed.Message);
                break;
        }
    }

    private void OnStarted(SessionInitialized started, Turn turn)
    {
        bool usedApiKey = started.ApiKeySource is { } source
            ? !string.Equals(source, "none", StringComparison.OrdinalIgnoreCase)
            : _settings.Current.Assistant.Authentication == AssistantAuthentication.ApiKey;
        turn.Chat.Usage = turn.Chat.Usage with { Model = started.Model, UsedApiKey = usedApiKey };

        if (!started.McpServers.Any(server => server.Name == ClaudeCliArguments.McpServerName && server.Status == "connected"))
        {
            turn.AddNotice(AssistantText.NoDataNotice);
        }
    }

    /// <summary>Notes how much of the window is used, and warns once per turn when Claude Code does.</summary>
    private static void OnLimit(RateLimitUpdated limit, Turn turn)
    {
        AssistantUsage usage = turn.Chat.Usage;
        turn.Chat.Usage = usage with { FiveHourUtilization = limit.FiveHourUtilization ?? usage.FiveHourUtilization };

        if (!turn.IsLimitShown && limit.Status is { } status && status != "allowed")
        {
            turn.IsLimitShown = true;
            turn.AddNotice(AssistantText.LimitNotice(usage.UsedApiKey == true, reached: status == "rejected"));
        }
    }

    private static void OnCompleted(TurnCompleted completed, Turn turn)
    {
        // The result repeats the text already streamed; it is the only text of a turn that streamed none.
        if (!turn.Reply.HasText)
        {
            turn.Text.Replace(completed.ResultText.Length == 0 && completed.IsError ? AssistantText.UnfinishedAnswer : completed.ResultText);
        }

        turn.Reply.IsError |= completed.IsError;
    }

    /// <summary>The turn that runs: the chat, the answer being written, and whether a limit was already pointed out.</summary>
    private sealed class Turn(ChatTranscript chat, ChatMessageViewModel reply, StreamedText text)
    {
        public ChatTranscript Chat { get; } = chat;

        public ChatMessageViewModel Reply { get; } = reply;

        /// <summary>What the answer says.</summary>
        public StreamedText Text { get; } = text;

        public bool IsLimitShown { get; set; }

        /// <summary>Notices go above the answer they are about.</summary>
        public void AddNotice(string text) => Chat.Messages.Insert(Chat.Messages.IndexOf(Reply), new ChatMessageViewModel(ChatRole.Notice, text));

        public void Fail(string message)
        {
            Text.Replace(message);
            Reply.IsError = true;
        }

        /// <summary>Ends the answer, and takes it away when it stayed empty.</summary>
        public void Finish()
        {
            Text.Dispose();
            Reply.FinishActivities();
            Reply.IsStreaming = false;
            if (Reply is { HasText: false, IsError: false, HasQuestion: false, Activities.Count: 0 })
            {
                Chat.Messages.Remove(Reply);
            }
        }
    }
}
