# CODE-REVIEW-C717-PHASE01 — [Low] Split the Core files

## Summary

Each file of Core holds one top-level type and has its name; only `Rows.cs` keeps its family of records. The README
states the convention under *Project layout*.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/`: `IAppPaths.cs`; `src/Enigma.WorkTracker.Core/Domain/`:
  `TaskItemStatusExtensions.cs`; `src/Enigma.WorkTracker.Core/Exchange/`: `IWorkspaceExchangeService.cs`;
  `src/Enigma.WorkTracker.Core/Reminders/`: `IReminderService.cs`, `ReminderKind.cs`, `ReminderSeverity.cs`;
  `src/Enigma.WorkTracker.Core/Services/`: `DataChangeKind.cs`, `DataChangeNotifier.cs`,
  `DataChangedEventArgs.cs`, `DataEntityKind.cs`, `IDataChangeNotifier.cs`, `IFollowUpService.cs`,
  `IProjectService.cs`, `ITaskService.cs`, `ITopicService.cs`, `IWorkspaceService.cs`, `ProjectOverview.cs`,
  `TagUsage.cs`, `TopicInProject.cs`, `TopicOverview.cs`, `WorkspaceOverview.cs`;
  `src/Enigma.WorkTracker.Core/Settings/`: `AppTheme.cs`, `DpapiSecretProtector.cs`, `ISecretProtector.cs`,
  `PlainSecretProtector.cs`, `SecretFormat.cs`, `StorageProviderKind.cs`;
  `src/Enigma.WorkTracker.Core/Storage/`: `IFollowUpRepository.cs`, `IProjectRepository.cs`,
  `ITaskRepository.cs`, `ITopicRepository.cs`, `IWorkTrackerStoreFactory.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Json/`: `JsonEnvelope.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `ColumnAddition.cs`, `ColumnDefinition.cs`,
  `SchemaMigration.cs`, `SqlColumnType.cs`
- Modified: `README.md`; `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-C717.md`;
  `src/Enigma.WorkTracker.Core/`: `AppPaths.cs`; `src/Enigma.WorkTracker.Core/Domain/`: `TaskItemStatus.cs`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `WorkspaceExchangeService.cs`;
  `src/Enigma.WorkTracker.Core/Reminders/`: `Reminder.cs`, `ReminderService.cs`;
  `src/Enigma.WorkTracker.Core/Services/`: `FollowUpService.cs`, `ProjectService.cs`, `TaskQuery.cs`,
  `TaskService.cs`, `TopicService.cs`, `WorkspaceService.cs`; `src/Enigma.WorkTracker.Core/Settings/`:
  `AppSettings.cs`, `StorageSettings.cs`; `src/Enigma.WorkTracker.Core/Storage/`:
  `WorkTrackerStoreFactory.cs`; `src/Enigma.WorkTracker.Core/Storage/Json/`: `JsonFileCollection.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SqlSchema.cs`, `TableDefinition.cs`
- Deleted: `src/Enigma.WorkTracker.Core/Services/`: `DataChanges.cs`;
  `src/Enigma.WorkTracker.Core/Settings/`: `SecretProtectors.cs`; `src/Enigma.WorkTracker.Core/Storage/`:
  `Repositories.cs`

## Deviations & follow-ups

- Three files whose name was no type's are gone: `DataChanges.cs`, `SecretProtectors.cs` and `Repositories.cs`.
- The `using` lines a new file does not need were left out.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1329 total, 1221 passed, 108 skipped, 0 failed.
- The lines of code are the same before and after, `using` and `namespace` lines aside.
- Built once with documentation on: every reference in the comments still resolves.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
