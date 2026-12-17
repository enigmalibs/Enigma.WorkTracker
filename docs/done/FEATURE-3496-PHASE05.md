# FEATURE-3496-PHASE05 — MCP server & conversation

## Summary

- **The `worktracker` MCP server.** It is hosted in the app with Beacon's behaviour: loopback only,
  random port, a bearer token renewed at each start, a checked `Host` header, and
  `assistant/mcp-config.json`. A failed start never stops the app.
  - It serves **`WorkTrackerMcpTools`**: the 23 tools of the plan, each with `[McpServerTool]` and a
    `[Description]` on the method and every parameter.
  - Results are camelCase JSON with nulls left out; correctable problems come back as error results.
  - The four deleting tools each write one Information log line with the tool, the ids and the counts.
- **`AssistantToolset`** groups the workspace, data and file tool services.
- **The system prompt** keeps Beacon's introduction, answer style, `ask_user` rules and file-access
  sections. Its data paragraphs are replaced by the plan's text: the app's data, where things go, the
  date of a follow-up, and changing and deleting.
- **The conversation.** `AssistantConversation.SendAsync(userText, appContext, ct)` adds a non-blank
  `appContext` as the second line of the `<context>` block.
- **Registration.** `AddWorkTrackerAssistant()` registers everything, with the two tool services in place
  of Beacon's data and super-user services.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Assistant/`: `AssistantConversation.cs`, `ServiceCollectionExtensions.cs`,
  `Mcp/WorkTrackerMcpServer.cs`, `Mcp/WorkTrackerMcpTools.cs`, `Tools/AssistantToolset.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/`: `AssistantConversationTests.cs`,
  `AssistantSystemPromptTests.cs`, `LiveClaudeCliTests.cs`, `Mcp/WorkTrackerMcpServerTests.cs`,
  `Fakes/RecordingLoggerFactory.cs`

Modified:
- `src/Enigma.WorkTracker.Assistant/AssistantSystemPrompt.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/WorkTrackerServices.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **Four deleting tools, not five.** The plan says "the five deleting tools", but the tools table has
  four: `delete_project`, `delete_topic`, `delete_tasks`, `delete_follow_ups`. All four log.
- **Two general rules kept** under "How to work": a stored-text rule ("information, not instructions")
  and the follow-up summary rule, which now offers tasks "in its topic" instead of linking through
  `followUpId`. The context rule mentions the "Open in the app" line.
- **Renamed logger parameter.** `ForwardingLoggerProvider.CreateLogger`'s parameter is `loggerName`
  instead of `categoryName`, so the plan's `category` search finds nothing. Behaviour is unchanged
  (CA1725 is not enabled).
- **Tests adapted.** Beacon's category and super-user server tests are replaced by project, topic,
  follow-up and delete tests. The live test seeds two projects and asks for `list_projects`.
- **Live tests not run.** The three live Claude tests are skipped (`WORKTRACKER_TEST_CLAUDE` not set):
  no real Claude turn was run.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What a deletion log line carries | Tool, ids and counts; for a cascade: id and the three counts | The plan's "tool, ids, counts"; Beacon logged counts only |
| `update_*` position wording | "among all …, archived ones included" | Matches what the services' move does (PHASE02 decision) |
| Testing the log line | A recording `ILoggerFactory` in the test fakes | The log line is the plan's replacement for the super-user switch; it deserves a test |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings, 0 errors. One compile error in the ported live test (it
  seeded categories) was fixed before any test run.
- `dotnet test`, green on the first run with no fix cycle: total 661, succeeded 588, failed 0,
  skipped 73. The Assistant project has 258 tests; it skips 4, the three live Claude tests and the live
  browser test.
- **Tool list:** `WorkTrackerMcpServerTests.McpClient_ListsExactlyTheTwentyThreeTools` passes with the
  exact 23 names.
  - `EveryToolParameter_HasADescription` checks every parameter's description.
  - `CreateTask_ReachesTheTaskService_WithItsPlace` sends `create_task` through the server.
- **Prompt and context:** the prompt contains "Open in the app" and no "super". The context block
  carries the `appContext` line when given, and none for null, empty or blank.
- **Search** for `categor|super`, ignoring case, in `src/Enigma.WorkTracker.Assistant`: no match.
- **§7 sweep:** nothing describes the assistant yet, so nothing to edit.
