# CODE-REVIEW-12F9-PHASE02 — [Medium] Services and topic page use them

## Summary

Opening a topic reads that topic, its project, its tasks and its follow-ups. The overview counts in the
store, the reminders and the tags read tasks without their descriptions, and changing or deleting a topic or
a project reads only the topics of that project.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Services/`: `ScopedReadTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-12F9.md`;
  `src/Enigma.WorkTracker.Assistant/Tools/`: `AssistantWorkspaceToolService.cs`;
  `src/Enigma.WorkTracker.Core/Reminders/`: `ReminderService.cs`; `src/Enigma.WorkTracker.Core/Services/`:
  `FollowUpService.cs`, `ProjectService.cs`, `TaskService.cs`, `TopicIndex.cs`, `TopicService.cs`,
  `WorkspaceService.cs`; `src/Enigma.WorkTracker.Desktop/Navigation/`: `CurrentTopic.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `TopicPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `TopicPaneViewModel.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `CountingStore.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FailingWorkspace.cs`

## Deviations & follow-ups

- `IWorkspaceService` gained `FindTopicAsync`: the topic page and one assistant tool built the whole overview
  to find one topic.
- What still reads a whole collection, and why:
  - tasks and follow-ups when no topic is given (the assistant's searches): the text search covers the
    descriptions, and its rules stay in the services;
  - topics and projects for the overview, the reminders and the archived filter: they are the tree itself;
  - projects when one is created, renamed or moved: names are unique, and the order is shared, among all;
  - the export, the import and the storage copy: they need everything, or every id;
  - the two delete tools of the assistant, which look up the titles of the ids they were given. Reading each
    id instead would be a small follow-up.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1271 total, 1163 passed, 108 skipped, 0 failed.
- `ScopedReadTests` counts the full reads: none when a topic is opened or changed, none of tasks and
  follow-ups for the overview, the reminders and the tags.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
