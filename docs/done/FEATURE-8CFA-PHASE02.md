# FEATURE-8CFA-PHASE02 — Kind in the assistant

## Summary

- **Create tools:** `create_task` and `create_follow_up` take a required `kind` argument. Their
  descriptions say "Always choose its kind.", and each `kind` parameter lists the 19 names
  (`WorkTrackerMcpTools.KindHint`).
- **Update tools:** `update_task` and `update_follow_up` take an optional `kind`; omitted, the kind is
  unchanged.
- **Parsing:** `AssistantToolService` parses the kind with `ToolParsing.ParseEnum<ActivityKind>`. It
  ignores case, `_`, `-` and spaces; an unknown name lists the valid ones. A blank `kind` on create gives
  `General`.
- **Output:** `TaskDto` and `FollowUpDto` carry `Kind` after `Title`.
- **System prompt:** it lists the kinds with their meanings and adds a "The kind of a task or a
  follow-up" section with examples. It is still one constant.
- **Tool count:** still 23.
- **README:** the Assistant list says it chooses the kind of what it creates.

## Files/modules touched

Modified:
- `src/Enigma.WorkTracker.Assistant/Tools/ToolArgs.cs`, `Tools/ToolDtos.cs`,
  `Tools/AssistantToolService.cs`
- `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpTools.cs`,
  `src/Enigma.WorkTracker.Assistant/AssistantSystemPrompt.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/AssistantToolServiceTests.cs`,
  `Mcp/WorkTrackerMcpServerTests.cs`, `AssistantSystemPromptTests.cs`
- `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-8CFA.md`

## Deviations & follow-ups

- **`ActivityKind` also appears in `ToolArgs.cs`.** The four summaries step 1 of the plan dictates
  ("An `ActivityKind` name; …") name it inside `<c>` tags. In code, only `AssistantToolService.cs`
  references the type, which is what the criterion targets. The DTO parameter docs, which the plan does
  not dictate, say "The kind's name, e.g. `PhoneCall`" instead.
- **The required `kind` sits before the optional parameters.** In `create_follow_up` it follows
  `occurredAt` (as planned) and comes before `approximate`; C# needs required parameters first.
- **Unknown-kind test.** The plan asks for one test that `kind = "nope"` names `Meeting`. It is shared
  by tasks and follow-ups in `UnknownKind_ListsTheValidNames`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the `KindHint` test lives | `WorkTrackerMcpServerTests.KindHint_NamesEveryKind` | Next to the other tests of the MCP tool surface; `KindHint` is internal, and the project has `InternalsVisibleTo` |
| Assert that the update tools' `kind` is optional | Added to the required-kind test | One test states the create/update split the plan decided |
| Kind in the existing MCP calls | `Meeting` (task), `Training` (follow-up), `General` (failure test) | Every call of a create tool now passes the required argument; the success tests also assert it |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `dotnet test`: total 707, succeeded 631, failed 0, skipped 76 (PHASE01: 698 / 622 / 76).
- **9 new tests:**
  - `AssistantToolServiceTests`: `CreateTask_Kind_IsParsedLoosely_AndStored`,
    `CreateTask_WithoutKind_IsGeneral`, `UnknownKind_ListsTheValidNames`,
    `UpdateTask_KeepsTheKind_WithoutKind_AndChangesItWithOne`,
    `CreateFollowUp_Kind_IsParsedLoosely_AndStored_AndDefaultsToGeneral`,
    `UpdateFollowUp_KeepsTheKind_WithoutKind_AndChangesItWithOne`.
  - `WorkTrackerMcpServerTests`: `TheCreateTools_RequireAKind_AndTheUpdateToolsDoNot`,
    `KindHint_NamesEveryKind`. The 23-tool test is unchanged and passes.
  - `AssistantSystemPromptTests`: `ThePrompt_NamesEveryKind`.
- **By inspection:**
  - In `WorkTrackerMcpTools.cs`, `string kind` has no default in the two create tools, and
    `string? kind = null` in the two update tools.
  - `AssistantSystemPrompt.Text` is still a raw string constant, with no interpolation.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **§7 sweep:** the README Assistant list gained the kind bullet (plan step 7); nothing else was stale.
