# FEATURE-3496-PHASE03 — Task, follow-up & reminder tools

## Summary

**`AssistantToolService`** (`ITaskService`, `IFollowUpService`, `IReminderService`,
`IWorkspaceService`) backs the thirteen data tools: `list_tasks`, `get_task`, `create_task`,
`update_task`, `delete_tasks`, `list_follow_ups`, `get_follow_up`, `create_follow_up`,
`update_follow_up`, `append_to_follow_up`, `delete_follow_ups`, `get_reminders` and `list_tags`.
- **Behaviour.** Every call runs inside `ToolParsing.GuardAsync`.
  - Lists hold at most 200 items, with descriptions cut at 300 characters and flagged.
  - In an update, `null` keeps a value and `""` clears an optional one; `tags` replaces every tag.
  - The deletes take 1 to 100 ids, all checked before anything is deleted, and report deleted titles
    and unknown ids. They have no settings gate.
- **Places.** Tasks, follow-ups and reminders carry `topicId`, `topic`, `projectId` and `project`. The
  names come from one `GetOverviewAsync(includeArchived: true)` per call (reminders carry their own).
- **Follow-up dates.**
  - `occurredAt` accepts `yyyy-MM-dd`, `yyyy-MM-ddTHH:mm` and `yyyy-MM-dd HH:mm` and goes through
    `FollowUpDate.Compose`. It is returned as `yyyy-MM-ddTHH:mm` when the time is known, `yyyy-MM-dd`
    otherwise, with `precision`.
  - `update_follow_up` applies the plan's rules for `occurredAt` and `approximate`.
  - `includeDescriptions` gives whole descriptions, at most 50 follow-ups.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantToolService.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/AssistantToolServiceTests.cs`

Modified:
- `src/Enigma.WorkTracker.Assistant/Tools/ToolDtos.cs`, `ToolArgs.cs`, `ToolParsing.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/WorkTrackerServices.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **Filter arguments as records.** `ListTasksArgs` and `ListFollowUpsArgs` (in `ToolArgs.cs`) carry the
  seven and six filter arguments instead of long parameter lists. The plan named only the
  create/update records.
- **More helpers.** `ToolParsing` gains `Timestamp` and an optional `max` on `ToList`, besides the
  planned `ParseOccurredAt` and `FormatOccurredAt`.
- **`DescriptionTruncated`** is added to `TaskDto` and `FollowUpDto` (Beacon had none). The plan's tool
  rules ask for the flag.
- **Deletes use the services' `DeleteManyAsync`.** Beacon deleted follow-ups one by one, because its
  tasks had to lose their link. Existence is read once with closed and archived items included, so an
  archived task can be deleted.
- **Tests not ported.** Beacon's category, kind, participants, review-date and super-user switch tests
  have no counterpart; the domain no longer has those concepts.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Description in write results | Whole for tasks; cut to 300 for follow-ups | Same as Beacon: it echoed task descriptions but not follow-up bodies, which can be very long |
| `list_tasks` and archived topics | The task service's default (left out unless `topicId` is given) | No argument for it in the tools table |
| `update_task` with no change | Accepted, as in Beacon | Only `update_project` / `update_topic` follow Beacon's `update_category` rule |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `dotnet test`, green on the first run with no fix cycle: total 579, succeeded 510, failed 0,
  skipped 69. `AssistantToolServiceTests` has 60 tests (theory cases counted), all passing.
- **Planned cases are covered:** each `list_tasks` filter; tags created, replaced and cleared; a moved
  task; the date forms and each `update_follow_up` rule; `includeDescriptions`; `get_reminders` filters;
  `list_tags`; 101 ids refused; mixed known and unknown ids.
- **Required test:** `CreateFollowUp_ApproximateDay_ReturnsTheDayAndApproximate` sends `2026-11-20`
  with `approximate: true` and gets `occurredAt` `2026-11-20` and `precision` `Approximate`.
- **Search** for `SuperUser|EnsureEnabled` in `src/` and `tests/`: no match.
- **§7 sweep:** nothing describes these tools yet, so nothing to edit.
