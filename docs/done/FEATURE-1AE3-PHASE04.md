# FEATURE-1AE3-PHASE04 — Selection tree with cascading checks

## Summary

Core gains the selection model of both dialogs: `ExchangeTree` builds project → topic → a `Tasks` and a
`Timeline` group → items from exchanged data (display order; open tasks first, then by title; newest
follow-ups first; a group only when it has items; items whose parent is missing left out), with every
node selected at first. `ExchangeNode.SetChecked` keeps the two rules — unchecking cascades down,
checking cascades down and up — and `CheckState` gives the three-state box (checked, dash, empty). A group
has no item of its own: it is selected exactly when one of its children is. `Selected()` returns the
included items in tree order and is always a closed selection; `CountSelected()` and
`CountSelectedExisting()` feed the dialog's summary.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Exchange/ExchangeNodeKind.cs`, `ExchangeNode.cs`,
  `ExchangeTree.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/ExchangeTreeTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- `ExchangeNode` also exposes `IsGroup` (the ViewModels of PHASE05 need to tell groups apart), and its
  item properties are `init`-only, set by the tree: the constructor stays internal as planned.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How `Selected()` walks the tree | Depth first, skipping a node that is not included and everything under it | The two rules guarantee nothing under an excluded node is included, so the walk is closed by construction |
| Task and follow-up order in the tree | The topic page's own (open before closed, then title; newest first) | The user finds the items where the topic page shows them |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings / 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 837 total, 761 passed, 76 skipped, 0 failed (first
  run, no fix cycle).
- Tests added (16, `ExchangeTreeTests`): shape and order, no empty group, archived items listed,
  orphans left out, `Exists` from the set; everything checked at first; unchecking a project, one task,
  every item of a topic, a group; checking a task under an unchecked project; checking a project back;
  `SetAll`; the counts with and without existing ids; closure after 200 random `SetChecked` calls
  (`new Random(1234)`), validated by `ExchangeValidator` after each.
- Documentation sweep: no UI yet; nothing user-facing is stale.
