# FEATURE-4B5E-PHASE03 — Task & follow-up services

## Summary

Ported Beacon's `TaskService` and `FollowUpService` onto topics: a task or follow-up must name an
existing topic (archived accepted), changing the topic moves it, tags are normalized by
`DomainRules.NormalizeTags`, and a follow-up's `OccurredAt` is truncated by its precision and must
fall between 1900 and 2200. Filtering moved into the services: `TaskQuery` (project, topic, status,
priority, tag, search, closed, archived) with the house order, `FollowUpQuery` (project, topic,
inclusive date range, search, archived) newest first, and `GetTagsAsync`. `AppendDescriptionAsync`
and both `DeleteManyAsync` keep Beacon's behaviour.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Services/TaskQuery.cs` (with `TagUsage`), `FollowUpQuery.cs`,
  `TaskService.cs`, `FollowUpService.cs`, `TopicIndex.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/TaskServiceTests.cs`, `FollowUpServiceTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-4B5E.md`.

## Deviations & follow-ups

- New internal `TopicIndex` resolves a task's or follow-up's topic and project once per query; it is
  shared by both services (and available to the reminder engine).
- A task or follow-up whose topic is missing from the store is treated as not archived and matches no
  project filter. The services never create one; it can only come from data edited by hand.
- `GetTagsAsync` counts every task, closed and archived included, as the plan says ("over all tasks").
- `FollowUpService.DeleteAsync` no longer unlinks tasks: a task has no link to a follow-up any more.
- Beacon tests dropped as planned: category, follow-up kind, participants, review date, linked task.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Text comparison for search and title order | `CurrentCultureIgnoreCase` | Same as Beacon's ordering by name; user-facing text |
| Tag comparison | Ordinal on the stored lower-case form | Tags are normalized with `ToLowerInvariant` on write |
| Out-of-range year message | "The date must be between 1900 and 2200." | States the rule the user broke |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 121, succeeded 121, failed 0, skipped 0 (60 new tests).
- Acceptance: `GetAll_TaskUnderAnArchivedTopic_IsAbsent_UnlessIncludeArchived` (absent from
  `GetAllAsync()`, present with `IncludeArchived = true`);
  `Create_StoresEachPrecisionAsSpecified` (`Day` from `2026-12-12 14:37:21` stored as
  `2026-12-12 00:00`, `Exact` as `2026-12-12 14:37`).
- Also covered: every `TaskQuery` filter, the task order, `GetTagsAsync`, tags normalized on create
  and update, unknown topic refused, follow-up date range, search and order, append, both
  `DeleteManyAsync`.
