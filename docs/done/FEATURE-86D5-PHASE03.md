# FEATURE-86D5-PHASE03 — Task cards with a context menu

## Summary

Every task of a topic is now a card in the Enigma settings-card look: the kind's icon is the card's main
icon, the title is the header (two lines at most), the chips (status, priority, due date, requester,
tags) are a line under it, and a chevron says it opens. A click anywhere on the card opens the task; a
right click, the menu key or Shift+F10 opens its menu: Mark done (open tasks only), Edit, the eight
statuses, Delete. The check button, the small kind icon and the "⋮" button are gone; closed tasks keep
their grey title.

The card is a new `WorkCard` control, a `SettingsCard` that runs its command on a tap (left press and
release in place) and on Enter/Space instead of on any press: the library card runs it on the right
button too, which would open the task instead of its menu, and on the press that starts a drag (needed
by the topic cards of FEATURE-6CE1). Its theme (`Styles/WorkCard.axaml`) reproduces the library card's
template and brushes, and adds the details line, an optional drag grip, a focus border and a muted
header.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Controls/WorkCard.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Styles/WorkCard.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/App.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskRowViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`, `TopicPageView.axaml.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-86D5.md`

## Deviations & follow-ups

- Step 6: the menu key opens the menu through Avalonia's own gesture; Shift+F10 did not in the headless
  check, so `WorkCard.OnKeyUp` opens the menu on Shift+F10 and marks the key handled, which keeps the
  platform's gesture (where it has one) from opening it a second time.
- `TaskRowViewModel.KindIcon` is removed (nothing read it any more); `KindIcons.IconOf` stays, used by
  the kind pickers.
- The theme copies the library card's template (1.2.0): a later library restyle will not reach these
  cards until the copy is updated. Recorded in the theme's header comment.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- `TopicPageView.axaml(.cs)` hold no `DotsThreeVertical` and no `OnTaskRowDoubleTapped`.
- Headless run of the real main window (the scratch harness of PHASE02, with `WorkCard.axaml` merged),
  on a topic of 11 open tasks:
  - 11 cards, each with the kind's icon and `AutomationProperties.Name` "Kind: Title", 13 menu entries;
  - a right click on the first card opens its menu (Mark done, Edit, 8 statuses with the current one
    disabled, Delete) and leaves the page on the topic; Escape closes it;
  - a left click on the card's chips line, away from the title, opens the task editor;
  - a focused card: the menu key opens the menu, Shift+F10 opens it, Enter opens the task editor;
  - screenshots checked: icon box, two-line header, chips line and chevron as in the library card.

## Documentation sweep

No document described the task rows' buttons or the double click; nothing to change.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Shift+F10 not raising the menu in the headless check | Open it from `WorkCard.OnKeyUp`, handled | Same gesture on every platform; no double opening |
| Keep `KindIcon` on the task row? | Removed | Nothing reads it; the card takes a geometry |
