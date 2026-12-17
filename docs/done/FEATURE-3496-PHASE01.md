# FEATURE-3496-PHASE01 — Claude CLI client

## Summary

New project `Enigma.WorkTracker.Assistant` and its test project, ported from Beacon. It contains:
- the process runner;
- the Claude Code locator and status service;
- the `stream-json` parser;
- the argument builder, with the three file-access sets and the protected paths `data/**`, `logs/**`,
  `assistant/**`, `settings.json*`;
- the assistant events;
- `ClaudeCliAssistantClient`, which removes the API-key variables from the child process and has a
  ten-minute turn timeout;
- the `ask_user` question model and `AssistantToolException`.

The `beacon` → `worktracker` porting rules give the allowed-tools value `mcp__worktracker`. Both
projects are added to `Enigma.WorkTracker.slnx`.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Assistant/`:
  - `Enigma.WorkTracker.Assistant.csproj`, `AssistantEvent.cs`, `AssistantSystemPrompt.cs`,
    `ClaudeCliAssistantClient.cs`
  - `Cli/ProcessRunner.cs`, `Cli/ClaudeCliLocator.cs`, `Cli/ClaudeCliStatus.cs`,
    `Cli/ClaudeStreamParser.cs`, `Cli/ClaudeCliArguments.cs`
  - `Tools/AssistantQuestion.cs`, `Tools/AssistantToolException.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/`:
  - `Enigma.WorkTracker.Assistant.UnitTests.csproj`, `Fixtures.cs`, `ClaudeCliAssistantClientTests.cs`
  - `Fakes/FakeProcessRunner.cs`, `Fakes/FakeAppSettingsStore.cs`, `Fakes/FixedTimeProvider.cs`
  - `Cli/ClaudeCliArgumentsTests.cs`, `Cli/ClaudeCliLocatorTests.cs`,
    `Cli/ClaudeCliStatusServiceTests.cs`, `Cli/ClaudeStreamParserTests.cs`,
    `Cli/ClaudeStreamParserQuestionTests.cs`
  - `Tools/AssistantQuestionTests.cs`

Modified:
- `Enigma.WorkTracker.slnx`, `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **`AssistantSystemPrompt.cs` ported now** (porting rule 4). `ClaudeCliAssistantClient` calls
  `AssistantSystemPrompt.WithFileAccess`, and no phase so far provides it.
  - It is ported as is, so its data paragraphs still describe Beacon's model: categories, kinds and the
    super-user mode.
  - PHASE05 replaces those paragraphs as planned. Its `category` / `super` search is the check.
  - The prompt is not used at runtime before PHASE06 wires the assistant.
- **No other change:** the argument list, the removed environment variables, the protected paths, the
  timeout and the file-access sets are byte-for-byte Beacon's after renaming.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The missing `AssistantSystemPrompt` | Port the whole file now; PHASE05 rewrites its data paragraphs | Porting rule 4; a stub would be thrown away in PHASE05 |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings, 0 errors. The first build failed on the missing
  `AssistantSystemPrompt`; it was fixed before any test run, so no fix cycle was used.
- `dotnet test`: total 496, succeeded 427, failed 0, skipped 69.
  - Assistant project: 93 run, 93 passed, 0 skipped.
  - Core project: unchanged at 403 (334 passed, 69 skipped).
- **Search** for `beacon`, ignoring case, in `src/Enigma.WorkTracker.Assistant` and
  `tests/Enigma.WorkTracker.Assistant.UnitTests`: no match.
- **Argument tests:** `ClaudeCliArgumentsTests` asserts that `--allowedTools` is followed by
  `mcp__worktracker`, for the no-file-access, App-folder and Unlimited argument sets.
- No live Claude turn was run: `WORKTRACKER_TEST_CLAUDE` is not set.
- **§7 sweep:** no doc describes the Assistant project yet, so nothing to edit.
