# FEATURE-3496-PHASE02 — Project & topic tool operations

## Summary

**`AssistantWorkspaceToolService`** (`IWorkspaceService`, `IProjectService`, `ITopicService`) is the
assistant's way to projects and topics. Its eight operations back `list_projects`, `create_project`,
`update_project`, `delete_project`, `create_topic`, `get_topic`, `update_topic` and `delete_topic`.
- **Guarding.** Each runs inside `ToolParsing.GuardAsync`, so validation and not-found errors reach the
  model as `AssistantToolException`s with the service's message.
- **Updates** apply only the arguments that are present, then move to the 1-based `position`: past the
  end means last, below 1 is refused before anything is written. A topic's `projectId` moves it to that
  project, placed last, before `position` applies.
- **Deletions** return the name and the counts of what went with the item.
- **Shared pieces** that PHASE03 reuses: `ToolParsing` (enum, id and date parsing, `GuardAsync`, list
  capping, description cutting), `ToolDtos` and `ToolArgs`.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Assistant/Tools/ToolParsing.cs`, `ToolDtos.cs`, `ToolArgs.cs`,
  `AssistantWorkspaceToolService.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/WorkTrackerServices.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/AssistantWorkspaceToolServiceTests.cs`

Modified:
- `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **More in `ToolParsing`** than the plan's four members: the shared result helpers `ToList`, `Cut`,
  `IsCut`, `NullIfEmpty`, `Id`, `Date` and the constants `MaxListItems` / `ListDescriptionLength`, so the
  two tool services shape results the same way.
- **A smaller `WorkTrackerServices`** than Beacon's fake. It builds only what exists so far: the Core
  services and the workspace tool service. PHASE03–PHASE05 add the data tools, file tools and toolset.
- **An update with no argument** is refused ("Nothing to change: give …"), as Beacon's
  `update_category` did.
- **Unknown project at topic creation:** the error is the service's validation message, "The project
  does not exist.", not "No project has the id …".

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Siblings counted by `position` | All siblings, archived ones included | The services' `MoveAsync` moves among all of them; the tool descriptions (PHASE05) will say so |
| `update_*` with only `position` | No `UpdateAsync` call, only the move | Leaves `UpdatedAt` and the values untouched |
| Result of create/update | Re-read from one `GetOverviewAsync(includeArchived: true)` | Gives the counts and the project name with the item |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings, 0 errors. A first compile error in the new test file (a
  wrong `GetAllAsync` argument) was fixed before any test run.
- **First test run: 2 failures, both in the new tests.**
  - An ellipsis in the test file was corrupted by a PowerShell 5.1 read/write.
  - A test expected the topic service to name the unknown project id in its message.
- **Fix cycle 1 of 3:** both test lines corrected. The second now asserts the service's exact message.
  Then a full build and the whole suite: total 519, succeeded 450, failed 0, skipped 69.
  `AssistantWorkspaceToolServiceTests`: 23 tests, all passing.
- **Inspection:** the 8 public methods of the service each return `ToolParsing.GuardAsync(...)`, so no
  `DomainValidationException` or `KeyNotFoundException` escapes.
- §7 sweep: nothing describes these tools yet, so nothing to edit.
