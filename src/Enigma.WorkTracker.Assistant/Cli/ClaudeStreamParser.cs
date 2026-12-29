using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Enigma.WorkTracker.Assistant.Tools;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>
/// Turns the JSON lines of <c>claude -p --output-format stream-json</c> into <see cref="AssistantEvent"/>s.
/// One instance per turn. Unknown line types and fields are ignored; it never throws.
/// An <c>ask_user</c> call is not a tool activity: it is held until its result, and becomes a
/// <see cref="QuestionAsked"/> when the server accepted it.
/// </summary>
public sealed class ClaudeStreamParser
{
    /// <summary>The question tool as Claude Code names it.</summary>
    public const string AskUserToolName = "mcp__" + ClaudeCliArguments.McpServerName + "__" + AssistantQuestion.ToolName;

    private static readonly IReadOnlyList<AssistantEvent> None = [];

    // The ask_user calls waiting for their result; null when the input could not be read.
    private readonly Dictionary<string, QuestionAsked?> _questions = new(StringComparer.Ordinal);

    private int _messageIndex = -1;
    private int _lastTextMessageIndex = -1;

    /// <summary>
    /// The lines that were not the JSON expected of them, so nothing was read from them. A line of an unknown type is
    /// not one: Claude Code writes many this application has no use for.
    /// </summary>
    public int SkippedLines { get; private set; }

    public IReadOnlyList<AssistantEvent> Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return None;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(line);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Skip();
            }

            return String(root, "type") switch
            {
                "system" when String(root, "subtype") == "init" => [ParseInit(root)],
                "stream_event" => ParseStreamEvent(root),
                "assistant" => ParseToolCalls(root),
                "user" => ParseToolResults(root),
                "rate_limit_event" => [ParseRateLimit(root)],
                "result" => [ParseResult(root)],
                _ => None,
            };
        }
        catch (JsonException)
        {
            return Skip();
        }
        catch (InvalidOperationException)
        {
            return Skip();   // A value of an unexpected JSON type.
        }
    }

    private IReadOnlyList<AssistantEvent> Skip()
    {
        SkippedLines++;
        return None;
    }

    private static SessionInitialized ParseInit(JsonElement root)
    {
        List<McpServerState> servers = [];
        if (root.TryGetProperty("mcp_servers", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement server in list.EnumerateArray())
            {
                if (String(server, "name") is { } name)
                {
                    servers.Add(new McpServerState(name, String(server, "status") ?? string.Empty));
                }
            }
        }

        return new SessionInitialized(String(root, "session_id") ?? string.Empty, String(root, "model"), String(root, "apiKeySource"), servers);
    }

    private IReadOnlyList<AssistantEvent> ParseStreamEvent(JsonElement root)
    {
        if (!root.TryGetProperty("event", out JsonElement streamEvent) || streamEvent.ValueKind != JsonValueKind.Object)
        {
            return None;
        }

        switch (String(streamEvent, "type"))
        {
            case "message_start":
                _messageIndex++;
                return None;

            case "content_block_delta"
                when streamEvent.TryGetProperty("delta", out JsonElement delta)
                    && delta.ValueKind == JsonValueKind.Object
                    && String(delta, "type") == "text_delta"
                    && String(delta, "text") is { Length: > 0 } text:
                // Text of a later message (after a tool call) starts a new paragraph.
                bool newParagraph = _lastTextMessageIndex >= 0 && _lastTextMessageIndex != _messageIndex;
                _lastTextMessageIndex = _messageIndex;
                return newParagraph ? [new TextDelta("\n\n"), new TextDelta(text)] : [new TextDelta(text)];

            default:
                return None;
        }
    }

    private IReadOnlyList<AssistantEvent> ParseToolCalls(JsonElement root)
    {
        List<AssistantEvent> events = [];
        foreach (JsonElement block in ContentBlocks(root))
        {
            if (String(block, "type") == "tool_use" && String(block, "id") is { } id && String(block, "name") is { } name)
            {
                bool hasInput = block.TryGetProperty("input", out JsonElement value);
                if (name == AskUserToolName)
                {
                    _questions[id] = hasInput ? ParseQuestion(id, value) : null;
                    continue;
                }

                events.Add(new ToolCallStarted(id, name, hasInput ? value.GetRawText() : "{}"));
            }
        }

        return events;
    }

    private IReadOnlyList<AssistantEvent> ParseToolResults(JsonElement root)
    {
        List<AssistantEvent> events = [];
        foreach (JsonElement block in ContentBlocks(root))
        {
            if (String(block, "type") == "tool_result" && String(block, "tool_use_id") is { } id)
            {
                bool isError = block.TryGetProperty("is_error", out JsonElement error) && error.ValueKind == JsonValueKind.True;
                if (_questions.Remove(id, out QuestionAsked? question))
                {
                    // A refused question shows nothing: the model reads the error and asks again.
                    if (!isError && question is not null)
                    {
                        events.Add(question);
                    }

                    continue;
                }

                events.Add(new ToolCallCompleted(id, isError, ResultText(block)));
            }
        }

        return events;
    }

    /// <summary>The question in an <c>ask_user</c> input, or <see langword="null"/> when it cannot be shown.</summary>
    private static QuestionAsked? ParseQuestion(string id, JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object
            || String(input, "question")?.Trim() is not { Length: > 0 } question
            || !input.TryGetProperty("options", out JsonElement list)
            || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        List<QuestionOption> options = [];
        foreach (JsonElement option in list.EnumerateArray())
        {
            string? label = option.ValueKind == JsonValueKind.String ? option.GetString() : option.ValueKind == JsonValueKind.Object ? String(option, "label") : null;
            if (label?.Trim() is { Length: > 0 } trimmed)
            {
                string? description = option.ValueKind == JsonValueKind.Object ? String(option, "description")?.Trim() : null;
                options.Add(new QuestionOption(trimmed, string.IsNullOrEmpty(description) ? null : description));
            }
        }

        bool multiSelect = input.TryGetProperty("multiSelect", out JsonElement multi) && multi.ValueKind == JsonValueKind.True;
        return options.Count >= AssistantQuestion.MinOptions ? new QuestionAsked(id, question, options, multiSelect) : null;
    }

    private static string? ResultText(JsonElement block)
    {
        if (!block.TryGetProperty("content", out JsonElement content))
        {
            return null;
        }

        if (content.ValueKind == JsonValueKind.String)
        {
            return content.GetString();
        }

        if (content.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        StringBuilder text = new();
        foreach (JsonElement part in content.EnumerateArray())
        {
            if (part.ValueKind == JsonValueKind.Object && String(part, "type") == "text" && String(part, "text") is { } value)
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(value);
            }
        }

        return text.ToString();
    }

    private static RateLimitUpdated ParseRateLimit(JsonElement root)
    {
        if (!root.TryGetProperty("rate_limit_info", out JsonElement info) || info.ValueKind != JsonValueKind.Object)
        {
            return new RateLimitUpdated(null, null, null);
        }

        double? fiveHour = null;
        double? sevenDay = null;
        if (info.TryGetProperty("unifiedWindows", out JsonElement windows) && windows.ValueKind == JsonValueKind.Object)
        {
            fiveHour = Utilization(windows, "five_hour");
            sevenDay = Utilization(windows, "seven_day");
        }

        return new RateLimitUpdated(String(info, "status"), fiveHour, sevenDay);
    }

    private static double? Utilization(JsonElement windows, string name)
        => windows.TryGetProperty(name, out JsonElement window)
            && window.ValueKind == JsonValueKind.Object
            && window.TryGetProperty("utilization", out JsonElement value)
            && value.ValueKind == JsonValueKind.Number
                ? value.GetDouble()
                : null;

    private static TurnCompleted ParseResult(JsonElement root)
    {
        bool isError = root.TryGetProperty("is_error", out JsonElement error) && error.ValueKind == JsonValueKind.True;
        long duration = root.TryGetProperty("duration_ms", out JsonElement ms) && ms.ValueKind == JsonValueKind.Number && ms.TryGetInt64(out long d) ? d : 0;
        int turns = root.TryGetProperty("num_turns", out JsonElement n) && n.ValueKind == JsonValueKind.Number && n.TryGetInt32(out int t) ? t : 0;
        int? apiErrorStatus = root.TryGetProperty("api_error_status", out JsonElement status) && status.ValueKind == JsonValueKind.Number && status.TryGetInt32(out int code) ? code : null;
        return new TurnCompleted(String(root, "result") ?? string.Empty, isError, String(root, "subtype"), duration, turns, apiErrorStatus);
    }

    private static IEnumerable<JsonElement> ContentBlocks(JsonElement root)
    {
        if (root.TryGetProperty("message", out JsonElement message)
            && message.ValueKind == JsonValueKind.Object
            && message.TryGetProperty("content", out JsonElement content)
            && content.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement block in content.EnumerateArray())
            {
                if (block.ValueKind == JsonValueKind.Object)
                {
                    yield return block;
                }
            }
        }
    }

    private static string? String(JsonElement element, string name)
        => element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
