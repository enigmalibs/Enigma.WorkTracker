# FEATURE-4B5E-PHASE01 — Domain model & store contracts

## Summary

Defined the work data of Enigma.WorkTracker in Core: `Project`, `Topic`, `TaskItem` (with tags) and
`FollowUp` (a local wall-clock date with a precision), their drafts, `DeletionSummary`, the four
repository contracts with the cascade deletes (`DeleteByProjectAsync`, `DeleteByTopicAsync`), the
`IWorkTrackerStore` contract, the change notifications, the domain limits with tag and date
normalization, and the shared `DataWriteLock`. Tested through `DomainRules` and an in-memory store.

## Files/modules touched

Created (under `src/Enigma.WorkTracker.Core/`):
- `Domain/TaskItemStatus.cs`, `TaskPriority.cs`, `DomainValidationException.cs` (ported)
- `Domain/Project.cs`, `Topic.cs`, `TaskItem.cs`, `FollowUp.cs`, `FollowUpDatePrecision.cs`,
  `ProjectDraft.cs`, `TopicDraft.cs`, `TaskDraft.cs`, `FollowUpDraft.cs`, `DeletionSummary.cs`
- `Storage/IRepository.cs` (ported), `Storage/Repositories.cs`, `Storage/IWorkTrackerStore.cs`,
  `Storage/StorageException.cs` (ported, see deviations)
- `Services/DataChanges.cs`, `Services/DomainRules.cs` (ported), `Services/DataWriteLock.cs`

Created (under `tests/Enigma.WorkTracker.Core.UnitTests/`):
- `Fakes/InMemoryWorkTrackerStore.cs`, `Fakes/RecordingNotifier.cs` (ported)
- `Services/DomainRulesTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-4B5E.md`.

## Deviations & follow-ups

- Porting rule 4: `InMemoryWorkTrackerStore` throws `StorageException` on a duplicate id, as Beacon's
  fake does, so `Storage/StorageException.cs` was ported now instead of in FEATURE-7CD8 PHASE01.
  That phase finds it in place.
- `DomainValidationException` is now `sealed` and lost its remark: Beacon left it open only for its
  import exception, which this project does not have.
- `TaskDraft.Tags` is an `IReadOnlyList<string>` that defaults to empty and holds the tags as typed;
  the services normalize them through `DomainRules.NormalizeTags`.
- `NormalizeTags` returns the valid tags even when it reports errors; callers throw when the error
  list is not empty. Duplicates are removed before the 20-tag limit is checked.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Required members of the drafts | `Name`/`Title`, and the parent id (`ProjectId`, `TopicId`), plus `OccurredAt` for a follow-up | A draft without them cannot be valid; `required` makes the compiler say so |
| Where the cascade helper lives in the fake | One protected `DeleteWhereAsync` in the generic repository | The three `DeleteBy…` methods differ only by predicate |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors (warnings are errors in this solution).
- `dotnet test`: total 28, succeeded 28, failed 0, skipped 0.
- Tests added: 10 cases in `DomainRulesTests` (trim and lower case, duplicates, null, comma, length,
  more than 20, duplicates not counted, `Exact`, `Day` and `Approximate` normalization).
- Search for `Category`, `FollowUpKind`, `Participants`, `NextReviewDate`, `IsClosed {` in
  `src/Enigma.WorkTracker.Core`: no match.
- `TaskItem` has no `CategoryId` and no `FollowUpId`; `FollowUp` has exactly `Id`, `TopicId`,
  `OccurredAt`, `Precision`, `Title`, `Description`, `CreatedAt`, `UpdatedAt`.
