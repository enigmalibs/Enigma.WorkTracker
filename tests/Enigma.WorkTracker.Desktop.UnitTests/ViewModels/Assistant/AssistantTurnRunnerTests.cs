using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Assistant;

public sealed class AssistantTurnRunnerTests
{
    private readonly ScriptedConversation _conversation = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly ChatTranscript _chat;

    public AssistantTurnRunnerTests()
        => _chat = new ChatTranscript((_, _) => Task.CompletedTask, () => true, new UiTimerFactory(_time, _dispatcher));

    private ChatMessageViewModel Answer => Assert.Single(_chat.Messages, message => message.IsAssistant);

    private IEnumerable<string> Notices => _chat.Messages.Where(message => message.IsNotice).Select(message => message.Text);

    [Fact]
    public async Task TheText_IsStreamedIntoTheAnswer_AndNotRepeatedByTheResult()
    {
        _conversation.Events.AddRange([Started(), new TextDelta("Two tasks"), new TextDelta(" are late."), Completed("Two tasks are late.")]);

        await RunAsync();

        Assert.Equal([("What is late?", "Open in the app: ERP")], _conversation.Sent);
        Assert.Equal([ChatRole.User, ChatRole.Assistant], _chat.Messages.Select(message => message.Role));
        Assert.Equal(("What is late?", "Two tasks are late."), (_chat.Messages[0].Text, Answer.Text));
        Assert.Equal((false, false), (Answer.IsStreaming, Answer.IsError));
        Assert.Empty(_feedback.Shown);
    }

    [Theory]
    [InlineData("All done.", false, "All done.")]
    [InlineData("Out of credit.", true, "Out of credit.")]
    [InlineData("", true, AssistantText.UnfinishedAnswer)]
    public async Task AResultWithoutStreamedText_IsTheAnswer(string result, bool isError, string expected)
    {
        _conversation.Events.AddRange([Started(), Completed(result, isError)]);

        await RunAsync();

        Assert.Equal((expected, isError), (Answer.Text, Answer.IsError));
    }

    [Fact]
    public async Task ToolCalls_AreShown_AndTheOnesWithoutAResult_EndAsStopped()
    {
        _conversation.Events.AddRange(
        [
            Started(),
            new ToolCallStarted("1", "list_projects", "{}"),
            new ToolCallStarted("2", "get_topic", "{}"),
            new ToolCallStarted("3", "get_topic", "{}"),
            new ToolCallCompleted("2", IsError: true, "No such topic"),
            new ToolCallCompleted("1", IsError: false, "[]"),
            new ToolCallCompleted("unknown", IsError: false, null),
        ]);

        await RunAsync();

        Assert.Equal([("1", false), ("2", true), ("3", true)], Answer.Activities.Select(activity => (activity.ToolUseId, activity.IsError)));
        Assert.DoesNotContain(Answer.Activities, activity => activity.IsRunning);
    }

    [Fact]
    public async Task AQuestion_IsShownOpen_UnderTheAnswer()
    {
        _conversation.Events.AddRange([Started(), new QuestionAsked("1", "Which one?", [new QuestionOption("First", null)], MultiSelect: false), Completed("")]);

        await RunAsync();

        Assert.Equal(("Which one?", true), (Answer.Question?.Text, Answer.Question?.IsOpen));
        Assert.True(_chat.HasOpenQuestion);
    }

    [Fact]
    public async Task ARefusal_ReplacesTheText_AndIsAnError()
    {
        _conversation.Events.AddRange([Started(), new TextDelta("API Error"), new TextDelta(": 401"), new TurnFailed("Your API key was refused.")]);

        await RunAsync();
        Assert.Equal(("Your API key was refused.", true), (Answer.Text, Answer.IsError));

        // Nothing held back comes after the end of the turn.
        _time.Advance(StreamedText.Interval);
        _dispatcher.Run();
        Assert.Equal("Your API key was refused.", Answer.Text);
    }

    [Fact]
    public async Task AStop_KeepsWhatWasWritten_AndSaysSo()
    {
        _conversation.Events.AddRange([Started(), new TextDelta("Two ta")]);
        _conversation.NeverEnds = true;
        using CancellationTokenSource stop = new();

        Task turn = RunAsync(stop.Token);
        Assert.False(turn.IsCompleted);
        Assert.True(Answer.IsStreaming);
        await stop.CancelAsync();
        await turn;

        Assert.Equal(("Two ta", false, false), (Answer.Text, Answer.IsStreaming, Answer.IsError));
        Assert.Equal(AssistantText.StoppedNotice, _chat.Messages.Last().Text);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public async Task WhatIsHeldBack_IsShownWhenTheTurnEnds()
    {
        _conversation.Events.AddRange([Started(), new TextDelta("Two"), new TextDelta(" ta")]);
        _conversation.NeverEnds = true;
        using CancellationTokenSource stop = new();

        Task turn = RunAsync(stop.Token);
        Assert.Equal(("Two", string.Empty), (Answer.Text, Answer.Markdown));
        await stop.CancelAsync();
        await turn;

        Assert.Equal(("Two ta", "Two ta"), (Answer.Text, Answer.Markdown));
    }

    [Fact]
    public async Task AStopBeforeTheFirstWord_LeavesNoEmptyAnswer()
    {
        _conversation.NeverEnds = true;
        using CancellationTokenSource stop = new();

        Task turn = RunAsync(stop.Token);
        await stop.CancelAsync();
        await turn;

        Assert.Equal([ChatRole.User, ChatRole.Notice], _chat.Messages.Select(message => message.Role));
    }

    [Fact]
    public async Task AFailure_IsShownInTheChat_AndReported()
    {
        _conversation.Failure = new InvalidOperationException("Broken pipe");

        await RunAsync();

        Assert.Equal(("The assistant failed. The application's log has the details.", true, false), (Answer.Text, Answer.IsError, Answer.IsStreaming));
        Assert.Same(_conversation.Failure, Assert.Single(_feedback.Exceptions));
    }

    [Theory]
    [InlineData("none", AssistantAuthentication.ApiKey, false)]
    [InlineData("ANTHROPIC_API_KEY", AssistantAuthentication.Subscription, true)]
    [InlineData(null, AssistantAuthentication.ApiKey, true)]
    [InlineData(null, AssistantAuthentication.Subscription, false)]
    public async Task TheAccount_IsTheOneClaudeCodeReports_ElseTheOneInSettings(string? source, AssistantAuthentication saved, bool usedApiKey)
    {
        _conversation.Events.Add(Started(source));

        await RunAsync(saved: saved);

        Assert.Equal(new AssistantUsage("opus", usedApiKey), _chat.Usage);
    }

    [Theory]
    [InlineData("connected", false)]
    [InlineData("failed", true)]
    public async Task WithoutTheAppsTools_ANoticeSaysSo_AboveTheAnswer(string server, bool isNoticed)
    {
        _conversation.Events.AddRange([Started(server: server), new TextDelta("Hello")]);

        await RunAsync();

        ChatRole[] expected = isNoticed ? [ChatRole.User, ChatRole.Notice, ChatRole.Assistant] : [ChatRole.User, ChatRole.Assistant];
        Assert.Equal(expected, _chat.Messages.Select(message => message.Role));
    }

    [Fact]
    public async Task ALimit_IsPointedOutOnce_AndItsLastFigureKept()
    {
        _conversation.Events.AddRange(
        [
            Started(),
            new RateLimitUpdated("allowed", 0.5, null),
            new RateLimitUpdated("allowed_warning", 0.9, null),
            new RateLimitUpdated("rejected", null, null),
        ]);

        await RunAsync();

        Assert.Equal([AssistantText.SubscriptionLimitCloseNotice], Notices);
        Assert.Equal(0.9, _chat.Usage.FiveHourUtilization);
    }

    private static SessionInitialized Started(string? source = "none", string server = "connected")
        => new("session", "opus", source, [new McpServerState(ClaudeCliArguments.McpServerName, server)]);

    private static TurnCompleted Completed(string text, bool isError = false) => new(text, isError, null, 10, 1);

    private Task RunAsync(CancellationToken? stop = null, AssistantAuthentication saved = AssistantAuthentication.Subscription)
    {
        FakeAppSettingsStore settings = new(new AppSettings { Assistant = new AssistantSettings { Authentication = saved } });
        AssistantTurnRunner runner = new(_conversation, new FixedAppContext(), new UiSettings(settings, new QueuedDispatcher()), _feedback);
        return runner.RunAsync("What is late?", _chat, stop ?? TestContext.Current.CancellationToken);
    }

    private sealed class FixedAppContext : IAssistantAppContext
    {
        public string Describe() => "Open in the app: ERP";
    }
}
