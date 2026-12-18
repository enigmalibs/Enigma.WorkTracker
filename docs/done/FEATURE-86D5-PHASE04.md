# FEATURE-86D5-PHASE04 — Timeline dates and context menu

## Summary

A follow-up card's header now starts with its date — "17.12.2026 10:00 · Call with the supplier" — in
the header's semibold, so a collapsed timeline reads as dated entries at a glance. The second line is
the description's preview while collapsed (none when there is no description, none once expanded). The
Edit and Delete buttons beside each card are gone: a right click on a card, or the menu key on it, opens
a menu with Edit and Delete. A left click still unfolds and folds the card; a right press no longer does
(the library's expander toggles on any press of its header, so the page keeps the right press from it).

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpCardViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`, `TopicPageView.axaml.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-86D5.md`

## Deviations & follow-ups

- The right-press handler leaves presses inside an expanded card's content alone (its text keeps its own
  pointer behaviour); the menu still opens from there, since the right release bubbles up to the card.
- `Summary` is replaced by `PreviewText` (nothing else read it).
- Follow-up, not in this phase: the preview shows the description's Markdown as typed (`**notes**`), as
  it did before; stripping the markup for the preview line is a separate change.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- `TopicPageView.axaml`: the four `PencilSimple` / `Trash` icons left are all `MenuItem.Icon`s.
- Headless run of the real main window (the scratch harness), on a topic of 10 follow-ups:
  - headers "date · title"; a card without a description has no second line; automation names
    "Kind, date: Title"; no button inside or beside a card (only the scroll bar's);
  - a right click on a collapsed card's header opens the menu (Edit, Delete) and leaves it collapsed;
  - a left click expands it and drops the preview line; a right click in its content leaves it expanded
    and opens the menu; a second left click folds it;
  - screenshots checked.

## Documentation sweep

`README.md` does not describe the timeline's buttons; nothing to change.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep the right press from presses inside the expanded content too? | No, only the header | The content is text; the header is what toggles |
| Strip Markdown from the preview line? | Not in this phase | Not asked; behaviour unchanged, recorded as a follow-up |
