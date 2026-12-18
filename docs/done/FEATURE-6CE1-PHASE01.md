# FEATURE-6CE1-PHASE01 — Topic cards and context menus

## Summary

On the Projects page each topic is now a bordered card (the `WorkCard` of FEATURE-86D5-PHASE03): a drag
grip, a notebook icon, the topic's name and "3 open tasks · 5 follow-ups", and a chevron. A click
anywhere on it opens the topic; a right click (or the menu key, or Shift+F10) opens its menu: Open,
Edit, Move up, Move down, Archive/Unarchive, Delete. The "Open" and "⋮" buttons are gone. The project
tile's header lost its "⋮" button too: a right click on it opens New topic, Edit, Move up, Move down,
Archive/Unarchive, Delete; a click still expands or collapses the tile, and its "New topic" button
stays. Dragging a topic still reorders it (the line marker is replaced in PHASE02).

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicNodeViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml`, `ProjectsPageView.axaml.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-6CE1.md`

## Deviations & follow-ups

- The card keeps the library's 16-px padding (74 px per topic): checked on a screenshot, the list does
  not read too tall, and it matches the task cards.
- An archived topic's card is both faded (0.55) and `.muted`; its name still carries "(archived)".

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- The Projects page files hold no `DotsThreeVertical`, `OnTopicRowDoubleTapped` or `topic-row`.
- Headless run of the real main window (the scratch harness), two projects and four topics, tiles
  expanded:
  - 4 topic cards with the grip, "N open tasks · N follow-ups", "Topic X, …" automation names, 8 menu
    entries and no button inside;
  - right click on a topic card: its menu opens, the page stays on Projects;
  - right click on a project header: its 7-entry menu opens and the tile stays expanded; a click on
    the header collapses it, another expands it;
  - dragging the first topic below the second reorders them (Rollout, Design, …) and does not open the
    topic; a click on a card then opens the topic page;
  - screenshots checked.

## Documentation sweep

`README.md` does not describe the Projects page's buttons; nothing to change.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Topic card padding | The library's 16 | The list reads well on the screenshot; same look as the task cards |
