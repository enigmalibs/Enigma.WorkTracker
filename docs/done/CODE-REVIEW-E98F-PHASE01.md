# CODE-REVIEW-E98F-PHASE01 — [Medium] One exchange node class per kind

## Summary

The export and import tree has one class per kind of node (project, topic, task group, follow-up group,
task, follow-up), each with a payload that is never null. The switches are pattern matches without `!`,
and the group's rule (selected when a child is) lives in the group's class.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Exchange/`: `ExchangeFollowUpGroupNode.cs`,
  `ExchangeFollowUpNode.cs`, `ExchangeGroupNode.cs`, `ExchangeProjectNode.cs`, `ExchangeTaskGroupNode.cs`,
  `ExchangeTaskNode.cs`, `ExchangeTopicNode.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-E98F.md`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `ExchangeNode.cs`, `ExchangeTree.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/`: `ExchangeNodeViewModel.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `ExchangeTreeTests.cs`
- Deleted: `src/Enigma.WorkTracker.Core/Exchange/`: `ExchangeNodeKind.cs`

## Deviations & follow-ups

- `ExchangeNodeKind` is gone: nothing read it any more.
- `ExchangeTree.Roots` is typed as projects, so its readers need no cast.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1101 total, 1020 passed, 81 skipped, 0 failed.
- The tree tests keep their expectations; only the way they reach a payload changed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| An unknown node in the row's text? | Throws | The hierarchy is closed (its constructors are not public), so it is a bug | A silent default |
