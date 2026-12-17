using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Settings;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests;

public sealed class AssistantConversationTests
{
    private static readonly TurnCompleted Success = new("ok", false, "success", 10, 1);

    private readonly FakeClient _client = new();
    private readonly FakeAppSettingsStore _settings = new(new AppSettings { Assistant = new AssistantSettings { Model = "sonnet" } });

    // 2026-12-13 is a Sunday; 23:30 UTC is already Monday 00:30 in Zurich (UTC+1).
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 13, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1"));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AssistantConversation Create(string? mcpConfigPath = "C:/home/assistant/mcp-config.json")
        => new(_client, new StubEndpoint(mcpConfigPath), _settings, _time);

    private static async Task<List<AssistantEvent>> CollectAsync(IAsyncEnumerable<AssistantEvent> events)
    {
        List<AssistantEvent> list = [];
        await foreach (AssistantEvent assistantEvent in events)
        {
            list.Add(assistantEvent);
        }

        return list;
    }

    [Fact]
    public async Task FirstTurn_StartsTheSession_SecondTurn_ResumesIt()
    {
        AssistantConversation conversation = Create();
        Guid session = conversation.SessionId;
        _client.Script.Enqueue([Success]);
        _client.Script.Enqueue([Success]);

        await CollectAsync(conversation.SendAsync("Hello", cancellationToken: Ct));
        Assert.True(conversation.HasStarted);
        await CollectAsync(conversation.SendAsync("Again", cancellationToken: Ct));

        Assert.Equal([(session, false), (session, true)], _client.Calls.ConvertAll(call => (call.Options.SessionId, call.Options.Resume)));
    }

    [Fact]
    public async Task ThePrompt_StartsWithTheLocalDateAndTime()
    {
        _client.Script.Enqueue([Success]);

        await CollectAsync(Create().SendAsync("What is due tomorrow?", cancellationToken: Ct));

        Assert.Equal(
            "<context>\nToday is 2026-12-14 (Monday), local time 00:30 (UTC+01:00).\n</context>\n\nWhat is due tomorrow?",
            _client.Calls[0].Prompt);
    }

    [Fact]
    public async Task TheAppContext_IsTheSecondLineOfTheContextBlock()
    {
        _client.Script.Enqueue([Success]);
        const string open = "Open in the app: project \"ERP\" (id 0a000000-0000-0000-0000-000000000001) › topic \"Migration\" (id 0b000000-0000-0000-0000-000000000002)";

        await CollectAsync(Create().SendAsync("Log a call here.", open, Ct));

        Assert.Equal(
            $"<context>\nToday is 2026-12-14 (Monday), local time 00:30 (UTC+01:00).\n{open}\n</context>\n\nLog a call here.",
            _client.Calls[0].Prompt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task WithoutAnAppContext_TheContextBlockHasNoSuchLine(string? appContext)
    {
        _client.Script.Enqueue([Success]);

        await CollectAsync(Create().SendAsync("Hi", appContext, Ct));

        Assert.Equal("<context>\nToday is 2026-12-14 (Monday), local time 00:30 (UTC+01:00).\n</context>\n\nHi", _client.Calls[0].Prompt);
        Assert.DoesNotContain("Open in the app", _client.Calls[0].Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NegativeOffsets_AreWrittenWithAMinus()
    {
        _time.Zone = TimeZoneInfo.CreateCustomTimeZone("Test-5", TimeSpan.FromHours(-5), "Test-5", "Test-5");
        _client.Script.Enqueue([Success]);

        await CollectAsync(Create().SendAsync("Hi", cancellationToken: Ct));

        Assert.StartsWith("<context>\nToday is 2026-12-13 (Sunday), local time 18:30 (UTC-05:00).", _client.Calls[0].Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Options_CarryTheSystemPrompt_TheModel_AndTheMcpConfig()
    {
        _client.Script.Enqueue([Success]);

        await CollectAsync(Create().SendAsync("Hi", cancellationToken: Ct));

        ClaudeTurnOptions options = _client.Calls[0].Options;
        Assert.Equal(AssistantSystemPrompt.Text, options.SystemPrompt);
        Assert.Equal("sonnet", options.Model);
        Assert.Equal("C:/home/assistant/mcp-config.json", options.McpConfigPath);
        Assert.Equal(AssistantFileAccess.None, options.FileAccess);
    }

    [Theory]
    [InlineData(AssistantFileAccess.AppDirectory)]
    [InlineData(AssistantFileAccess.Unlimited)]
    public async Task Options_CarryTheFileAccessOfTheSettings_ReadAtEachTurn(AssistantFileAccess access)
    {
        AssistantConversation conversation = Create();
        _client.Script.Enqueue([Success]);
        _client.Script.Enqueue([Success]);

        await CollectAsync(conversation.SendAsync("Hi", cancellationToken: Ct));
        await _settings.SaveAsync(_settings.Current with { Assistant = _settings.Current.Assistant with { FileAccess = access } }, Ct);
        await CollectAsync(conversation.SendAsync("Again", cancellationToken: Ct));

        Assert.Equal([AssistantFileAccess.None, access], _client.Calls.ConvertAll(call => call.Options.FileAccess));
    }

    [Fact]
    public async Task WithoutTheServer_TheTurnRunsWithoutTools()
    {
        _client.Script.Enqueue([Success]);

        await CollectAsync(Create(mcpConfigPath: null).SendAsync("Hi", cancellationToken: Ct));

        Assert.Null(_client.Calls[0].Options.McpConfigPath);
    }

    [Fact]
    public async Task Events_ArePassedThrough()
    {
        AssistantEvent[] events = [new TextDelta("Hel"), new TextDelta("lo"), Success];
        _client.Script.Enqueue(events);

        Assert.Equal(events, await CollectAsync(Create().SendAsync("Hi", cancellationToken: Ct)));
    }

    [Fact]
    public async Task Reset_StartsANewSession()
    {
        AssistantConversation conversation = Create();
        _client.Script.Enqueue([Success]);
        await CollectAsync(conversation.SendAsync("Hi", cancellationToken: Ct));
        Guid first = conversation.SessionId;

        conversation.Reset();

        Assert.NotEqual(first, conversation.SessionId);
        Assert.False(conversation.HasStarted);
    }

    [Theory]
    [MemberData(nameof(FailedFirstTurns))]
    public async Task AFailedFirstTurn_ResetsTheSession(AssistantEvent[] events)
    {
        AssistantConversation conversation = Create();
        Guid first = conversation.SessionId;
        _client.Script.Enqueue(events);

        await CollectAsync(conversation.SendAsync("Hi", cancellationToken: Ct));

        Assert.NotEqual(first, conversation.SessionId);
        Assert.False(conversation.HasStarted);
    }

    public static TheoryData<AssistantEvent[]> FailedFirstTurns() => new(
        [new TurnFailed("Claude Code exited with code 1.")],
        [new TurnCompleted("Something failed", true, "error_during_execution", 0, 0)],
        []);

    [Fact]
    public async Task ACancelledFirstTurn_ResetsTheSession_AndPropagates()
    {
        AssistantConversation conversation = Create();
        Guid first = conversation.SessionId;
        _client.Script.Enqueue([new TextDelta("Thinking")]);
        _client.HangAfterScript = true;
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (AssistantEvent unused in conversation.SendAsync("Hi", cancellationToken: cancellation.Token))
            {
                await cancellation.CancelAsync();
            }
        });

        Assert.NotEqual(first, conversation.SessionId);
    }

    [Fact]
    public async Task AFailedLaterTurn_KeepsTheSession()
    {
        AssistantConversation conversation = Create();
        _client.Script.Enqueue([Success]);
        _client.Script.Enqueue([new TurnFailed("Claude Code exited with code 1.")]);
        await CollectAsync(conversation.SendAsync("Hi", cancellationToken: Ct));
        Guid session = conversation.SessionId;

        await CollectAsync(conversation.SendAsync("Again", cancellationToken: Ct));

        Assert.Equal(session, conversation.SessionId);
        Assert.True(conversation.HasStarted);
    }

    [Fact]
    public async Task ALostSession_IsReplacedByANewOne_WithAClearMessage()
    {
        AssistantConversation conversation = Create();
        _client.Script.Enqueue([Success]);
        _client.Script.Enqueue([new TurnFailed("No conversation found with session ID: a2ea0000-0000-0000-0000-000000000001")]);
        await CollectAsync(conversation.SendAsync("Hi", cancellationToken: Ct));
        Guid lost = conversation.SessionId;

        List<AssistantEvent> events = await CollectAsync(conversation.SendAsync("Again", cancellationToken: Ct));

        Assert.Equal([new TurnFailed("The previous conversation could not be resumed. A new one was started; please send your message again.")], events);
        Assert.NotEqual(lost, conversation.SessionId);
        Assert.False(conversation.HasStarted);
    }

    private sealed class StubEndpoint(string? mcpConfigPath) : IAssistantEndpoint
    {
        public Uri? Endpoint => mcpConfigPath is null ? null : new Uri("http://127.0.0.1:5000/mcp");

        public string? McpConfigPath => mcpConfigPath;
    }

    private sealed class FakeClient : IAssistantClient
    {
        public Queue<AssistantEvent[]> Script { get; } = new();

        public List<(string Prompt, ClaudeTurnOptions Options)> Calls { get; } = [];

        public bool HangAfterScript { get; set; }

        public async IAsyncEnumerable<AssistantEvent> RunTurnAsync(string prompt, ClaudeTurnOptions options, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Calls.Add((prompt, options));
            foreach (AssistantEvent assistantEvent in Script.Count > 0 ? Script.Dequeue() : [])
            {
                await Task.Yield();
                yield return assistantEvent;
            }

            if (HangAfterScript)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
        }
    }
}
