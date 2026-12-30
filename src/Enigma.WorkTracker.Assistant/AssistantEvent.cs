using System.Collections.Generic;

namespace Enigma.WorkTracker.Assistant;

/// <summary>Something that happened during one assistant turn, read from Claude Code's output.</summary>
public abstract record AssistantEvent;

/// <summary>The state of one MCP server as Claude Code reports it at the start of a turn.</summary>
public sealed record McpServerState(string Name, string Status);

/// <summary>The turn started: its session, model, how it is billed and which MCP servers it reached.</summary>
/// <param name="ApiKeySource"><c>none</c> when the Claude subscription login is used; <c>ANTHROPIC_API_KEY</c> when the saved API key is.</param>
public sealed record SessionInitialized(string SessionId, string? Model, string? ApiKeySource, IReadOnlyList<McpServerState> McpServers) : AssistantEvent;

/// <summary>A piece of the answer's text.</summary>
public sealed record TextDelta(string Text) : AssistantEvent;

/// <summary>The model called a tool.</summary>
public sealed record ToolCallStarted(string ToolUseId, string ToolName, string InputJson) : AssistantEvent;

/// <summary>A tool call returned.</summary>
public sealed record ToolCallCompleted(string ToolUseId, bool IsError, string? ResultText) : AssistantEvent;

/// <summary>One option of a <see cref="QuestionAsked"/>.</summary>
public sealed record QuestionOption(string Label, string? Description);

/// <summary>
/// The model asked the user a question with options to click (the <c>ask_user</c> tool), and the question was
/// accepted. The answer is the user's next message.
/// </summary>
public sealed record QuestionAsked(string ToolUseId, string Question, IReadOnlyList<QuestionOption> Options, bool MultiSelect) : AssistantEvent;

/// <summary>How much of the account's usage windows is used (0 to 1); Claude Code reports them for a subscription.</summary>
public sealed record RateLimitUpdated(string? Status, double? FiveHourUtilization, double? SevenDayUtilization) : AssistantEvent;

/// <summary>The turn ended with a result.</summary>
/// <param name="ApiErrorStatus">The HTTP status Anthropic's API answered with when the turn ended on its refusal (401: the key is not accepted); <see langword="null"/> otherwise.</param>
public sealed record TurnCompleted(string ResultText, bool IsError, string? Subtype, long DurationMs, int NumTurns, int? ApiErrorStatus = null) : AssistantEvent;

/// <summary>The turn could not run or ended without a result; the message is for the user.</summary>
public sealed record TurnFailed(string Message) : AssistantEvent;
